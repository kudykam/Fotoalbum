using Fotoalbum.Core.Ai;

namespace Fotoalbum.Core;

public sealed record StateDto(bool Configured, string? Root, string? RootName, bool ExifToolOk, string? ExifToolVersion,
    string? LastFolder, int PendingWrites, string? Problem, bool AutoImport, int TextSize, int? FolderPanelWidth = null, int? ThumbnailPanelWidth = null, string? ReadingLayout = null, bool SimpleUi = false, bool AutoLocate = true);

/// <param name="OwnTotal">Fotky přímo ve složce (bez podsložek).</param>
/// <param name="First">Nejstarší známé datum fotky ve složce i podsložkách (pro řazení podle data).</param>
public sealed record FolderDto(string Path, string Name, string Kind, bool KindInherited, int Total, int Handled, int Done,
    List<FolderDto> Children, bool Complete, int OwnTotal = 0, int OwnHandled = 0, string? First = null, string? CompletionBatch = null, string? Cover = null, int CoverRotation = 0,
    List<FolderYearDto>? Years = null);

/// <summary>Jen vlastní fotky složky. Nedatované se při zobrazení přiřadí podle názvu složky.</summary>
public sealed record FolderYearDto(string Year, int Count, string Cover, int Rotation, int Handled = 0);

public sealed record FolderCompletionDto(string Batch, List<string> Paths, List<PhotoDto>? Photos);

public sealed record PhotoDto(string Path, string Name, string? Date, string Status, string Caption, bool IsDraft,
    int Rotation, bool Vacation, string? Title, bool WritePending, string? WriteError, string Source, string? Raw, bool PlaceKnown = false);

public sealed record FolderPhotosDto(string Folder, string? LastPhoto, List<PhotoDto> Photos);

public sealed record ReadingPhotoDto(string Path, string Name, string? Date, string? Title, string Caption, int Rotation);
/// <summary>Album (dlaždice) na hlavní stránce Čtení – jen údaje z databáze, bez čtení souborů.</summary>
public sealed record ReadingAlbumSummaryDto(string Path, string Name, string Intro, int Count, string? Cover, int CoverRotation, string? From, string? To);
/// <summary>Otevřené album: fotky složky a pak fotky jejích podsložek.</summary>
public sealed record ReadingAlbumDto(string Path, string Name, string Intro, List<ReadingPhotoDto> Photos);
/// <summary>Podklady pro vyhledávání: všechny už prošlé fotky a složky.</summary>
public sealed record SearchIndexDto(List<SearchFolderDto> Folders, List<SearchPhotoDto> Photos, int Indexed, int Total);
public sealed record SearchFolderDto(string Path, string Name, string Kind, string Intro);
public sealed record SearchPhotoDto(string Path, string? Date, string? Title, string Caption, int Rotation);
public sealed record IndexStatusDto(int Indexed, int Total, bool Running);

public sealed record TrashItemDto(string Path, string Name, string Album);

/// <summary>
/// Druh složky: běžné fotky (výchozí, bez štítku) nebo dovolená (štítek „Dovolená“).
/// Nastavuje se jen té jedné složce; podsložky ho nedědí (spec. 2.14).
/// </summary>
public static class FolderKind
{
    public const string Vacation = "dovolena";
    public const string Everyday = "bezne";
    /// <summary>Starší hodnota z první verze – znamená dovolenou.</summary>
    private const string LegacyTravel = "cestovni";

    public static string? Normalize(string? k) => k switch
    {
        Vacation or LegacyTravel => Vacation,
        Everyday => Everyday,
        _ => null,
    };
}

/// <summary>Jediný vstupní bod pro rozhraní (PC i později tablet). Drží knihovnu, databázi, ExifTool a zapisovač.</summary>
public sealed class FotoalbumService : IDisposable
{
    private readonly AppPaths _paths;
    private readonly SettingsStore _settings;
    private readonly Func<string, IRecycleBin> _recycleFactory;
    private readonly object _lock = new();
    private PhotoLibrary? _library;
    private ExifTool? _exif;
    private string? _problem;

    public FotoalbumService(AppPaths paths, Func<string, IRecycleBin>? recycleFactory = null, TimeSpan? writeDelay = null,
        ISecretStore? secrets = null, HttpMessageHandler? aiHandler = null)
    {
        _paths = paths;
        _settings = new SettingsStore(paths);
        Db = new CatalogDb(paths.CatalogFile);
        Ai = new AiService(aiHandler is null ? new HttpClient() : new HttpClient(aiHandler), secrets ?? new FileSecretStore(paths.DataDir),
            () => _settings.Current, cost => _settings.Update(s => s.AiCostUsd += cost),
            (kind, model, cost) => { try { Db.AddUsage(kind, model, cost); } catch { } });
        _recycleFactory = recycleFactory ?? (root => new FolderRecycleBin(root));
        Thumbs = new Thumbnails(paths.ThumbDir);
        Writer = new MetadataWriter(Db, () => _library, () => _exif, writeDelay);
        Reload();
    }

    public CatalogDb Db { get; }
    public AiService Ai { get; }
    public Thumbnails Thumbs { get; }
    public MetadataWriter Writer { get; }
    public AppSettings Settings => _settings.Current;

    public PhotoLibrary Library => _library ?? throw new InvalidOperationException("Není nastavená složka s fotkami.");

    private void Reload()
    {
        lock (_lock)
        {
            _problem = null;
            _exif = ExifTool.Locate(_settings.Current.ExifToolPath);
            var root = _settings.Current.PhotoRoot;
            _library = null;
            if (string.IsNullOrWhiteSpace(root)) return;
            try { _library = new PhotoLibrary(root); _library.MigrateServiceFolders(); }
            catch (DirectoryNotFoundException) { _problem = $"Složka s fotkami „{root}“ není dostupná. Je připojený disk?"; }
        }
    }

    public StateDto GetState()
    {
        var lib = _library;
        return new StateDto(lib is not null, lib?.Root, lib is null ? null : Path.GetFileName(lib.Root.TrimEnd(Path.DirectorySeparatorChar)),
            _exif is not null, _exif?.TryVersion(), Db.GetState("last_folder"), Writer.PendingCount + Db.CountPendingWrites(), _problem,
            _settings.Current.AutoImport, _settings.Current.TextSize, _settings.Current.FolderPanelWidth, _settings.Current.ThumbnailPanelWidth, _settings.Current.ReadingLayout, Settings.SimpleUi, Settings.AutoLocate);
    }

    /// <summary>Nastaví kanál aktualizací (stable / test).</summary>
    public void SetUpdateChannel(string channel)
    {
        if (channel is not ("stable" or "test")) throw new ArgumentException("Neznámý kanál aktualizací.");
        _settings.Update(s => { s.UpdateChannel = channel; s.UpdateChannelChosen = true; });
    }

    public void Configure(string? photoRoot, string? exifToolPath, bool? autoImport = null, int? textSize = null,
        bool? simpleUi = null, bool? autoLocate = null)
    {
        if (simpleUi.HasValue) _settings.Update(s => s.SimpleUi = simpleUi.Value);
        if (autoLocate.HasValue) _settings.Update(s => s.AutoLocate = autoLocate.Value);
        if (autoImport is { } ai) _settings.Update(s => s.AutoImport = ai);
        if (textSize is { } ts) _settings.Update(s => s.TextSize = Math.Clamp(ts, 80, 140));
        if (photoRoot is not null)
        {
            var full = Path.GetFullPath(photoRoot.Trim().Trim('"'));
            if (!Directory.Exists(full)) throw new DirectoryNotFoundException($"Složka „{full}“ neexistuje.");
            Writer.FlushAll();
            _settings.Update(s => s.PhotoRoot = full);
        }
        if (exifToolPath is not null) _settings.Update(s => s.ExifToolPath = exifToolPath.Trim().Length == 0 ? null : exifToolPath.Trim());
        if (photoRoot != null || exifToolPath != null) Reload();
    }

    public void SetReadingLayout(string layout)
    {
        if (layout is not ("book" or "overlay")) throw new ArgumentException("Neznámé rozložení.");
        _settings.Update(settings => settings.ReadingLayout = layout);
    }

    public void SetPanelWidth(string panel, int? width)
    {
        if (panel is not ("folders" or "thumbnails")) throw new ArgumentException("Neznámý panel.");
        int? size = width is int value ? Math.Clamp(value, 140, 640) : null;
        _settings.Update(settings =>
        {
            if (panel == "folders") settings.FolderPanelWidth = size;
            else settings.ThumbnailPanelWidth = size;
        });
    }

    // ---------- složky ----------

    // Přehled složek na síťovém disku se čte pomalu: poslední výsledek se drží v paměti, vrací se hned
    // a na pozadí se obnovuje (stavy popisků se berou vždy čerstvé z databáze).
    private sealed record Scan(string Root, FolderNode Node, DateTime At);
    private volatile Scan? _scan;
    private int _scanning;

    private sealed record ScanDto(string Path, string Name, List<string> Photos, List<ScanDto> Children);
    private string ScanFile => Path.Combine(_paths.DataDir, "strom-cache.json");

    /// <summary>Přehled složek se ukládá na místní disk, aby se po spuštění ukázal okamžitě (síťový disk se čte ~10 s).</summary>
    private void SaveScan(string root, FolderNode node)
    {
        try
        {
            ScanDto To(FolderNode n) => new(n.Path, n.Name, n.PhotoPaths, n.Children.Select(To).ToList());
            File.WriteAllText(ScanFile, System.Text.Json.JsonSerializer.Serialize(new { root, tree = To(node) }));
        }
        catch { }
    }

    private Scan? LoadScan(string root)
    {
        try
        {
            if (!File.Exists(ScanFile)) return null;
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(ScanFile));
            if (doc.RootElement.GetProperty("root").GetString() != root) return null;
            var dto = System.Text.Json.JsonSerializer.Deserialize<ScanDto>(doc.RootElement.GetProperty("tree").GetRawText(),
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            FolderNode From(ScanDto d) { var n = new FolderNode(d.Path, d.Name); n.PhotoPaths.AddRange(d.Photos); foreach (var c in d.Children) n.Children.Add(From(c)); return n; }
            return dto is null ? null : new Scan(root, From(dto), DateTime.MinValue);
        }
        catch { return null; }
    }

    public FolderDto GetTree(bool fresh = false)
    {
        var lib = Library;
        FolderNode node;
        _scan ??= LoadScan(lib.Root);
        var cached = _scan;
        if (!fresh && cached is { } c && c.Root == lib.Root)
        {
            node = c.Node;
            if (DateTime.UtcNow - c.At > TimeSpan.FromSeconds(15) && Interlocked.CompareExchange(ref _scanning, 1, 0) == 0)
                Task.Run(() =>
                {
                    try { var n = lib.ScanTree(); _scan = new Scan(lib.Root, n, DateTime.UtcNow); SaveScan(lib.Root, n); } catch { }
                    finally { Volatile.Write(ref _scanning, 0); }
                });
        }
        else
        {
            node = lib.ScanTree();
            _scan = new Scan(lib.Root, node, DateTime.UtcNow);
            SaveScan(lib.Root, node);
        }
        var recs = Db.GetPhotos(node.AllPhotoPaths());
        var kinds = Db.GetFolderKinds();
        var completions = Db.GetCompletionBatches();
        var withYears = Settings.SimpleUi;
        return Map(node);

        FolderDto Map(FolderNode n)
        {
            // druh platí jen pro tu jednu složku – podsložky ho nedědí
            var kind = FolderKind.Normalize(kinds.GetValueOrDefault(n.Path)) ?? FolderKind.Everyday;
            var children = n.Children.Select(Map).ToList();
            int done = 0, handled = 0, total = 0;
            string? first = null, cover = null;
            var years = new Dictionary<string, FolderYearDto>();
            foreach (var p in n.PhotoPaths)
            {
                var r = recs.GetValueOrDefault(p);
                var st = r?.Status ?? PhotoStatus.None;
                if (st == PhotoStatus.MarkedDelete) continue;
                cover ??= p;
                if (withYears)
                {
                    var year = r?.DateTaken is { Length: >= 4 } date && int.TryParse(date.AsSpan(0, 4), out var y)
                        && y is >= 1000 and <= 2999 ? date[..4] : "";
                    var isHandled = st is PhotoStatus.Done or PhotoStatus.Manual or PhotoStatus.Skip ? 1 : 0;
                    if (years.TryGetValue(year, out var group))
                        years[year] = group with { Count = group.Count + 1, Handled = group.Handled + isHandled };
                    else
                        years[year] = new FolderYearDto(year, 1, p, r?.Rotation ?? 0, isHandled);
                }
                total++;
                if (st is PhotoStatus.Done or PhotoStatus.Manual) { done++; handled++; }
                else if (st == PhotoStatus.Skip) handled++;
                if (r?.DateTaken is { } d && (first is null || string.CompareOrdinal(d, first) < 0)) first = d;
            }
            foreach (var c in children)
                if (c.First is { } d && (first is null || string.CompareOrdinal(d, first) < 0)) first = d;
            return new FolderDto(n.Path, n.Name, kind, false, total + children.Sum(c => c.Total),
                handled + children.Sum(c => c.Handled), done + children.Sum(c => c.Done), children, total > 0 && handled == total,
                total, handled, first, completions.GetValueOrDefault(n.Path), cover,
                cover == null ? 0 : recs.GetValueOrDefault(cover)?.Rotation ?? 0, withYears ? years.Values.ToList() : null);
        }
    }

    /// <summary>Druh složky – jen její vlastní nastavení, podsložky nedědí.</summary>
    public string KindOf(string folder) =>
        FolderKind.Normalize(Db.GetFolderKinds().GetValueOrDefault(folder)) ?? FolderKind.Everyday;

    public void SetFolderKind(string folder, string? kind) => SetFolderKinds([folder], kind);

    public void SetFolderKinds(IEnumerable<string> folders, string? kind)
    {
        var lib = Library;
        var paths = folders.Select(folder => lib.ToRelative(lib.Resolve(folder))).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        Db.SetFolderKinds(paths, FolderKind.Normalize(kind));
    }

    public FolderCompletionDto CompleteFolder(string folder, string? undoBatch)
    {
        // Před označením načti i starší popisky uložené jen v souborech.
        var photos = undoBatch is null ? OpenFolder(folder).Photos : null;
        var paths = photos?.Select(photo => photo.Path).ToList() ?? Library.ListPhotos(folder);
        var (batch, changed) = Db.SetFolderSkipped(paths, undoBatch, folder);
        if (photos is not null)
        {
            var skipped = new HashSet<string>(changed, StringComparer.OrdinalIgnoreCase);
            photos = photos.Select(photo => skipped.Contains(photo.Path) ? photo with { Status = "skip" } : photo).ToList();
        }
        return new FolderCompletionDto(batch, changed, photos);
    }

    /// <summary>Otevře složku: načte popisky a data ze souborů, které ještě neznáme nebo se změnily.</summary>
    public FolderPhotosDto OpenFolder(string folder, bool quick = false, CancellationToken ct = default)
    {
        var lib = Library;
        var paths = lib.ListPhotos(folder);
        var recs = Db.GetPhotos(paths);
        var toImport = new List<string>();
        if (!quick)
        {
            // velikost a čas souborů se berou z jediného výpisu složky (ne po jednom souboru přes síť)
            var infos = new Dictionary<string, (long Len, long Ticks)>(StringComparer.OrdinalIgnoreCase);
            try { foreach (var fi in new DirectoryInfo(lib.Resolve(folder)).EnumerateFiles()) infos[fi.Name] = (fi.Length, fi.LastWriteTimeUtc.Ticks); } catch { }
            foreach (var p in paths)
            {
                ct.ThrowIfCancellationRequested();
                var (len, ticks) = infos.TryGetValue(System.IO.Path.GetFileName(p), out var known) ? known
                    : (new FileInfo(lib.Resolve(p)) is var f ? (f.Length, f.LastWriteTimeUtc.Ticks) : default);
                if (!recs.TryGetValue(p, out var r) || !r.Imported || r.FileSize != len || r.FileMtime != ticks)
                    toImport.Add(p);
            }
        }
        if (toImport.Count > 0 && _exif is not null)
        {
            var byFull = toImport.ToDictionary(lib.Resolve, p => p, StringComparer.OrdinalIgnoreCase);
            foreach (var m in _exif.Read(byFull.Keys))
            {
                ct.ThrowIfCancellationRequested();
                if (!byFull.TryGetValue(m.Path, out var rel)) continue;
                var fi = new FileInfo(m.Path);
                Db.ApplyImport(rel, m.Caption, m.DateTaken, fi.Length, fi.LastWriteTimeUtc.Ticks);
            }
            recs = Db.GetPhotos(paths);
        }
        var kind = KindOf(folder);
        var list = paths.Select(p => ToDto(p, recs.GetValueOrDefault(p), kind))
            .OrderBy(d => d.Date ?? "9999")
            .ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var last = Db.GetFolder(folder).LastPhoto;
        if (last is not null && !list.Any(d => string.Equals(d.Path, last, StringComparison.OrdinalIgnoreCase))) last = null;
        return new FolderPhotosDto(folder, last, list);
    }

    /// <summary>Dlaždice dovolených jsou dostupné už před dokončením indexu fotek.</summary>
    public List<ReadingAlbumSummaryDto> GetReadingAlbums()
    {
        var lib = Library;
        var intros = Db.GetAlbumIntros();
        var result = new List<ReadingAlbumSummaryDto>();
        foreach (var (path, kind) in Db.GetFolderKinds())
        {
            if (FolderKind.Normalize(kind) != FolderKind.Vacation) continue;
            var directory = lib.Resolve(path);
            if (!Directory.Exists(directory)) continue;
            var photos = Db.GetPhotosUnder(path).Where(photo => !photo.MarkedDelete)
                .OrderBy(photo => photo.DateTaken ?? "9999")
                .ThenBy(photo => photo.Path, StringComparer.CurrentCultureIgnoreCase).ToList();
            var cover = photos.FirstOrDefault(photo => File.Exists(lib.Resolve(photo.Path)));
            var to = photos.LastOrDefault(photo => photo.DateTaken is not null)?.DateTaken;
            result.Add(new ReadingAlbumSummaryDto(path, Path.GetFileName(directory.TrimEnd(Path.DirectorySeparatorChar)),
                intros.GetValueOrDefault(path) ?? "", photos.Count, cover?.Path, cover?.Rotation ?? 0, photos.FirstOrDefault()?.DateTaken, to));
        }
        return result;
    }

    /// <summary>Otevře album z dostupného katalogu a seznamu souborů. Metadata doplňuje indexer.</summary>
    public ReadingAlbumDto GetReadingAlbum(string folder, CancellationToken ct, bool quick = false)
    {
        var lib = Library;
        if (!Directory.Exists(lib.Resolve(folder))) throw new DirectoryNotFoundException("Složka neexistuje.");
        var node = lib.ScanTree(folder, ct);
        var records = quick ? Db.GetPhotos(node.AllPhotoPaths()) : null;
        var photos = new List<ReadingPhotoDto>();
        Add(node);
        return new ReadingAlbumDto(node.Path, node.Name, Db.GetAlbumIntros().GetValueOrDefault(node.Path) ?? "", photos);

        void Add(FolderNode n)
        {
            ct.ThrowIfCancellationRequested();
            if (n.PhotoPaths.Count > 0)
            {
                var own = records is null ? OpenFolder(n.Path, ct: ct).Photos
                    : n.PhotoPaths.Select(path => ToDto(path, records.GetValueOrDefault(path), FolderKind.Everyday))
                        .OrderBy(photo => photo.Date ?? "9999")
                        .ThenBy(photo => photo.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
                photos.AddRange(own.Where(photo => photo.Status != "del").Select(photo => new ReadingPhotoDto(photo.Path, photo.Name, photo.Date, photo.Title,
                    photo.IsDraft ? "" : photo.Caption, photo.Rotation)));
            }
            foreach (var child in n.Children) Add(child);
        }
    }

    /// <summary>Podklady pro vyhledávání (Čtení): složky a všechny fotky, které už program prošel.</summary>
    public SearchIndexDto GetSearchIndex()
    {
        var lib = Library;
        var cached = _scan;
        var root = cached != null && cached.Root == lib.Root && DateTime.UtcNow - cached.At < TimeSpan.FromMinutes(1)
            ? cached.Node : lib.ScanTree();
        var kinds = Db.GetFolderKinds();
        var intros = Db.GetAlbumIntros();
        var all = root.AllPhotoPaths().ToList();
        var recs = Db.GetPhotos(all);
        var folders = new List<SearchFolderDto>();
        void Walk(FolderNode n)
        {
            if (n.TotalPhotos > 0)
                folders.Add(new SearchFolderDto(n.Path, n.Path.Length == 0 ? root.Name : n.Name,
                    FolderKind.Normalize(kinds.GetValueOrDefault(n.Path)) ?? FolderKind.Everyday, intros.GetValueOrDefault(n.Path) ?? ""));
            foreach (var c in n.Children) Walk(c);
        }
        Walk(root);
        var photos = new List<SearchPhotoDto>();
        foreach (var p in all)
        {
            if (!recs.TryGetValue(p, out var r) || !r.Imported || r.MarkedDelete) continue;
            photos.Add(new SearchPhotoDto(p, r.DateTaken, r.Title, r.IsDraft ? "" : r.Caption, r.Rotation));
        }
        return new SearchIndexDto(folders, photos, recs.Values.Count(r => r.Imported), all.Count);
    }

    // ---------- procházení knihovny na pozadí (pro vyhledávání) ----------

    private volatile IndexStatusDto _index = new(0, 0, false);
    public IndexStatusDto IndexStatus => _index;

    /// <summary>
    /// Pomalu a potichu projde všechny složky a načte z fotek data a popisky, aby šly najít.
    /// Po celém průchodu počká a projde znovu (nové fotky z karty, změny jinými programy).
    /// </summary>
    public async Task RunIndexerAsync(TimeSpan startDelay, TimeSpan pause, CancellationToken ct)
    {
        try { await Task.Delay(startDelay, ct); } catch (OperationCanceledException) { return; }
        while (!ct.IsCancellationRequested)
        {
            try { await IndexOnceAsync(pause, ct); }
            catch (OperationCanceledException) { return; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException) { /* zkusí se příště */ }
            _index = _index with { Running = false };
            try { await Task.Delay(TimeSpan.FromMinutes(30), ct); } catch (OperationCanceledException) { return; }
        }
    }

    /// <summary>Jeden průchod knihovnou (veřejné kvůli testům).</summary>
    public async Task IndexOnceAsync(TimeSpan pause, CancellationToken ct)
    {
        if (_library is not { } lib || _exif is null) return;
        var root = lib.ScanTree();
        var folders = new List<FolderNode>();
        void Walk(FolderNode n) { if (n.PhotoPaths.Count > 0) folders.Add(n); foreach (var c in n.Children) Walk(c); }
        Walk(root);
        var total = folders.Sum(f => f.PhotoPaths.Count);
        var indexed = Db.GetPhotos(root.AllPhotoPaths()).Values.Count(r => r.Imported);
        _index = new IndexStatusDto(indexed, total, true);
        foreach (var f in folders)
        {
            ct.ThrowIfCancellationRequested();
            var before = Db.GetPhotos(f.PhotoPaths).Values.Count(r => r.Imported);
            if (before == f.PhotoPaths.Count) continue;
            OpenFolder(f.Path); // načte jen nové a změněné fotky
            indexed += Db.GetPhotos(f.PhotoPaths).Values.Count(r => r.Imported) - before;
            _index = new IndexStatusDto(indexed, total, true);
            await Task.Delay(pause, ct);
        }
        _index = new IndexStatusDto(indexed, total, false);
    }

    public void SetAlbumIntro(string folder, string intro)
    {
        var lib = Library;
        var path = lib.Resolve(folder);
        if (!Directory.Exists(path)) throw new DirectoryNotFoundException("Složka neexistuje.");
        if (intro.Length > 12000) throw new ArgumentException("Úvod může mít nejvýše 12 000 znaků.");
        Db.SetAlbumIntro(lib.ToRelative(path), intro.Trim());
    }

    // ---------- fotky ----------

    public PhotoDto GetPhoto(string path)
    {
        Library.Resolve(path);
        return ToDto(path, Db.GetPhoto(path), KindOf(ParentOf(path)));
    }

    /// <param name="source">Původ textu: „manual“ (psaní/diktát bez korektury) nebo „ai“ (po korektuře).</param>
    /// <param name="raw">Původní diktát, ze kterého AI popisek vytvořila (pro opakovanou korekturu).</param>
    public PhotoDto SaveCaption(string path, string caption, bool isDraft, string? source = null, string? title = null, string? raw = null)
    {
        EnsurePhoto(path);
        var src = source is CaptionSource.Ai or CaptionSource.File ? source : CaptionSource.Manual;
        Db.SaveCaption(path, caption, isDraft, captionSource: src, title: src == CaptionSource.Ai ? title : null, rawDictation: raw);
        Writer.Schedule(path);
        return GetPhoto(path);
    }

    public PhotoDto SetFlags(string path, bool? skip, bool? markedDelete, int? rotation)
    {
        EnsurePhoto(path);
        Db.SetFlags(path, skip, markedDelete, rotation);
        return GetPhoto(path);
    }

    /// <summary>Uživatel opustil fotku: popisek se zapíše do souboru hned (na pozadí) a uloží se pozice.</summary>
    public void Leave(string folder, string path)
    {
        EnsurePhoto(path);
        Db.SetLastPhoto(folder, path);
        Task.Run(() => Writer.WriteNow(path));
    }

    public void SetPosition(string folder, string path)
    {
        EnsurePhoto(path);
        Db.SetLastPhoto(folder, path);
    }

    public List<HistoryEntry> History(string path)
    {
        Library.Resolve(path);
        return Db.GetHistory(path);
    }

    // ---------- AI (diktování a korektura) ----------

    public sealed record AiStatusDto(bool HasKey, string? KeyHint, string? TextModel, string? AudioModel, string DefaultTextModel,
        string? Glossary, string CaptionLength, double CostUsd,
        List<UsageDto> ByKind, List<UsageDto> ByMonth);
    public sealed record UsageDto(string Name, int Count, double Cost);

    public AiStatusDto AiStatus()
    {
        var s = Settings;
        var (kinds, months) = Db.GetUsage();
        return new AiStatusDto(Ai.HasKey, Ai.KeyHint, s.AiTextModel, s.AiAudioModel, AiService.DefaultTextModel, s.Glossary, s.CaptionLength, s.AiCostUsd,
            kinds.Select(k => new UsageDto(k.Kind, k.Count, k.Cost)).ToList(), months.Select(m => new UsageDto(m.Month, m.Count, m.Cost)).ToList());
    }

    public void ConfigureAi(string? key, string? textModel, string? audioModel, string? glossary, string? captionLength)
    {
        if (key is not null) Ai.SetKey(key);
        _settings.Update(s =>
        {
            if (textModel is not null) s.AiTextModel = textModel.Trim().Length == 0 ? null : textModel.Trim();
            if (audioModel is not null) s.AiAudioModel = audioModel.Trim().Length == 0 ? null : audioModel.Trim();
            if (glossary is not null) s.Glossary = glossary.Trim();
            if (captionLength is "kratky" or "stredni" or "delsi") s.CaptionLength = captionLength;
        });
    }

    public PhotoDto SetTitle(string path, string? title)
    {
        EnsurePhoto(path);
        Db.SetTitle(path, title);
        Writer.Schedule(path);
        return GetPhoto(path);
    }

    /// <summary>Hromadně smaže vše vytvořené u fotek (popisek, název, místo, cena AI). Vrací nové stavy fotek.</summary>
    public List<PhotoDto> ResetPhotos(IEnumerable<string> paths)
    {
        var list = new List<PhotoDto>();
        foreach (var path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            EnsurePhoto(path);
            Db.ResetPhoto(path);
            Writer.Schedule(path);
            list.Add(GetPhoto(path));
        }
        return list;
    }

    public double AddPhotoCost(string path, double usd) { EnsurePhoto(path); return usd > 0 ? Db.AddPhotoCost(path, usd) : Db.GetPhotoCost(path); }

    public bool HasPlace(string path) => Db.HasPlace(path);

    public void SavePlace(string path, string place)
    {
        EnsurePhoto(path);
        if (string.IsNullOrWhiteSpace(place)) return;
        Db.SavePlace(path, ParentOf(path), place.Trim(), Db.GetPhoto(path)?.DateTaken);
    }

    /// <summary>Místa už určená u okolních fotek (nejdřív stejná složka, podle blízkosti data), nejvýš 6 různých. Slouží AI jen jako upřesnění.</summary>
    public List<string> KnownPlacesFor(string path)
    {
        var folder = ParentOf(path);
        var i = folder.LastIndexOf('/');
        var parent = i > 0 ? folder[..i] : "";
        var date = Db.GetPhoto(path)?.DateTaken;
        DateTime.TryParse(date, out var d);
        double Dist(string? x) => d != default && DateTime.TryParse(x, out var o) ? Math.Abs((o - d).TotalDays) : 1e9;
        return Db.GetPlaces(folder, parent)
            .OrderBy(x => string.Equals(x.Folder, folder, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(x => Dist(x.Date))
            .Select(x => x.Place).Distinct(StringComparer.OrdinalIgnoreCase).Take(6).ToList();
    }

    /// <summary>Kontext pro korekturu: album, datum a popisky sousedních fotek.</summary>
    public CaptionContext ContextFor(string path)
    {
        EnsurePhoto(path);
        var folder = ParentOf(path);
        var paths = Library.ListPhotos(folder);
        var recs = Db.GetPhotos(paths);
        var ordered = paths.OrderBy(p => recs.GetValueOrDefault(p)?.DateTaken ?? "9999").ThenBy(p => p, StringComparer.CurrentCultureIgnoreCase).ToList();
        var i = ordered.FindIndex(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
        var neighbours = new List<string>();
        foreach (var j in new[] { i - 2, i - 1, i + 1 })
            if (j >= 0 && j < ordered.Count && j != i && recs.GetValueOrDefault(ordered[j]) is { Caption.Length: > 0, IsDraft: false } r)
                neighbours.Add(r.Caption);
        var date = recs.GetValueOrDefault(path)?.DateTaken;
        if (date is not null && DateTime.TryParse(date, out var d)) date = d.ToString("d. M. yyyy");
        return new CaptionContext(AlbumName(folder), date, neighbours, Settings.Glossary ?? "", Settings.CaptionLength, recs.GetValueOrDefault(path)?.Title);
    }

    // ---------- mazání ----------

    public List<TrashItemDto> MarkedForDelete() =>
        Db.GetMarkedForDelete().Select(r => new TrashItemDto(r.Path, Path.GetFileName(r.Path), AlbumName(ParentOf(r.Path)))).ToList();

    /// <summary>Název alba pro uživatele: „Afrika 1998 · Keňa“ (poslední dvě úrovně složek).</summary>
    public static string AlbumName(string folder)
    {
        if (folder.Length == 0) return "Všechny fotky";
        var parts = folder.Split('/');
        return parts.Length == 1 ? parts[0] : $"{parts[^2]} · {parts[^1]}";
    }

    /// <summary>Při zavření: přesunout označené fotky do koše, nebo jim zrušit označení.</summary>
    public int ResolveMarked(bool moveToBin)
    {
        var lib = Library;
        var bin = _recycleFactory(lib.Root);
        var count = 0;
        foreach (var rec in Db.GetMarkedForDelete())
        {
            if (!moveToBin) { Db.SetFlags(rec.Path, markedDelete: false); continue; }
            var full = lib.Resolve(rec.Path);
            if (File.Exists(full)) bin.MoveToBin(full);
            Db.RemovePhoto(rec.Path);
            count++;
        }
        return count;
    }

    // ---------- záloha a ukončení ----------

    /// <summary>Konzistentní záloha databáze do „Fotokronika – databáze (nemazat)/zaloha“ ve složce s fotkami (zálohuje ji Synology Drive).</summary>
    public string? BackupCatalog()
    {
        var lib = _library;
        if (lib is null) return null;
        lib.MigrateServiceFolders();
        var dir = Path.Combine(lib.DatabaseDir, "zaloha");
        var file = Path.Combine(dir, $"katalog-{DateTime.Now:yyyy-MM-dd_HHmmss}.db");
        Db.BackupTo(file);
        foreach (var old in Directory.GetFiles(dir, "katalog-*.db").OrderDescending().Skip(Math.Max(1, Settings.BackupsToKeep)))
            try { File.Delete(old); } catch (IOException) { }
        return file;
    }

    public void Shutdown()
    {
        Writer.FlushAll();
        // Záloha celého katalogu je pomalá, proto se při zavírání dělá jen když poslední není čerstvá (zavírání okna má být rychlé).
        try { if (!RecentBackupExists(TimeSpan.FromHours(6))) BackupCatalog(); } catch (IOException) { /* záloha se zkusí příště */ }
    }

    private bool RecentBackupExists(TimeSpan age)
    {
        var dir = _library is { } lib ? Path.Combine(lib.DatabaseDir, "zaloha") : null;
        if (dir is null || !Directory.Exists(dir)) return false;
        return Directory.EnumerateFiles(dir, "katalog-*.db").Any(f => DateTime.Now - File.GetLastWriteTime(f) < age);
    }

    // ---------- pomocné ----------

    private void EnsurePhoto(string path)
    {
        var full = Library.Resolve(path);
        if (!PhotoLibrary.IsPhotoFile(full) || !File.Exists(full)) throw new FileNotFoundException("Fotka neexistuje.", path);
    }

    private static string ParentOf(string path)
    {
        var i = path.LastIndexOf('/');
        return i < 0 ? "" : path[..i];
    }

    private PhotoDto ToDto(string path, PhotoRecord? r, string folderKind)
    {
        r ??= new PhotoRecord { Path = path };
        var status = r.Status switch
        {
            PhotoStatus.Done => "done", PhotoStatus.Manual => "manual", PhotoStatus.Draft => "draft", PhotoStatus.Skip => "skip",
            PhotoStatus.MarkedDelete => "del", _ => "none",
        };
        return new PhotoDto(path, Path.GetFileName(path), r.DateTaken, status, r.Caption, r.IsDraft, r.Rotation,
            folderKind == FolderKind.Vacation, r.IsDraft ? null : r.Title ?? CaptionTitle.From(r.Caption), r.NeedsFileWrite, r.WriteError,
            r.CaptionSource, r.RawDictation.Length > 0 ? r.RawDictation : null, r.TitleLocked);
    }

    public void Dispose()
    {
        Writer.Dispose();
        Db.Dispose();
    }
}
