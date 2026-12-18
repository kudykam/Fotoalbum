using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Fotoalbum.Core;

namespace Fotoalbum.Server;

internal sealed record TvPhoto(string Id, string Path, string Name, string? Date, string Caption, string? Title, int Rotation, long Mtime);
internal sealed record TvAlbum(string Id, string Name, string Year, List<TvPhoto> Photos);
internal sealed record TvYear(string Id, string Year, List<TvAlbum> Albums)
{
    public int Count => Albums.Sum(a => a.Photos.Count);
}

/// <summary>Strom pro televizi: roky → alba → fotky (stejná pravidla jako výběr roků v programu, spec. 2.17).</summary>
internal sealed partial class TvCatalog
{
    public const string NoYear = "Bez roku";
    public List<TvYear> Years { get; } = new();
    public Dictionary<string, TvYear> ByYear { get; } = new();
    public Dictionary<string, TvAlbum> ByAlbum { get; } = new();
    public Dictionary<string, TvPhoto> ByPhoto { get; } = new();

    [GeneratedRegex(@"(?:^|\D)((?:1[89]|20|21)\d{2})(?!\d)")]
    private static partial Regex YearInName();
    [GeneratedRegex(@"^(?:rok\s*)?(?:1[89]|20|21)\d{2}$", RegexOptions.IgnoreCase)]
    private static partial Regex PlainYear();

    /// <summary>Neprůhlivé číslo místo cesty – televize nikdy nedostane název souboru ani složky.</summary>
    public static string Hash(string text) => Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(text)), 0, 8).ToLowerInvariant();

    private static string Slash(string path) => path.Replace('\\', '/').Trim('/');

    public static TvCatalog Build(IEnumerable<PhotoRecord> photos, IReadOnlyDictionary<string, string> kinds)
    {
        var vacations = kinds.Where(k => FolderKind.Normalize(k.Value) == FolderKind.Vacation).Select(k => Slash(k.Key)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var groups = new Dictionary<(string year, string album), (string name, List<TvPhoto> list)>();
        foreach (var p in photos)
        {
            if (p.MarkedDelete) continue;
            var path = Slash(p.Path);
            var parts = path.Split('/');
            var folders = parts[..^1];
            var date = p.DateTaken is { Length: >= 10 } d && DateTime.TryParseExact(d[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ? d[..10] : null;
            var year = date is not null && int.Parse(date[..4]) is >= 1800 and <= 2199 ? date[..4] : null;
            year ??= folders.Reverse().Select(f => YearInName().Match(f)).FirstOrDefault(m => m.Success)?.Groups[1].Value ?? NoYear;
            // album = nejvyšší složka označená jako dovolená, jinak složka fotky
            var albumPath = "";
            for (var i = 0; i < folders.Length && albumPath == ""; i++)
                if (vacations.Contains(string.Join('/', folders[..(i + 1)]))) albumPath = string.Join('/', folders[..(i + 1)]);
            if (albumPath == "") albumPath = string.Join('/', folders);
            var key = (year, albumPath);
            if (!groups.TryGetValue(key, out var g))
            {
                var last = albumPath == "" ? "" : albumPath.Split('/')[^1];
                var name = last == "" ? "Ostatní fotky" : PlainYear().IsMatch(last.Trim()) ? "Fotky z roku " + year : last;
                groups[key] = g = (name, new());
            }
            g.list.Add(new TvPhoto(Hash("p|" + path), path, parts[^1], date, p.IsDraft ? "" : p.Caption.Trim(), p.Title, p.Rotation, p.FileMtime));
        }

        var catalog = new TvCatalog();
        foreach (var byYear in groups.GroupBy(g => g.Key.year))
        {
            var albums = new List<TvAlbum>();
            foreach (var ((year, albumPath), (name, list)) in byYear)
            {
                list.Sort((a, b) => string.CompareOrdinal(a.Date ?? "9999", b.Date ?? "9999") is var c and not 0 ? c
                    : StringComparer.OrdinalIgnoreCase.Compare(a.Path, b.Path));
                var album = new TvAlbum("A" + Hash("a|" + year + "|" + albumPath), name, year, list);
                albums.Add(album);
                catalog.ByAlbum[album.Id] = album;
                foreach (var ph in list) { catalog.ByPhoto[ph.Id] = ph; catalog.AlbumByPhoto[ph.Id] = album; }
            }
            albums.Sort((a, b) => string.CompareOrdinal(a.Photos[0].Date ?? "9999", b.Photos[0].Date ?? "9999") is var c and not 0 ? c
                : StringComparer.CurrentCultureIgnoreCase.Compare(a.Name, b.Name));
            var y = new TvYear("Y" + Hash("y|" + byYear.Key), byYear.Key, albums);
            catalog.Years.Add(y);
            catalog.ByYear[y.Id] = y;
        }
        catalog.Years.Sort((a, b) => a.Year == NoYear ? 1 : b.Year == NoYear ? -1 : string.CompareOrdinal(b.Year, a.Year));
        return catalog;
    }

    /// <summary>Album, ve kterém fotka v televizi leží (při více rocích u dovolené jedno z nich).</summary>
    public Dictionary<string, TvAlbum> AlbumByPhoto { get; } = new();

    /// <summary>Fotky alba od dané fotky dál; po konci od začátku (aby šla prezentace dokola).</summary>
    public static List<TvPhoto> From(TvAlbum album, string photoId)
    {
        var i = album.Photos.FindIndex(p => p.Id == photoId);
        return i <= 0 ? album.Photos : album.Photos[i..].Concat(album.Photos[..i]).ToList();
    }

    public static string Plural(int n) => n.ToString("N0", CultureInfo.GetCultureInfo("cs")) + (n == 1 ? " fotka" : n is >= 2 and <= 4 ? " fotky" : " fotek");
}
