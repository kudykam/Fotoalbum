namespace Fotoalbum.Core;

/// <summary>
/// Práce se složkou fotek. Všechny cesty navenek jsou relativní ke kořeni a používají '/'.
/// Každá cesta z venku prochází <see cref="Resolve"/>, aby nešlo vystoupit mimo kořen.
/// </summary>
public sealed class PhotoLibrary
{
    /// <summary>Složky, které aplikace nezobrazuje (zálohy, systémové složky Synology, koš).</summary>
    private static readonly HashSet<string> IgnoredDirs = new(StringComparer.OrdinalIgnoreCase)
    {
        "@eaDir", "#recycle", "#snapshot", "$RECYCLE.BIN", "System Volume Information",
    };

    public PhotoLibrary(string root)
    {
        if (string.IsNullOrWhiteSpace(root)) throw new ArgumentException("Chybí složka s fotkami.");
        Root = Path.GetFullPath(root);
        if (!Directory.Exists(Root)) throw new DirectoryNotFoundException($"Složka {Root} neexistuje.");
    }

    public string Root { get; }

    /// <summary>Servisní složka s databází a zálohami (zálohuje ji Synology Drive). Ve stromu se nezobrazuje.</summary>
    public const string DatabaseFolder = "Fotokronika – databáze (nemazat)";

    /// <summary>Originály fotek před odstraněním starého vepsaného textu (etapa 4). Ve stromu se nezobrazuje.</summary>
    public const string OriginalsFolder = "Fotokronika – originály (nemazat)";

    /// <summary>Název servisní složky z doby, kdy se aplikace jmenovala Fotoalbum.</summary>
    public const string PreviousDatabaseFolder = "Fotoalbum – databáze (nemazat)";

    /// <summary>Název servisní složky z krátké doby, kdy se aplikace jmenovala Fotokronikář (testovací verze).</summary>
    public const string KronikarDatabaseFolder = "Fotokronikář – databáze (nemazat)";

    /// <summary>Starší název servisní složky (před 12. 11. 2026).</summary>
    public const string LegacyDatabaseFolder = "_fotoalbum";
    /// <summary>Starší název složky originálů (jen kvůli kopírování z karty).</summary>
    public const string LegacyOriginalsFolder = "_originaly";

    public string DatabaseDir => Path.Combine(Root, DatabaseFolder);

    public static bool IsPhotoFile(string name)
    {
        var ext = Path.GetExtension(name);
        return ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsIgnoredDir(string name) =>
        name.StartsWith('.') || name.StartsWith('_') || IgnoredDirs.Contains(name)
        || name.Equals(DatabaseFolder, StringComparison.OrdinalIgnoreCase)
        || name.Equals(PreviousDatabaseFolder, StringComparison.OrdinalIgnoreCase)
        || name.Equals(KronikarDatabaseFolder, StringComparison.OrdinalIgnoreCase)
        || name.Equals(OriginalsFolder, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Přejmenuje starou servisní složku „_fotoalbum“ na nový srozumitelný název –
    /// jen pokud je opravdu naše (obsahuje zálohy katalogu), cizí složku nikdy nepřejmenuje.
    /// </summary>
    public void MigrateServiceFolders()
    {
        try
        {
            if (Directory.Exists(DatabaseDir)) return;
            // složky z dob, kdy se aplikace jmenovala Fotokronikář / Fotoalbum (názvy jsou jednoznačně naše)
            foreach (var name in new[] { KronikarDatabaseFolder, PreviousDatabaseFolder })
            {
                var previous = Path.Combine(Root, name);
                if (Directory.Exists(previous)) { Directory.Move(previous, DatabaseDir); return; }
            }
            var oldDir = Path.Combine(Root, LegacyDatabaseFolder);
            if (!Directory.Exists(oldDir)) return;
            var ours = Directory.Exists(Path.Combine(oldDir, "zaloha"))
                && Directory.EnumerateFiles(Path.Combine(oldDir, "zaloha"), "katalog-*.db").Any();
            if (ours) Directory.Move(oldDir, DatabaseDir);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* zkusí se příště */ }
    }

    /// <summary>Převede relativní cestu na absolutní a ověří, že leží uvnitř kořene.</summary>
    public string Resolve(string relative)
    {
        relative ??= "";
        if (relative.Contains('\0')) throw new UnauthorizedAccessException("Neplatná cesta.");
        var combined = Path.GetFullPath(Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar)));
        var rootWithSep = Root.EndsWith(Path.DirectorySeparatorChar) ? Root : Root + Path.DirectorySeparatorChar;
        var cmp = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!combined.Equals(Root, cmp) && !combined.StartsWith(rootWithSep, cmp))
            throw new UnauthorizedAccessException("Cesta mimo složku s fotkami.");
        return combined;
    }

    public string ToRelative(string full)
    {
        var r = Path.GetRelativePath(Root, full).Replace(Path.DirectorySeparatorChar, '/');
        return r == "." ? "" : r;
    }

    public FolderNode ScanTree() => ScanTree("");

    public FolderNode ScanTree(string folder, CancellationToken ct = default)
    {
        var dir = Resolve(folder);
        var root = new FolderNode(ToRelative(dir), Path.GetFileName(dir.TrimEnd(Path.DirectorySeparatorChar)));
        Fill(root, dir, ct);
        return root;
    }

    private void Fill(FolderNode node, string dir, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            foreach (var f in Directory.EnumerateFiles(dir))
                if (IsPhotoFile(f)) node.PhotoPaths.Add(ToRelative(f));
            var dirs = Directory.EnumerateDirectories(dir).Order(StringComparer.CurrentCultureIgnoreCase)
                .Where(d => !IsIgnoredDir(Path.GetFileName(d))).ToList();
            // na síťovém disku trvá každé čtení složky desítky ms až stovky ms – podsložky se čtou souběžně
            var children = new FolderNode[dirs.Count];
            Parallel.For(0, dirs.Count, new ParallelOptions { MaxDegreeOfParallelism = 8, CancellationToken = ct }, i =>
            {
                var child = new FolderNode(ToRelative(dirs[i]), Path.GetFileName(dirs[i]));
                Fill(child, dirs[i], ct);
                children[i] = child;
            });
            foreach (var child in children)
                if (child.TotalPhotos > 0) node.Children.Add(child);
        }
        catch (UnauthorizedAccessException) { /* nepřístupná složka se přeskočí */ }
        catch (IOException) { }
    }

    public List<string> ListPhotos(string folderRelative)
    {
        var dir = Resolve(folderRelative);
        return Directory.EnumerateFiles(dir)
            .Where(IsPhotoFile)
            .Select(ToRelative)
            .Order(StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}

public sealed class FolderNode(string path, string name)
{
    public string Path { get; } = path;
    public string Name { get; } = name;
    public List<string> PhotoPaths { get; } = [];
    public List<FolderNode> Children { get; } = [];
    public int TotalPhotos => PhotoPaths.Count + Children.Sum(c => c.TotalPhotos);
    public IEnumerable<string> AllPhotoPaths() => PhotoPaths.Concat(Children.SelectMany(c => c.AllPhotoPaths()));
}
