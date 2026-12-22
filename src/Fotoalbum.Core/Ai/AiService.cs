using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Fotoalbum.Core.Ai;

/// <summary>Uložení API klíče mimo repozitář (Windows: šifrovaně přes DPAPI).</summary>
public interface ISecretStore
{
    string? Get(string name);
    void Set(string name, string? value);
}

/// <summary>
/// Náhradní úložiště pro vývoj a testy (soubor v datech aplikace, jen pro aktuálního uživatele).
/// Ve Windows aplikaci se používá šifrování DPAPI.
/// </summary>
public sealed class FileSecretStore(string dir) : ISecretStore
{
    private string FileOf(string name) => Path.Combine(dir, "tajne-" + name + ".txt");

    public string? Get(string name) => File.Exists(FileOf(name)) ? File.ReadAllText(FileOf(name)).Trim() : null;

    public void Set(string name, string? value)
    {
        Directory.CreateDirectory(dir);
        if (string.IsNullOrWhiteSpace(value)) { if (File.Exists(FileOf(name))) File.Delete(FileOf(name)); return; }
        File.WriteAllText(FileOf(name), value.Trim());
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(FileOf(name), UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
}

public sealed record AiModel(string Id, string Name, bool Audio, double? PromptPricePerM, double? CompletionPricePerM, double? AudioPricePerM = null);

/// <summary>Kontext pro korekturu: co AI o fotce smí vědět (žádná fotka, jen text).</summary>
public sealed record CaptionContext(string Album, string? Date, IReadOnlyList<string> NeighbourCaptions, string Glossary, string Length, string? Title = null);

public sealed record SearchIntent(string[]? Terms, DateOnly? From, DateOnly? To);
public sealed record ImproveResult(string Caption, string Title, double CostUsd);

public sealed class AiException(string message) : Exception(message);

/// <summary>
/// Přepis řeči a korektura popisků přes OpenRouter (specifikace 3.4).
/// Do cloudu jde jen zvuk diktátu a text; fotky nikdy.
/// </summary>
public sealed class AiService
{
    public const string KeyName = "openrouter";
    public const string DefaultTextModel = "anthropic/claude-haiku-5.5";
    /// <summary>Preferované modely pro přepis češtiny (první dostupný se použije, dokud správce nevybere jiný).</summary>
    public static readonly string[] PreferredAudioModels =
        ["google/gemini-3.5-flash-lite", "google/gemini-2.5-flash-lite", "google/gemini-3.1-flash-lite", "google/gemini-2.5-flash", "openai/gpt-audio-mini"];

    private static readonly Uri BaseUri = new("https://openrouter.ai/api/v1/");
    private readonly HttpClient _http;
    private readonly ISecretStore _secrets;
    private readonly Func<AppSettings> _settings;
    private readonly Action<double> _addCost;
    private readonly Action<string, string, double>? _onUsage; // druh, model, cena
    private List<AiModel>? _models;
    private DateTime _modelsAt;

    public AiService(HttpClient http, ISecretStore secrets, Func<AppSettings> settings, Action<double> addCost, Action<string, string, double>? onUsage = null)
    {
        _onUsage = onUsage;
        _http = http;
        _secrets = secrets;
        _settings = settings;
        _addCost = addCost;
        if (_http.BaseAddress is null) _http.BaseAddress = BaseUri;
        _http.Timeout = TimeSpan.FromSeconds(90);
    }

    public bool HasKey => !string.IsNullOrWhiteSpace(_secrets.Get(KeyName));

    /// <summary>Konec klíče pro zobrazení (…a1b2), nikdy celý klíč.</summary>
    public string? KeyHint { get { var k = _secrets.Get(KeyName); return k is { Length: > 4 } ? "…" + k[^4..] : null; } }

    public void SetKey(string? key) => _secrets.Set(KeyName, key);

    // ---------- modely ----------

    /// <summary>Živý seznam modelů OpenRouteru (veřejný, bez klíče); hodinu v paměti.</summary>
    public async Task<List<AiModel>> ListModelsAsync(CancellationToken ct = default)
    {
        if (_models is not null && DateTime.UtcNow - _modelsAt < TimeSpan.FromHours(1)) return _models;
        using var res = await _http.GetAsync("models", ct);
        res.EnsureSuccessStatusCode();
        var root = JsonNode.Parse(await res.Content.ReadAsStringAsync(ct))!;
        var list = new List<AiModel>();
        foreach (var m in root["data"]?.AsArray() ?? [])
        {
            if (m is null) continue;
            var id = m["id"]?.GetValue<string>();
            if (id is null) continue;
            var inputs = m["architecture"]?["input_modalities"]?.AsArray().Select(x => x?.GetValue<string>()).ToList() ?? [];
            list.Add(new AiModel(id, m["name"]?.GetValue<string>() ?? id, inputs.Contains("audio"),
                PricePerM(m["pricing"]?["prompt"]), PricePerM(m["pricing"]?["completion"]), PricePerM(m["pricing"]?["audio"])));
        }
        _models = list;
        _modelsAt = DateTime.UtcNow;
        return list;
    }

    private static double? PricePerM(JsonNode? n) =>
        n is not null && double.TryParse(n.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)
            ? v * 1_000_000 : null;

    public async Task<string> TextModelAsync(CancellationToken ct = default)
    {
        var chosen = _settings().AiTextModel;
        if (!string.IsNullOrWhiteSpace(chosen)) return chosen;
        try
        {
            var models = await ListModelsAsync(ct);
            if (models.Any(m => m.Id == DefaultTextModel)) return DefaultTextModel;
            // novější/starší Haiku, pokud se identifikátor změnil
            return models.Where(m => m.Id.StartsWith("anthropic/claude-haiku", StringComparison.Ordinal))
                .Select(m => m.Id).OrderDescending().FirstOrDefault() ?? DefaultTextModel;
        }
        catch (HttpRequestException) { return DefaultTextModel; }
    }

    public async Task<string> AudioModelAsync(CancellationToken ct = default)
    {
        var chosen = _settings().AiAudioModel;
        if (!string.IsNullOrWhiteSpace(chosen)) return chosen;
        var models = await ListModelsAsync(ct);
        foreach (var p in PreferredAudioModels) if (models.Any(m => m.Id == p && m.Audio)) return p;
        return models.FirstOrDefault(m => m.Audio && m.Id.StartsWith("google/gemini", StringComparison.Ordinal))?.Id
            ?? models.FirstOrDefault(m => m.Audio)?.Id
            ?? throw new AiException("OpenRouter teď nenabízí žádný model pro přepis řeči.");
    }

    // ---------- přepis řeči ----------

    /// <summary>Přepíše úsek diktátu (WAV, base64). <paramref name="previousText"/> pomáhá navázat na předchozí větu.</summary>
    public async Task<string> TranscribeAsync(string wavBase64, string previousText, CancellationToken ct = default) =>
        (await TranscribeWithCostAsync(wavBase64, previousText, ct)).Text;

    public async Task<(string Text, double Cost)> TranscribeWithCostAsync(string wavBase64, string previousText, CancellationToken ct = default)
    {
        var glossary = _settings().Glossary?.Trim();
        var instruction = """
            Přepiš přesně tuto českou nahrávku do textu. Píše se popisek k fotografii, mluví starší pán.
            Zapiš doslova, co zazní, včetně opakování a oprav (nic neupravuj, nevynechávej, nepřidávej).
            Používej správnou českou diakritiku a interpunkci. Vrať jen přepsaný text, bez uvozovek a komentářů.
            Pokud v nahrávce není žádná řeč (ticho, šum, ruchy), vrať úplně prázdnou odpověď – nic si nedomýšlej.
            """;
        if (!string.IsNullOrEmpty(glossary)) instruction += "\nSprávný pravopis jmen a míst: " + glossary;
        // Předchozí text se modelu záměrně neposílá – u úseku s tichem by ho jinak zopakoval.

        var content = new JsonArray
        {
            new JsonObject { ["type"] = "text", ["text"] = instruction },
            new JsonObject { ["type"] = "input_audio", ["input_audio"] = new JsonObject { ["data"] = wavBase64, ["format"] = "wav" } },
        };
        var model = await AudioModelAsync(ct);
        var (text, cost) = await ChatAsync("prepis", model, null, content, 0, ct);
        var clean = CleanTranscript(text);
        return (IsRepeat(clean, previousText) ? "" : clean, cost);
    }

    /// <summary>Přepis jen zopakoval to, co už v textu je (typicky u ticha nebo šumu) → zahodit.</summary>
    public static bool IsRepeat(string transcript, string previousText)
    {
        var t = Normalize(transcript);
        if (t.Length == 0) return true;
        var prev = Normalize(previousText);
        return prev.Length > 0 && t.Length >= 8 && prev.EndsWith(t, StringComparison.Ordinal)
            || prev.Length > 0 && t.Length >= 25 && prev.Contains(t, StringComparison.Ordinal);
    }

    private static string Normalize(string s)
    {
        var sb = new StringBuilder();
        foreach (var ch in s.ToLowerInvariant())
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' ');
        return sb.ToString().Trim();
    }

    public static string CleanTranscript(string s)
    {
        s = s.Trim().Trim('"', '„', '“', '”').Trim();
        return s.Equals("(ticho)", StringComparison.OrdinalIgnoreCase) ? "" : s;
    }

    // ---------- korektura ----------

    private const string EditorRules = """
        Jsi editor rodinného fotoalba. Píšeš popisky k fotografiím z cest ve stylu neosobního cestopisu
        (bez „já“ a „my“, věcně, srozumitelně a poutavě, spisovná čeština).
        Pravidla:
        - Vycházej jen z toho, co bylo řečeno. Nevymýšlej žádná fakta, jména, čísla ani místa.
        - Nic nedoplňuj ani nedomýšlej: každá věta popisku musí mít oporu v diktátu. Krátký diktát = krátký popisek, i jediná věta.
        - Uvedená délka je jen horní hranice, ne cíl. Popisek nikdy nenatahuj.
        - Album, datum a sousední popisky slouží jen k orientaci a ke správnému pravopisu. Nepiš je do popisku, pokud je nikdo nezadiktoval.
        - Je-li uveden nadpis fotky a obsahuje místo, popisek toto místo neopakuj (ani jeho název, ani „zde“, „na tomto místě“). Nadpis v takovém případě v odpovědi ponech beze změny.
        - Nepiš věty o tom, co v diktátu chybí nebo co z něj nevyplývá („bližší popis nevyplývá“ apod.), ani popis toho, co na fotce možná je.
        - Diktát obsahuje přeřeknutí, opakování a opravy („ne počkej, ne Keňa, Tanzanie“) – pochop, jak to bylo myšleno, a použij opravenou verzi.
        - Jména a místa piš podle slovníčku, pokud je uveden.
        - Nadpis je krátké shrnutí (nejvýš 60 znaků, bez tečky na konci).
        Odpověz pouze JSON objektem: {"popisek": "...", "nadpis": "..."}
        """;

    public Task<ImproveResult> ImproveAsync(string dictation, CaptionContext ctx, CancellationToken ct = default) =>
        EditAsync("korektura", $"""
            Z tohoto diktátu vytvoř popisek fotografie.
            {ContextText(ctx)}
            Diktát:
            {dictation.Trim()}
            """, ct);

    public Task<ImproveResult> FixAsync(string currentCaption, string instruction, CaptionContext ctx, CancellationToken ct = default) =>
        EditAsync("uprava", $"""
            Uprav existující popisek podle hlasového pokynu. Změň jen to, co pokyn žádá, zbytek ponech.
            {ContextText(ctx)}
            Současný popisek:
            {currentCaption.Trim()}
            Pokyn k úpravě (přepis řeči, může obsahovat přeřeknutí):
            {instruction.Trim()}
            """, ct);

    /// <summary>„Zjistit polohu“ (specifikace 2.16.4): odhad místa podle obsahu fotky. Fotka (zmenšená na náhled)
    /// se posílá do AI jen po výslovném stisku tlačítka. Vrací krátký název místa, nebo prázdný text, když to nejde poznat.</summary>
    public async Task<(List<(string Place, int Percent)> Places, double Cost)> LocateAsync(byte[] jpeg, CaptionContext ctx, IReadOnlyList<string>? knownPlaces = null, CancellationToken ct = default)
    {
        var model = await TextModelAsync(ct);
        var hint = new StringBuilder();
        hint.AppendLine($"Album (název složky, často obsahuje zemi nebo místo): {ctx.Album}");
        if (!string.IsNullOrWhiteSpace(ctx.Date)) hint.AppendLine($"Datum pořízení: {ctx.Date}");
        if (!string.IsNullOrWhiteSpace(ctx.Glossary)) hint.AppendLine($"Slovníček jmen a míst: {ctx.Glossary.Trim()}");
        if (knownPlaces is { Count: > 0 })
            hint.AppendLine("Místa už určená u okolních fotek téže cesty (fotka je pravděpodobně poblíž, ve stejném městě nebo státě; použij jen k upřesnění a nepřebírej, pokud to nesedí s obsahem fotky): " + string.Join(" | ", knownPlaces));
        var content = new JsonArray
        {
            new JsonObject { ["type"] = "text", ["text"] = $$"""
                Kde byla tato fotografie pořízena? Pozorně si prohlédni stavby, krajinu, nápisy a rostliny.
                {{hint.ToString().TrimEnd()}}
                Místo uveď JEN tehdy, když je fotka pořízena na veřejně známém a zajímavém místě, které z obrazu skutečně poznáš
                (památka, hrad, zámek, kostel, náměstí, vyhlídka, známá přírodní zajímavost, turistické město nebo letovisko).
                NEUVÁDĚJ místo u interiérů (obývací pokoj, byt, kancelář), zahrad, domů a okolí domova, běžných ulic, polí, luk, lesů,
                jezer, řek, hor a jiné krajiny bez jednoznačných znaků, ani obecné označení typu „les v Česku“ nebo „jezero v Evropě“.
                Je-li ve slovníčku uvedena domácí oblast (např. „Domov: Olomouc a blízké okolí“), fotky z domova, zahrady a bližšího okolí
                této oblasti bez zřetelné významné památky nech bez místa; významné památky v ní (hrady, poutní místa, známé stavby) uvést lze.
                Odpověz jen JSON polem nejvýše tří nejpravděpodobnějších variant, od nejpravděpodobnější, ve tvaru
                [{"misto":"konkrétní místo, obec nebo oblast, země","procent":85}]
                Místo piš česky (např. „hrad Blarney, Cork, Irsko“). "procent" je tvoje poctivá jistota 0–100, součet variant nepřesáhne 100.
                Když si nejsi jistý konkrétním místem, nebo je fotka neurčitá, odpověz []. Žádný další text ani vysvětlování.
                """ },
            new JsonObject { ["type"] = "image_url", ["image_url"] = new JsonObject { ["url"] = "data:image/jpeg;base64," + Convert.ToBase64String(jpeg) } },
        };
        var (text, cost) = await ChatAsync("poloha", model, null, content, 0, ct);
        var list = new List<(string, int)>();
        try
        {
            var i = text.IndexOf('['); var j = text.LastIndexOf(']');
            if (i >= 0 && j > i && System.Text.Json.Nodes.JsonNode.Parse(text[i..(j + 1)]) is JsonArray arr)
                foreach (var n in arr)
                {
                    var place = (n?["misto"]?.GetValue<string>() ?? "").Trim().Trim('"', '„', '“', '.').Trim();
                    var pct = n?["procent"] is { } pv ? (int)Math.Round(pv.GetValue<double>()) : 0;
                    if (place.Length is > 0 and <= 120 && !place.StartsWith("NEVÍM", StringComparison.OrdinalIgnoreCase) && IsSpecificPlace(place))
                        list.Add((place, Math.Clamp(pct, 0, 100)));
                }
        }
        catch { /* nečitelná odpověď = žádná varianta */ }
        list = list.Where(x => x.Item2 >= MinPlaceVariantPercent).OrderByDescending(x => x.Item2).Take(3).ToList();
        if (list.Count > 0 && list[0].Item2 < MinPlacePercent) list.Clear(); // slabý odhad je zbytečný: nic se nenabízí
        if (list.Count > 0 && list[0].Item2 >= 85) list = list.Take(1).ToList(); // jistá odpověď: jen jedna
        return (list, cost);
    }

    /// <summary>Nejlepší odhad polohy pod touto jistotou (%) se nenabízí vůbec (jedna varianta s 30 % je zbytečná).</summary>
    public const int MinPlacePercent = 50;
    /// <summary>Další varianty pod touto jistotou (%) se z nabídky vynechají.</summary>
    public const int MinPlaceVariantPercent = 20;

    /// <summary>Obecná místa („interiér obytného pokoje v Česku“, „les v Česku“, „jezero v Evropě“) nejsou použitelná poloha.</summary>
    public static bool IsSpecificPlace(string place)
    {
        var p = RemoveDiacritics(place).ToLowerInvariant();
        string[] generic = { "interier", "obytn", "pokoj", "kuchyn", "loznic", "koupeln", "zahrad", "dvorek", "domov", "rodinny dum", "rodinn", "bytu", "byt,",
                             "kancelar", "neurcen", "nelze", "nejde", "obecn", "bez konkretn" };
        if (generic.Any(g => p.Contains(g))) return false;
        // „les v Česku“, „jezero v Evropě“, „krajina v Německu“: obecný útvar bez jména
        return !System.Text.RegularExpressions.Regex.IsMatch(p,
            @"^(les|lesy|jezero|rybnik|reka|potok|louka|pole|hory|hora|krajina|priroda|pla[sz]|more|ulice|mesto|vesnice|dum|domy|budova|park|cesta|silnice|nabrezi)\b(\s+(v|ve|u|na|pri|nad|pod)\s+\S+(\s+\S+)?)?$");
    }
    private static string RemoveDiacritics(string s)
    {
        var d = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var ch in d) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(ch);
        return sb.ToString();
    }

    private static string ContextText(CaptionContext c)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Délka popisku: {c.Length switch { "kratky" => "jedna věta", "delsi" => "3–5 vět", _ => "1–3 věty" }}.");
        sb.AppendLine($"Album: {c.Album}");
        if (!string.IsNullOrWhiteSpace(c.Date)) sb.AppendLine($"Datum pořízení: {c.Date}");
        if (!string.IsNullOrWhiteSpace(c.Title)) sb.AppendLine($"Nadpis fotky (již zapsaný): {c.Title.Trim()}");
        if (!string.IsNullOrWhiteSpace(c.Glossary)) sb.AppendLine($"Slovníček jmen a míst: {c.Glossary.Trim()}");
        if (c.NeighbourCaptions.Count > 0)
            sb.AppendLine("Popisky sousedních fotek (jen pro návaznost, neopakuj je): " + string.Join(" | ", c.NeighbourCaptions.Select(x => Tail(x, 300))));
        return sb.ToString().TrimEnd();
    }

    public async Task<SearchIntent?> InterpretSearchAsync(string query, DateOnly today, CancellationToken ct)
    {
        var model = await TextModelAsync(ct);
        const string rules = """
            Z českého dotazu pro hledání fotek vyber krátká klíčová slova v základním tvaru a místa.
            Nepřidávej žádná místa ani témata, která v dotazu nejsou. Datum převeď na rozsah od–do včetně.
            Dnešní datum je v uživatelské zprávě. Zima je prosinec až únor. Chybějící hranice data jsou null.
            Vrať pouze JSON: {"terms":["safari","Keňa","západ slunce"],"from":null,"to":null}.
            Hranice mají formát YYYY-MM-DD. Vynech obecné výrazy jako fotka, ukaž mi a kde.
            """;
        var (text, _) = await ChatAsync("hledani", model, rules,
            new JsonArray { new JsonObject { ["type"] = "text", ["text"] = $"Dnes: {today:yyyy-MM-dd}\nDotaz: {query}" } }, 0, ct);
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start) return null;
        try
        {
            return JsonSerializer.Deserialize<SearchIntent>(text[start..(end + 1)],
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException) { return null; }
    }

    private async Task<ImproveResult> EditAsync(string kind, string userText, CancellationToken ct)
    {
        var model = await TextModelAsync(ct);
        var (text, cost) = await ChatAsync(kind, model, EditorRules, new JsonArray { new JsonObject { ["type"] = "text", ["text"] = userText } }, 0.3, ct);
        var (caption, title) = ParseEditorAnswer(text);
        if (caption.Length == 0) throw new AiException("AI nevrátila žádný popisek. Zkuste to prosím znovu.");
        return new ImproveResult(caption, title, cost);
    }

    /// <summary>Přečte odpověď editora; snese i text okolo JSONu nebo odpověď bez JSONu.</summary>
    public static (string Caption, string Title) ParseEditorAnswer(string text)
    {
        var t = text.Trim();
        var start = t.IndexOf('{');
        var end = t.LastIndexOf('}');
        if (start >= 0 && end > start)
        {
            try
            {
                var o = JsonNode.Parse(t[start..(end + 1)]);
                var cap = o?["popisek"]?.GetValue<string>()?.Trim() ?? "";
                var title = o?["nadpis"]?.GetValue<string>()?.Trim().TrimEnd('.') ?? "";
                if (cap.Length > 0) return (cap, title.Length > 0 ? title : CaptionTitle.From(cap) ?? "");
            }
            catch (JsonException) { /* níže použijeme celý text */ }
        }
        t = t.Trim('`').Trim();
        return (t, CaptionTitle.From(t) ?? "");
    }

    // ---------- volání OpenRouteru ----------

    private async Task<(string Text, double Cost)> ChatAsync(string kind, string model, string? system, JsonArray userContent, double temperature, CancellationToken ct)
    {
        var key = _secrets.Get(KeyName);
        if (string.IsNullOrWhiteSpace(key)) throw new AiException("Není zadaný klíč OpenRouter (nastavení správce, Ctrl+Alt+S).");
        var messages = new JsonArray();
        if (system is not null) messages.Add(new JsonObject { ["role"] = "system", ["content"] = system });
        messages.Add(new JsonObject { ["role"] = "user", ["content"] = userContent });
        var body = new JsonObject
        {
            ["model"] = model,
            ["messages"] = messages,
            ["temperature"] = temperature,
            ["max_tokens"] = 2000,
            ["usage"] = new JsonObject { ["include"] = true },
        };
        using var req = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        req.Headers.Add("X-Title", "Fotokronikar");
        HttpResponseMessage res;
        try { res = await _http.SendAsync(req, ct); }
        catch (HttpRequestException) { throw new AiException("Nepodařilo se spojit s AI. Je počítač připojený k internetu?"); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { throw new AiException("AI neodpověděla včas. Zkuste to prosím znovu."); }
        using (res)
        {
            var json = await res.Content.ReadAsStringAsync(ct);
            if (!res.IsSuccessStatusCode)
            {
                var msg = TryError(json);
                throw new AiException((int)res.StatusCode switch
                {
                    401 => "Klíč OpenRouter není platný. Zkontrolujte ho v nastavení.",
                    402 => "Na účtu OpenRouter došel kredit.",
                    429 => "AI je teď přetížená, zkuste to za chvíli.",
                    _ => "AI vrátila chybu" + (msg is null ? "." : ": " + msg),
                });
            }
            var root = JsonNode.Parse(json)!;
            var text = ExtractText(root["choices"]?[0]?["message"]?["content"]);
            var cost = root["usage"]?["cost"] is JsonNode c && double.TryParse(c.ToString(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0;
            if (cost > 0) { _addCost(cost); _onUsage?.Invoke(kind, model, cost); }
            if (kind == "prepis" && string.IsNullOrWhiteSpace(text)) LogEmpty(model, json);
            return (text, cost);
        }
    }

    /// <summary>Prázdný přepis: do souboru se uloží odpověď AI (bez zvuku), aby šlo zjistit proč.</summary>
    private static void LogEmpty(string model, string json)
    {
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Fotoalbum");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "ai-prazdny.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {model} {Tail(json, 1500)}{Environment.NewLine}");
        }
        catch { }
    }

    /// <summary>Modely, které se právě používají (výchozí nebo vybrané správcem).</summary>
    public async Task<(string Text, string Audio)> ActiveModelsAsync(CancellationToken ct = default)
    {
        string a; try { a = await AudioModelAsync(ct); } catch { a = ""; }
        return (await TextModelAsync(ct), a);
    }

    private static string ExtractText(JsonNode? content) => content switch
    {
        null => "",
        JsonValue v => v.GetValue<string>(),
        JsonArray a => string.Concat(a.Select(p => p?["text"]?.GetValue<string>() ?? "")),
        _ => content.ToString(),
    };

    private static string? TryError(string json)
    {
        try { return JsonNode.Parse(json)?["error"]?["message"]?.GetValue<string>(); }
        catch (JsonException) { return null; }
    }

    private static string Tail(string s, int max) => s.Length <= max ? s : "…" + s[^max..];
}
