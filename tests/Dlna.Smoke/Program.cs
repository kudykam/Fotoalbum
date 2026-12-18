using System.Net;
using System.Text;
using System.Xml.Linq;
using Fotoalbum.Core;
using Fotoalbum.Server;
using SkiaSharp;

// Kontrola DLNA serveru pro televizi bez sítě: katalog roků, Browse, snímky a „Pokračovat“.
var dir = Path.Combine(Path.GetTempPath(), "dlna-smoke-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dir);
try
{
    string Make(string rel, int w, int h)
    {
        var full = Path.Combine(dir, "fotky", rel);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        using var surface = SKSurface.Create(new SKImageInfo(w, h));
        surface.Canvas.Clear(SKColors.SteelBlue);
        using var data = surface.Snapshot().Encode(SKEncodedImageFormat.Jpeg, 80);
        File.WriteAllBytes(full, data.ToArray());
        return full;
    }
    Make("Keňa/a.jpg", 1200, 800); Make("Keňa/Mara/b.jpg", 800, 1200); Make("2018/c.jpg", 600, 400); Make("neznámé/d.jpg", 600, 400);
    PhotoRecord P(string path, string? date, string caption = "", bool del = false, int rot = 0) =>
        new() { Path = path, DateTaken = date, Caption = caption, MarkedDelete = del, Rotation = rot };
    var photos = new List<PhotoRecord>
    {
        P("Keňa/a.jpg", "2019-07-05T10:00:00", "Slon u vodní díry. Je krásný večer a všichni jsou nadšení z toho, co vidí kolem sebe na safari.", rot: 90),
        P("Keňa/Mara/b.jpg", "2019-07-06T10:00:00"),
        P("Keňa/Mara/x.jpg", "2019-07-07T10:00:00", del: true),
        P("2018/c.jpg", "2018-03-01"),
        P("neznámé/d.jpg", null),
    };
    var kinds = new Dictionary<string, string> { ["Keňa"] = "dovolena" };

    // katalog
    var cat = TvCatalog.Build(photos, kinds);
    Check(cat.Years.Select(y => y.Year).SequenceEqual(["2019", "2018", TvCatalog.NoYear]));
    Check(cat.Years[0].Albums.Count == 1 && cat.Years[0].Albums[0].Name == "Keňa" && cat.Years[0].Albums[0].Photos.Count == 2); // podsložka drží dovolenou pohromadě, smazaná se nepočítá
    Check(cat.Years[1].Albums[0].Name == "Fotky z roku 2018");

    await using var server = new DlnaServer(() => new TvInput(photos, kinds), p => Path.Combine(dir, "fotky", p),
        (full, size, ct) => Task.FromResult(full), dir, ssdp: false, bind: IPAddress.Loopback);
    await server.StartAsync();
    using var http = new HttpClient();
    var baseUrl = "http://127.0.0.1:" + server.Port;
    XNamespace s = "http://schemas.xmlsoap.org/soap/envelope/", u = "urn:schemas-upnp-org:service:ContentDirectory:1", didl = "urn:schemas-upnp-org:metadata-1-0/DIDL-Lite/";

    Check(((await http.GetStringAsync(baseUrl + "/dlna/device.xml"))).Contains("MediaServer:1"));
    XDocument.Parse(await http.GetStringAsync(baseUrl + "/dlna/cds.xml"));
    XDocument.Parse(await http.GetStringAsync(baseUrl + "/dlna/cms.xml"));

    async Task<(XDocument list, int total)> Browse(string id, string flag = "BrowseDirectChildren", int start = 0, int count = 0)
    {
        var body = $"<?xml version=\"1.0\"?><s:Envelope xmlns:s=\"{s}\"><s:Body><u:Browse xmlns:u=\"{u}\"><ObjectID>{id}</ObjectID><BrowseFlag>{flag}</BrowseFlag><Filter>*</Filter><StartingIndex>{start}</StartingIndex><RequestedCount>{count}</RequestedCount><SortCriteria></SortCriteria></u:Browse></s:Body></s:Envelope>";
        using var req = new HttpRequestMessage(HttpMethod.Post, baseUrl + "/dlna/cds/control") { Content = new StringContent(body, Encoding.UTF8, "text/xml") };
        req.Headers.Add("SOAPACTION", $"\"{u}#Browse\"");
        var reply = XDocument.Parse(await (await http.SendAsync(req)).Content.ReadAsStringAsync());
        var r = reply.Descendants("Result").Single().Value;
        return (XDocument.Parse(r), (int)reply.Descendants("TotalMatches").Single());
    }
    string Titles(XDocument d) => string.Join(" | ", d.Root!.Elements().Select(e => e.Element(XNamespace.Get("http://purl.org/dc/elements/1.1/") + "title")!.Value));

    var (root, _) = await Browse("0");
    Console.WriteLine(Titles(root));
    Check(root.Root!.Elements().Count() == 3 && root.Root.Elements().First().Attribute("id")!.Value.StartsWith('Y')); // zatím žádné „Pokračovat“
    var year = root.Root.Elements().First().Attribute("id")!.Value;
    var (albums, _) = await Browse(year);
    Console.WriteLine(Titles(albums));
    var albumId = albums.Root!.Elements().Single().Attribute("id")!.Value;
    var (items, total) = await Browse(albumId);
    Console.WriteLine(Titles(items));
    Check(total == 2 && items.Root!.Elements().First().Name == didl + "item");
    var (page, all) = await Browse(albumId, start: 1, count: 1);
    Check(all == 2 && page.Root!.Elements().Count() == 1);
    var (meta, _) = await Browse(items.Root.Elements().First().Attribute("id")!.Value, "BrowseMetadata");
    Check(meta.Root!.Elements().Single().Attribute("parentID")!.Value == albumId);

    // snímek 1920×1080 s popiskem; druhá (otočená) fotka je ta první v albu
    var url = items.Root.Elements().First().Elements(didl + "res").First().Value;
    Check(url.StartsWith(baseUrl + "/dlna/img/") && !url.Contains("Ke"));
    var jpeg = await http.GetByteArrayAsync(url);
    if (Environment.GetEnvironmentVariable("DLNA_SAVE") is { } save) File.WriteAllBytes(save, jpeg);
    using (var bmp = SKBitmap.Decode(jpeg)) Check(bmp.Width == 1920 && bmp.Height == 1080);
    // titulek v dolním pruhu ztmavil spodek oproti modrému pozadí
    using (var bmp = SKBitmap.Decode(jpeg)) Check(bmp.GetPixel(100, 1000).Red < 40 && bmp.GetPixel(100, 1000).Blue < 120);

    // po zobrazení fotky se objeví „Pokračovat“ od ní
    var (root2, _) = await Browse("0");
    Console.WriteLine(Titles(root2));
    Check(root2.Root!.Elements().First().Attribute("id")!.Value == "R" && Titles(root2).StartsWith("▶ Pokračovat: Keňa 2019"));
    var second = items.Root.Elements().Last().Elements(didl + "res").First().Value;
    await http.GetByteArrayAsync(second);
    var (resume, _) = await Browse("R");
    Console.WriteLine(Titles(resume));
    Check(resume.Root!.Elements().Count() == 2 && resume.Root.Elements().First().Attribute("id")!.Value == items.Root.Elements().Last().Attribute("id")!.Value);

    // cizí a neznámé požadavky
    Check((await http.GetAsync(baseUrl + "/dlna/img/0123456789abcdef.jpg")).StatusCode == HttpStatusCode.NotFound);
    Check((await http.GetAsync(baseUrl + "/dlna/img/..%2f..%2fwindows.jpg")).StatusCode == HttpStatusCode.NotFound);
    Console.WriteLine("OK – roky, alba, fotky, snímky a Pokračovat.");
}
finally { try { Directory.Delete(dir, true); } catch { } }

static void Check(bool ok, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
{
    if (!ok) throw new Exception("Chyba při testu DLNA na řádku " + line);
}
