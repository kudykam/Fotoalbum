using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Fotoalbum.Core;
using Microsoft.Extensions.FileProviders;

namespace Fotoalbum.Server;

public sealed class ServerOptions
{
    /// <summary>Adresa serveru. Výchozí je jen tento počítač na volném portu.</summary>
    public string Url { get; set; } = "http://127.0.0.1:0";
    public string? DataDir { get; set; }
    /// <summary>Za jak dlouho po startu začne procházení knihovny pro vyhledávání.</summary>
    public TimeSpan IndexStartDelay { get; set; } = TimeSpan.FromSeconds(20);
    public Func<string, IRecycleBin>? RecycleBinFactory { get; set; }
    /// <summary>Výběr složky dialogem Windows (jen v desktopové aplikaci).</summary>
    public Func<Task<string?>>? PickFolder { get; set; }
    /// <summary>Úložiště klíče AI (Windows: DPAPI). Prázdné = soubor v datech aplikace (vývoj).</summary>
    public Fotoalbum.Core.Ai.ISecretStore? Secrets { get; set; }
    /// <summary>Náhradní odpovědi AI pro testy (FOTOALBUM_FAKE_AI=1).</summary>
    public HttpMessageHandler? AiHandler { get; set; }
    /// <summary>Jméno hostitele zobrazené v rozhraní („pc“ = Windows aplikace, „web“ = prohlížeč).</summary>
    public string HostKind { get; set; } = "web";
    /// <summary>Aktualizace (jen Windows aplikace).</summary>
    public IAppUpdates? Updates { get; set; }
    /// <summary>Spustit DLNA server pro televizi (jen desktopová aplikace; vypíná ho i nastavení TvServer).</summary>
    public bool TvServer { get; set; }
}

/// <summary>Běžící server: webové rozhraní + API nad <see cref="FotoalbumService"/>.</summary>
public sealed class RunningServer : IAsyncDisposable
{
    internal RunningServer(WebApplication app, FotoalbumService service, string token, ServerOptions options)
    {
        Options = options;
        App = app;
        Service = service;
        Token = token;
    }

    /// <summary>Počet právě zpracovávaných požadavků (pro pomale.log).</summary>
    internal int InFlight;

    public WebApplication App { get; }
    /// <summary>Nastavení serveru; některé části (např. aktualizace) jde doplnit až po spuštění.</summary>
    public ServerOptions Options { get; }
    public FotoalbumService Service { get; }
    public string Token { get; }
    public string BaseUrl => App.Urls.First().Replace("0.0.0.0", "127.0.0.1").TrimEnd('/');
    /// <summary>Adresa, kterou otevře okno aplikace. Jednorázový klíč se uloží do cookie.</summary>
    public string StartUrl => $"{BaseUrl}/?t={Token}";

    /// <summary>Rozhraní potvrdilo zavření programu (souhrn mazání vyřešen, vše uloženo).</summary>
    public event Action? QuitRequested;
    internal void RaiseQuit() => QuitRequested?.Invoke();

    /// <summary>Zastaví procházení knihovny na pozadí.</summary>
    internal CancellationTokenSource Background { get; } = new();
    internal DlnaServer? Dlna { get; set; }
    internal TabletHost? Tablet { get; set; }

    public async ValueTask DisposeAsync()
    {
        Background.Cancel();
        if (Tablet != null) await Tablet.DisposeAsync();
        if (Dlna is not null) await Dlna.DisposeAsync();
        await App.StopAsync();
        await App.DisposeAsync();
        Service.Dispose();
    }
}

public static class ServerHost
{
    /// <summary>Verze sestavení (např. 0.3.0), bez doplňku za „+“.</summary>
    public static string AppVersion()
    {
        var v = System.Reflection.Assembly.GetEntryAssembly()?
            .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "0.0.0";
        var plus = v.IndexOf('+');
        return plus > 0 ? v[..plus] : v;
    }

    private const string CookieName = "fotoalbum_klic";

    /// <summary>Pomalé požadavky (síťový disk, AI) se zapisují do pomale.log, aby šlo zjistit, co zdržuje.
    /// „čekal“ = jak dlouho požadavek stál ve frontě v okně aplikace (hlavička X-Odeslano), „běžel“ = zpracování na serveru.</summary>
    private static void LogSlow(string dataDir, HttpContext ctx, DateTimeOffset started, int inFlight)
    {
        try
        {
            var ran = (DateTimeOffset.UtcNow - started).TotalMilliseconds;
            var waited = long.TryParse(ctx.Request.Headers["X-Odeslano"], out var sent)
                ? (started - DateTimeOffset.FromUnixTimeMilliseconds(sent)).TotalMilliseconds : 0;
            if (ran < 3000 && waited < 1500) return;
            var file = Path.Combine(dataDir, "pomale.log");
            if (File.Exists(file) && new FileInfo(file).Length > 1_000_000) File.Delete(file);
            File.AppendAllText(file, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {ctx.Request.Method} {ctx.Request.Path} čekal {waited / 1000:0.0} s, běžel {ran / 1000:0.0} s, souběžně {inFlight}, stav {ctx.Response.StatusCode}{Environment.NewLine}");
        }
        catch (IOException) { }
    }

    public static async Task<RunningServer> StartAsync(ServerOptions options)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var paths = new AppPaths(options.DataDir);
        var service = new FotoalbumService(paths, options.RecycleBinFactory,
            secrets: options.Secrets, aiHandler: options.AiHandler);

        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls(options.Url);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);
        builder.Services.AddSingleton<Television>();
        var app = builder.Build();
        var running = new RunningServer(app, service, token, options);

        app.Use(async (ctx, next) =>
        {
            // Ochrana: API přijímá jen požadavky z okna aplikace (cookie s jednorázovým klíčem).
            if (ctx.Request.Path == "/" && ctx.Request.Query["t"] == token)
            {
                ctx.Response.Cookies.Append(CookieName, token, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Strict });
                ctx.Response.Redirect("/");
                return;
            }
            if (ctx.Request.Path.StartsWithSegments("/api") && ctx.Request.Cookies[CookieName] != token)
            {
                ctx.Response.StatusCode = 401;
                await ctx.Response.WriteAsJsonAsync(new { error = "Chybí přístupový klíč. Otevřete Fotokroniku z aplikace." });
                return;
            }
            ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
            var started = DateTimeOffset.UtcNow;
            var inFlight = Interlocked.Increment(ref running.InFlight);
            try { await next(); }
            catch (Exception e) when (ctx.Request.Path.StartsWithSegments("/api") && !ctx.Response.HasStarted)
            {
                ctx.Response.StatusCode = e switch
                {
                    UnauthorizedAccessException => 403,
                    FileNotFoundException or DirectoryNotFoundException => 404,
                    InvalidOperationException => 409,
                    Fotoalbum.Core.Ai.AiException => 503,
                    ArgumentException or JsonException or BadHttpRequestException => 400,
                    _ => 500,
                };
                await ctx.Response.WriteAsJsonAsync(new { error = e.Message });
            }
            finally
            {
                Interlocked.Decrement(ref running.InFlight);
                LogSlow(paths.DataDir, ctx, started, inFlight);
            }
        });

        var ui = new ManifestEmbeddedFileProvider(Assembly.GetExecutingAssembly(), "ui");
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = ui });
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = ui,
            OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache",
        });

        MapApi(app, running, options);
        if (options.HostKind == "pc")
        {
            var tablet = running.Tablet = new TabletHost(running, paths.DataDir, ui);
            app.MapPost("/api/tablet/pair", () => tablet.Pair());
            app.MapPost("/api/tablet/stop", () => tablet.Stop(true));
        }
        await app.StartAsync();
        if (running.Tablet != null) await running.Tablet.Restore();
        if (options.TvServer && running.Service.Settings.TvServer)
        {
            try
            {
                var svc = running.Service;
                running.Dlna = new DlnaServer(
                    () => { try { return new TvInput(svc.Db.GetPhotosUnder(""), svc.Db.GetFolderKinds()); } catch (InvalidOperationException) { return new TvInput([], []); } },
                    p => svc.Library.Resolve(p), (full, size, ct) => svc.Thumbs.GetAsync(full, size, ct), paths.DataDir);
                await running.Dlna.StartAsync();
            }
            catch (Exception e) when (e is IOException or System.Net.Sockets.SocketException or InvalidOperationException)
            { running.Dlna = null; } // televize je navíc – program musí běžet i bez ní
        }
        // pomalé procházení knihovny pro vyhledávání (začne chvíli po startu, mezi složkami pauza)
        _ = Task.Run(() => running.Service.RunIndexerAsync(options.IndexStartDelay, TimeSpan.FromSeconds(1), running.Background.Token));
        return running;
    }

    internal static void MapApi(WebApplication app, RunningServer running, ServerOptions options)
    {
        var s = running.Service;
        var api = app.MapGroup("/api");
        api.MapPost("/tv/find", (Television tv, CancellationToken ct) => tv.Find(ct));
        api.MapPost("/tv/slide", (Television tv, SlideRequest r) => tv.Show(r.Id, r.Jpeg));
        api.MapPost("/tv/session", (Television tv, TvRequest r) => tv.Update(r.Id, r.Stop));

        api.MapGet("/state", () => Results.Json(new
        {
            state = options.HostKind == "tablet" ? s.GetState() with { SimpleUi = true, TextSize = 100, Root = null, AutoImport = false } : s.GetState(),
            host = options.HostKind, canPickFolder = options.PickFolder is not null,
            app = options.Updates?.Info ?? new AppUpdateInfo(AppVersion(), s.Settings.UpdateChannel, false, "unavailable", null, null, null),
        }));

        api.MapPost("/update/check", async () =>
        {
            if (options.Updates is null) return Results.StatusCode(501);
            await options.Updates.CheckNowAsync();
            return Results.Json(options.Updates.Info);
        });
        api.MapPost("/update/channel", async (ChannelRequest r) =>
        {
            if (options.Updates is null) return Results.StatusCode(501);
            await options.Updates.SetChannelAsync(r.Channel);
            return Results.Json(options.Updates.Info);
        });

        api.MapPost("/settings", (SettingsRequest r) =>
        {
            s.Configure(r.PhotoRoot, r.ExifToolPath, r.AutoImport, r.TextSize, r.SimpleUi, r.AutoLocate);
            return Results.Json(s.GetState());
        });

        api.MapPost("/pick-folder", async () =>
        {
            if (options.PickFolder is null) return Results.StatusCode(501);
            var folder = await options.PickFolder();
            return Results.Json(new { folder });
        });

        api.MapPut("/settings/panel", (PanelWidthRequest r) =>
        {
            s.SetPanelWidth(r.Panel, r.Width);
            return Results.Ok();
        });

        api.MapPut("/reading/layout", (ReadingLayoutRequest r) =>
        {
            s.SetReadingLayout(r.Layout);
            return Results.Ok();
        });

        api.MapGet("/reading/albums", () => Results.Json(s.GetReadingAlbums()));
        api.MapGet("/reading/album", (string? path, bool? quick, CancellationToken ct) => Results.Json(s.GetReadingAlbum(path ?? "", ct, quick ?? false)));
        api.MapGet("/search/index", () => Results.Json(s.GetSearchIndex()));
        api.MapGet("/index/status", () => Results.Json(s.IndexStatus));
        api.MapPut("/reading/intro", (AlbumIntroRequest r) =>
        {
            s.SetAlbumIntro(r.Path, r.Intro ?? "");
            return Results.Ok();
        });
        api.MapPost("/ai/search", async (SearchRequest r, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(r.Query) || r.Query.Length > 500) throw new ArgumentException("Neplatný dotaz.");
            return Results.Json(await s.Ai.InterpretSearchAsync(r.Query, DateOnly.FromDateTime(DateTime.Today), ct));
        });

        api.MapGet("/tree", (bool? fresh) => Results.Json(s.GetTree(fresh ?? false)));
        api.MapGet("/folder", (string? path, bool? quick, CancellationToken ct) =>
        {
            var result = s.OpenFolder(path ?? "", quick ?? false, ct);
            PreviewWarmer.Start(s, result, options.HostKind == "tablet");
            return Results.Json(result);
        });
        api.MapPost("/folder/kind", (FolderKindRequest r) => { s.SetFolderKinds(r.Paths ?? [r.Path], r.Kind); return Results.Ok(); });
        api.MapPost("/folder/complete", (FolderCompletionRequest r) => Results.Json(s.CompleteFolder(r.Path, r.UndoBatch)));

        api.MapGet("/photo", (string path) => Results.Json(s.GetPhoto(path)));
        api.MapPut("/photo/caption", (CaptionRequest r) => Results.Json(s.SaveCaption(r.Path, r.Caption ?? "", r.IsDraft, r.Source, r.Title, r.Raw)));
        api.MapPost("/photo/flags", (FlagsRequest r) =>
            Results.Json(s.SetFlags(r.Path, r.Skip, r.MarkedDelete, r.Rotation)));
        api.MapPost("/photo/leave", (PositionRequest r) => { s.Leave(r.Folder, r.Path); return Results.Ok(); });
        api.MapPost("/photo/position", (PositionRequest r) => { s.SetPosition(r.Folder, r.Path); return Results.Ok(); });
        api.MapGet("/photo/history", (string path) => Results.Json(s.History(path)));

        api.MapGet("/thumb", async (string path, int? size, CancellationToken ct) =>
        {
            var full = s.Library.Resolve(path);
            var file = await s.Thumbs.GetAsync(full, Math.Clamp(size ?? 360, 64, 2400), ct);
            return Results.File(file, "image/jpeg", lastModified: File.GetLastWriteTimeUtc(file));
        });
        api.MapGet("/image", (string path) =>
        {
            var full = s.Library.Resolve(path);
            if (!PhotoLibrary.IsPhotoFile(full) || !File.Exists(full)) throw new FileNotFoundException("Fotka neexistuje.");
            return Results.File(full, "image/jpeg", lastModified: File.GetLastWriteTimeUtc(full), enableRangeProcessing: true);
        });

        api.MapGet("/trash", () => Results.Json(s.MarkedForDelete()));

        // ---------- AI: diktování a korektura (specifikace 3) ----------
        api.MapGet("/ai", () => Results.Json(options.HostKind == "tablet" ? s.AiStatus() with { KeyHint = null, Glossary = null } : s.AiStatus()));
        api.MapPost("/ai/settings", (AiSettingsRequest r) =>
        {
            s.ConfigureAi(r.Key, r.TextModel, r.AudioModel, r.Glossary, r.CaptionLength);
            return Results.Json(s.AiStatus());
        });
        api.MapGet("/ai/models", async (CancellationToken ct) =>
        {
            var all = await s.Ai.ListModelsAsync(ct);
            bool Plain(Fotoalbum.Core.Ai.AiModel m) => !m.Id.Contains(":batch") && !m.Id.Contains(":free") && !m.Id.StartsWith("~") && !m.Id.Contains("preview-customtools");
            // korektura: levné textové modely (výstup do 6 $ / 1M tokenů), ne pouze zvukové
            var text = all.Where(Plain).Where(m => !m.Audio || m.Id.StartsWith("google/", StringComparison.Ordinal))
                .Where(m => m.Id.StartsWith("anthropic/claude-haiku", StringComparison.Ordinal)
                    || (m.Id.StartsWith("google/gemini", StringComparison.Ordinal) && (m.Id.Contains("flash") || m.Id.Contains("lite")))
                    || (m.Id.StartsWith("openai/gpt", StringComparison.Ordinal) && (m.Id.Contains("mini") || m.Id.Contains("nano"))))
                .Where(m => m.CompletionPricePerM is > 0 and <= 6)
                .OrderBy(m => m.CompletionPricePerM).Take(25).ToList();
            // přepis řeči: modely se zvukem, cena zvuku do 1 $ a výstup do 5 $ / 1M tokenů
            var audio = all.Where(Plain).Where(m => m.Audio && (m.AudioPricePerM ?? m.PromptPricePerM) is > 0 and <= 1.0 && m.CompletionPricePerM is > 0 and <= 5)
                .OrderBy(m => m.AudioPricePerM ?? m.PromptPricePerM).ToList();
            var (at, aa) = await s.Ai.ActiveModelsAsync(ct);
            return Results.Json(new { text, audio, activeText = at, activeAudio = aa });
        });
        api.MapGet("/ai/active", async (CancellationToken ct) =>
        {
            try { var (t, a) = await s.Ai.ActiveModelsAsync(ct); return Results.Json(new { text = t, audio = a }); }
            catch { return Results.Json(new { text = "", audio = "" }); }
        });
        api.MapPost("/ai/transcribe", async (TranscribeRequest r, CancellationToken ct) =>
        {
            if (string.IsNullOrEmpty(r.Audio) || r.Audio.Length > 20_000_000) throw new ArgumentException("Neplatná nahrávka.");
            var (text, cost) = await s.Ai.TranscribeWithCostAsync(r.Audio, r.Previous ?? "", ct);
            return Results.Json(new { text, cost });
        });
        api.MapPost("/ai/locate", async (LocateRequest r, CancellationToken ct) =>
        {
            if (r.Auto && (!s.Settings.AutoLocate || s.HasPlace(r.Path ?? ""))) return Results.Json(new { places = Array.Empty<object>(), cost = 0.0, skipped = true }); // automatika: místo už známe
            var full = s.Library.Resolve(r.Path ?? "");
            var thumb = await s.Thumbs.GetAsync(full, 1024, ct); // do AI jde jen zmenšený náhled, ne originál
            var (places, cost) = await s.Ai.LocateAsync(await File.ReadAllBytesAsync(thumb, ct), s.ContextFor(r.Path!), s.KnownPlacesFor(r.Path!), ct);
            return Results.Json(new { places = places.Select(x => new { place = x.Place, percent = x.Percent }), cost });
        });
        api.MapPost("/photos/reset", (ResetRequest r) => Results.Json(s.ResetPhotos(r.Paths ?? new())));
        api.MapPost("/photo/cost", (CostRequest r) => Results.Json(new { total = s.AddPhotoCost(r.Path, r.Usd) }));
        api.MapPost("/photo/place", (PlaceRequest r) => { s.SavePlace(r.Path, r.Place ?? ""); return Results.Ok(); });
        api.MapPost("/photo/title", (TitleRequest r) => Results.Json(s.SetTitle(r.Path, r.Title)));
        api.MapPost("/ai/improve", async (ImproveRequest r, CancellationToken ct) =>
        {
            var res = await s.Ai.ImproveAsync(r.Dictation ?? "", s.ContextFor(r.Path), ct);
            return Results.Json(new { caption = res.Caption, title = res.Title, cost = res.CostUsd });
        });
        api.MapPost("/ai/fix", async (FixRequest r, CancellationToken ct) =>
        {
            var res = await s.Ai.FixAsync(r.Caption ?? "", r.Instruction ?? "", s.ContextFor(r.Path), ct);
            return Results.Json(new { caption = res.Caption, title = res.Title, cost = res.CostUsd });
        });

        // Zavření programu: rozhraní nejdřív ukáže souhrn fotek ke smazání, pak pošle rozhodnutí.
        api.MapPost("/quit", (QuitRequest r) =>
        {
            var moved = 0;
            if (r.MoveMarkedToBin is { } bin && s.MarkedForDelete().Count > 0) moved = s.ResolveMarked(bin);
            s.Shutdown();
            running.RaiseQuit();
            return Results.Json(new { moved });
        });
    }
}

public sealed record PanelWidthRequest(string Panel, int? Width);
public sealed record TvRequest(Guid Id, bool Stop);
public sealed record SlideRequest(Guid Id, byte[] Jpeg);
public sealed record ReadingLayoutRequest(string Layout);
public sealed record AlbumIntroRequest(string Path, string? Intro);
public sealed record SearchRequest(string Query);
public sealed record ChannelRequest(string Channel);
public sealed record AiSettingsRequest(string? Key, string? TextModel, string? AudioModel, string? Glossary, string? CaptionLength);
public sealed record TranscribeRequest(string Audio, string? Previous);
public sealed record ImproveRequest(string Path, string? Dictation);
public sealed record LocateRequest(string? Path, bool Auto = false);
public sealed record TitleRequest(string Path, string? Title);
public sealed record ResetRequest(List<string>? Paths);
public sealed record CostRequest(string Path, double Usd);
public sealed record PlaceRequest(string Path, string? Place);
public sealed record FixRequest(string Path, string? Caption, string? Instruction);
public sealed record SettingsRequest(string? PhotoRoot, string? ExifToolPath, bool? AutoImport, int? TextSize, bool? SimpleUi, bool? AutoLocate);
public sealed record FolderKindRequest(string Path, string? Kind, List<string>? Paths = null);
public sealed record FolderCompletionRequest(string Path, string? UndoBatch);
public sealed record CaptionRequest(string Path, string? Caption, bool IsDraft, string? Source = null, string? Title = null, string? Raw = null);
public sealed record FlagsRequest(string Path, bool? Skip, bool? MarkedDelete, int? Rotation);
public sealed record PositionRequest(string Folder, string Path);
public sealed record QuitRequest(bool? MoveMarkedToBin);

/// <summary>Na pozadí připraví náhledy fotek otevřené složky, aby je tablet při listování dostal hned.</summary>
internal static class PreviewWarmer
{
    private static CancellationTokenSource? running;

    public static void Start(FotoalbumService s, FolderPhotosDto folder, bool tablet)
    {
        var cts = new CancellationTokenSource();
        Interlocked.Exchange(ref running, cts)?.Cancel();
        var photos = folder.Photos;
        var from = Math.Max(0, photos.FindIndex(p => string.Equals(p.Path, folder.LastPhoto, StringComparison.OrdinalIgnoreCase)));
        var order = photos.Skip(from).Concat(photos.Take(from)).Take(80).Select(p => p.Path).ToList();
        _ = Task.Run(async () =>
        {
            foreach (var path in order)
            {
                if (cts.IsCancellationRequested) return;
                try
                {
                    var full = s.Library.Resolve(path);
                    await s.Thumbs.GetAsync(full, 640, cts.Token);
                    if (tablet) await s.Thumbs.GetAsync(full, 1920, cts.Token);
                }
                catch (OperationCanceledException) { return; }
                catch { /* poškozená nebo chybějící fotka se přeskočí */ }
            }
        });
    }
}
