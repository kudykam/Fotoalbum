using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Fotoalbum.Core;

namespace Fotoalbum.Server;

internal sealed record TvInput(List<PhotoRecord> Photos, Dictionary<string, string> Kinds);

/// <summary>
/// Fotoalbum jako DLNA/UPnP mediální server (spec. 2.3.2): TV (Samsung AllShare) najde „Fotokronika“,
/// děda listuje dálkovým ovladačem: Pokračovat · roky → alba → fotky. Jen čtení, jen domácí síť.
/// </summary>
internal sealed class DlnaServer : IAsyncDisposable
{
    private const string Cds = "urn:schemas-upnp-org:service:ContentDirectory:1", Cms = "urn:schemas-upnp-org:service:ConnectionManager:1";
    private const string DeviceType = "urn:schemas-upnp-org:device:MediaServer:1";
    private static readonly IPAddress Group = IPAddress.Parse("239.255.255.250");
    private static readonly XNamespace Didl = "urn:schemas-upnp-org:metadata-1-0/DIDL-Lite/", Dc = "http://purl.org/dc/elements/1.1/",
        Upnp = "urn:schemas-upnp-org:metadata-1-0/upnp/", Soap = "http://schemas.xmlsoap.org/soap/envelope/";

    private readonly Func<TvInput> load;
    private readonly Func<string, string> resolve;
    private readonly Func<string, int, CancellationToken, Task<string>> thumb;
    private readonly string positionFile, uuid, friendlyName;
    private readonly bool ssdp;
    private readonly IPAddress bind;
    private readonly CancellationTokenSource stop = new();
    private readonly ConcurrentDictionary<string, byte[]> slides = new();
    private readonly ConcurrentQueue<string> slideOrder = new();
    private readonly SemaphoreSlim renderGate = new(2);
    private readonly object catalogLock = new();
    private TvCatalog? catalog;
    private DateTime catalogAt;
    private WebApplication? host;
    private Socket? socket;

    public int Port { get; private set; }

    public DlnaServer(Func<TvInput> load, Func<string, string> resolve, Func<string, int, CancellationToken, Task<string>> thumb,
        string dataDir, string name = "Fotokronika", bool ssdp = true, IPAddress? bind = null)
    {
        this.load = load; this.resolve = resolve; this.thumb = thumb; this.ssdp = ssdp; friendlyName = name;
        this.bind = bind ?? IPAddress.Any;
        positionFile = Path.Combine(dataDir, "tv-pozice.json");
        var idFile = Path.Combine(dataDir, "tv-server-id.txt");
        try { uuid = File.ReadAllText(idFile).Trim(); } catch { uuid = ""; }
        if (!Guid.TryParse(uuid, out _))
        {
            uuid = Guid.NewGuid().ToString();
            try { File.WriteAllText(idFile, uuid); } catch (IOException) { }
        }
    }

    // ---------- start / konec ----------

    public async Task StartAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(bind, 0));
        host = builder.Build();
        host.Run(Handle);
        await host.StartAsync();
        Port = new Uri(host.Urls.First().Replace("[::]", "localhost").Replace("0.0.0.0", "localhost")).Port;
        if (ssdp) _ = Task.Run(() => SsdpLoop(stop.Token));
    }

    public async ValueTask DisposeAsync()
    {
        stop.Cancel();
        if (ssdp) Announce("ssdp:byebye");
        socket?.Dispose();
        if (host is not null) { await host.StopAsync(TimeSpan.FromSeconds(2)); await host.DisposeAsync(); }
    }

    // ---------- katalog ----------

    internal TvCatalog Catalog()
    {
        lock (catalogLock)
        {
            if (catalog is null || DateTime.UtcNow - catalogAt > TimeSpan.FromSeconds(45))
            {
                var input = load();
                catalog = TvCatalog.Build(input.Photos, input.Kinds);
                catalogAt = DateTime.UtcNow;
            }
            return catalog;
        }
    }

    private record Position(string Photo);
    private string? LastPhoto()
    {
        try { return JsonSerializer.Deserialize<Position>(File.ReadAllText(positionFile))?.Photo; } catch { return null; }
    }
    private void Remember(string photoId)
    {
        try { File.WriteAllText(positionFile, JsonSerializer.Serialize(new Position(photoId))); } catch (IOException) { }
    }

    /// <summary>Složka „Pokračovat“: album poslední zobrazené fotky od ní dál.</summary>
    private (TvAlbum album, List<TvPhoto> photos)? Resume(TvCatalog c)
    {
        var id = LastPhoto();
        if (id is null || !c.AlbumByPhoto.TryGetValue(id, out var album)) return null;
        return (album, TvCatalog.From(album, id));
    }

    // ---------- HTTP ----------

    private static bool Allowed(IPAddress? ip)
    {
        if (ip is null) return false;
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        return IPAddress.IsLoopback(ip) || ip.GetAddressBytes() is [10, _, _, _] or [192, 168, _, _] or [172, >= 16 and <= 31, _, _];
    }

    private async Task Handle(HttpContext ctx)
    {
        if (!Allowed(ctx.Connection.RemoteIpAddress)) { ctx.Response.StatusCode = 403; return; }
        var path = ctx.Request.Path.Value ?? "";
        var method = ctx.Request.Method;
        try
        {
            switch (path)
            {
                case "/dlna/device.xml": await Xml(ctx, DeviceXml()); return;
                case "/dlna/cds.xml": await Xml(ctx, CdsScpd); return;
                case "/dlna/cms.xml": await Xml(ctx, CmsScpd); return;
                case "/dlna/cds/control" when method == "POST": await Control(ctx, true); return;
                case "/dlna/cms/control" when method == "POST": await Control(ctx, false); return;
                case "/dlna/cds/event" or "/dlna/cms/event":
                    ctx.Response.Headers["SID"] = "uuid:" + Guid.NewGuid();
                    ctx.Response.Headers["TIMEOUT"] = "Second-1800";
                    return;
            }
            if ((method is "GET" or "HEAD") && path.StartsWith("/dlna/img/") && path.EndsWith(".jpg"))
            { await Image(ctx, path[10..^4], false); return; }
            if ((method is "GET" or "HEAD") && path.StartsWith("/dlna/tn/") && path.EndsWith(".jpg"))
            { await Image(ctx, path[9..^4], true); return; }
            ctx.Response.StatusCode = 404;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or OperationCanceledException or System.Xml.XmlException)
        {
            if (!ctx.Response.HasStarted) ctx.Response.StatusCode = 500;
        }
    }

    private static async Task Xml(HttpContext ctx, string xml)
    {
        ctx.Response.ContentType = "text/xml; charset=\"utf-8\"";
        await ctx.Response.WriteAsync(xml);
    }

    private async Task Image(HttpContext ctx, string id, bool small)
    {
        var c = Catalog();
        if (!c.ByPhoto.TryGetValue(id, out var photo)) { ctx.Response.StatusCode = 404; return; }
        var full = resolve(photo.Path);
        if (!File.Exists(full)) { ctx.Response.StatusCode = 404; return; }
        byte[] bytes;
        if (small)
            bytes = await File.ReadAllBytesAsync(await thumb(full, 160, ctx.RequestAborted), ctx.RequestAborted);
        else
        {
            var key = string.Join('|', photo.Id, photo.Rotation, photo.Mtime, photo.Date, photo.Caption);
            if (!slides.TryGetValue(key, out bytes!))
            {
                await renderGate.WaitAsync(ctx.RequestAborted);
                try { bytes = await Task.Run(() => TvSlide.Render(full, photo.Rotation, FormatDate(photo.Date), photo.Caption), ctx.RequestAborted); }
                finally { renderGate.Release(); }
                slides[key] = bytes;
                slideOrder.Enqueue(key);
                while (slideOrder.Count > 24 && slideOrder.TryDequeue(out var old)) slides.TryRemove(old, out _);
            }
            if (ctx.Request.Method == "GET") Remember(photo.Id);
        }
        ctx.Response.Headers.CacheControl = "no-store";
        ctx.Response.Headers["transferMode.dlna.org"] = "Interactive";
        ctx.Response.Headers["contentFeatures.dlna.org"] = small ? "DLNA.ORG_PN=JPEG_TN;DLNA.ORG_OP=01;DLNA.ORG_CI=1" : "DLNA.ORG_PN=JPEG_LRG;DLNA.ORG_OP=01;DLNA.ORG_CI=0";
        await Results.File(bytes, "image/jpeg", enableRangeProcessing: true).ExecuteAsync(ctx);
    }

    internal static string? FormatDate(string? date) =>
        date is not null && DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? $"{d.Day}. {d.Month}. {d.Year}" : null;

    // ---------- SOAP ----------

    private async Task Control(HttpContext ctx, bool directory)
    {
        var message = await XDocument.LoadAsync(ctx.Request.Body, LoadOptions.None, ctx.RequestAborted);
        var action = message.Descendants().First(e => e.Name.LocalName == "Body").Elements().First();
        string Arg(string name) => action.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value ?? "";
        var ns = action.Name.Namespace;
        var reply = new List<XElement>();
        var name = action.Name.LocalName;
        if (directory)
        {
            switch (name)
            {
                case "Browse": reply = Browse(ctx, Arg("ObjectID"), Arg("BrowseFlag"), Arg("StartingIndex"), Arg("RequestedCount")); break;
                case "GetSearchCapabilities": reply.Add(new("SearchCaps", "")); break;
                case "GetSortCapabilities": reply.Add(new("SortCaps", "")); break;
                case "GetSystemUpdateID": reply.Add(new("Id", 1)); break;
                default: await Fault(ctx, 401, "Invalid Action"); return;
            }
        }
        else
        {
            switch (name)
            {
                case "GetProtocolInfo":
                    reply.Add(new("Source", "http-get:*:image/jpeg:DLNA.ORG_PN=JPEG_LRG,http-get:*:image/jpeg:DLNA.ORG_PN=JPEG_TN"));
                    reply.Add(new("Sink", "")); break;
                case "GetCurrentConnectionIDs": reply.Add(new("ConnectionIDs", "0")); break;
                case "GetCurrentConnectionInfo":
                    reply.Add(new("RcsID", -1)); reply.Add(new("AVTransportID", -1)); reply.Add(new("ProtocolInfo", ""));
                    reply.Add(new("PeerConnectionManager", "")); reply.Add(new("PeerConnectionID", -1));
                    reply.Add(new("Direction", "Output")); reply.Add(new("Status", "OK")); break;
                default: await Fault(ctx, 401, "Invalid Action"); return;
            }
        }
        var envelope = new XElement(Soap + "Envelope", new XAttribute(XNamespace.Xmlns + "s", Soap),
            new XAttribute(Soap + "encodingStyle", "http://schemas.xmlsoap.org/soap/encoding/"),
            new XElement(Soap + "Body", new XElement(ns + (name + "Response"), new XAttribute(XNamespace.Xmlns + "u", ns.NamespaceName), reply)));
        ctx.Response.Headers["EXT"] = "";
        await Xml(ctx, "<?xml version=\"1.0\"?>" + envelope.ToString(SaveOptions.DisableFormatting));
    }

    private static async Task Fault(HttpContext ctx, int code, string text)
    {
        ctx.Response.StatusCode = 500;
        XNamespace u = "urn:schemas-upnp-org:control-1-0";
        var xml = new XElement(Soap + "Envelope", new XAttribute(XNamespace.Xmlns + "s", Soap),
            new XElement(Soap + "Body", new XElement(Soap + "Fault", new XElement("faultcode", "s:Client"), new XElement("faultstring", "UPnPError"),
                new XElement("detail", new XElement(u + "UPnPError", new XElement(u + "errorCode", code), new XElement(u + "errorDescription", text))))));
        await Xml(ctx, "<?xml version=\"1.0\"?>" + xml.ToString(SaveOptions.DisableFormatting));
    }

    // ---------- obsah ----------

    private XElement Container(string id, string parent, string title, int count, string cls = "object.container.storageFolder") =>
        new(Didl + "container", new XAttribute("id", id), new XAttribute("parentID", parent), new XAttribute("childCount", count),
            new XAttribute("restricted", 1), new XAttribute("searchable", 0), new XElement(Dc + "title", title), new XElement(Upnp + "class", cls));

    private XElement Item(HttpContext ctx, TvPhoto p, string parent, int number)
    {
        var host = "http://" + ctx.Request.Host;
        var text = !string.IsNullOrWhiteSpace(p.Title) ? p.Title : p.Caption.Length > 0 ? p.Caption.Split(['.', '!', '?', '\n'])[0].Trim() : "";
        if (text.Length > 50) text = text[..50].TrimEnd() + "…";
        var title = $"{number:000} · " + (FormatDate(p.Date) ?? "bez data") + (text == "" ? "" : " · " + text);
        var item = new XElement(Didl + "item", new XAttribute("id", p.Id), new XAttribute("parentID", parent), new XAttribute("restricted", 1),
            new XElement(Dc + "title", title));
        if (p.Date is not null) item.Add(new XElement(Dc + "date", p.Date));
        item.Add(new XElement(Upnp + "class", "object.item.imageItem.photo"),
            new XElement(Didl + "res", new XAttribute("protocolInfo", "http-get:*:image/jpeg:DLNA.ORG_PN=JPEG_LRG;DLNA.ORG_OP=01;DLNA.ORG_CI=0"),
                new XAttribute("resolution", "1920x1080"), $"{host}/dlna/img/{p.Id}.jpg"),
            new XElement(Didl + "res", new XAttribute("protocolInfo", "http-get:*:image/jpeg:DLNA.ORG_PN=JPEG_TN;DLNA.ORG_OP=01;DLNA.ORG_CI=1"),
                new XAttribute("resolution", "160x90"), $"{host}/dlna/tn/{p.Id}.jpg"),
            new XElement(Upnp + "albumArtURI", new XAttribute(XNamespace.Get("urn:schemas-dlna-org:metadata-1-0/") + "profileID", "JPEG_TN"),
                $"{host}/dlna/tn/{p.Id}.jpg"));
        return item;
    }

    /// <summary>Potomci kontejneru (nebo on sám) jako DIDL prvky; null = neznámý objekt.</summary>
    internal List<XElement>? Children(HttpContext ctx, TvCatalog c, string id, bool self)
    {
        var resume = Resume(c);
        string ResumeTitle() => "▶ Pokračovat: " + resume!.Value.album.Name + " " + resume.Value.album.Year;
        if (id == "0")
        {
            if (self) return [Container("0", "-1", friendlyName, c.Years.Count + (resume is null ? 0 : 1))];
            var list = new List<XElement>();
            if (resume is not null) list.Add(Container("R", "0", ResumeTitle(), resume.Value.photos.Count));
            list.AddRange(c.Years.Select(y => Container(y.Id, "0", y.Year + " · " + TvCatalog.Plural(y.Count), y.Albums.Count)));
            return list;
        }
        if (id == "R" && resume is not null)
        {
            if (self) return [Container("R", "0", ResumeTitle(), resume.Value.photos.Count)];
            return resume.Value.photos.Select((p, i) => Item(ctx, p, "R", i + 1)).ToList();
        }
        if (c.ByYear.TryGetValue(id, out var year))
        {
            if (self) return [Container(year.Id, "0", year.Year + " · " + TvCatalog.Plural(year.Count), year.Albums.Count)];
            return year.Albums.Select(a => Container(a.Id, year.Id, a.Name + " · " + TvCatalog.Plural(a.Photos.Count), a.Photos.Count, "object.container.album.photoAlbum")).ToList();
        }
        if (c.ByAlbum.TryGetValue(id, out var album))
        {
            var parent = "Y" + TvCatalog.Hash("y|" + album.Year);
            if (self) return [Container(album.Id, parent, album.Name + " · " + TvCatalog.Plural(album.Photos.Count), album.Photos.Count, "object.container.album.photoAlbum")];
            return album.Photos.Select((p, i) => Item(ctx, p, album.Id, i + 1)).ToList();
        }
        if (self && c.ByPhoto.TryGetValue(id, out var photo) && c.AlbumByPhoto.TryGetValue(id, out var home))
            return [Item(ctx, photo, home.Id, home.Photos.IndexOf(photo) + 1)];
        return null;
    }

    private List<XElement> Browse(HttpContext ctx, string id, string flag, string start, string count)
    {
        var c = Catalog();
        var all = Children(ctx, c, id, flag == "BrowseMetadata") ?? throw new InvalidDataException("Neznámý objekt.");
        var from = Math.Clamp(int.TryParse(start, out var s) ? s : 0, 0, all.Count);
        var n = int.TryParse(count, out var r) && r > 0 ? r : all.Count;
        var page = all.Skip(from).Take(n).ToList();
        var didl = new XElement(Didl + "DIDL-Lite", new XAttribute(XNamespace.Xmlns + "dc", Dc), new XAttribute(XNamespace.Xmlns + "upnp", Upnp),
            new XAttribute(XNamespace.Xmlns + "dlna", "urn:schemas-dlna-org:metadata-1-0/"), page);
        return [new("Result", didl.ToString(SaveOptions.DisableFormatting)), new("NumberReturned", page.Count), new("TotalMatches", all.Count), new("UpdateID", 1)];
    }

    // ---------- popis zařízení ----------

    private string DeviceXml() => "<?xml version=\"1.0\"?>" + new XElement(XNamespace.Get("urn:schemas-upnp-org:device-1-0") + "root",
        new XAttribute(XNamespace.Xmlns + "dlna", "urn:schemas-dlna-org:device-1-0"),
        new XElement(XNamespace.Get("urn:schemas-upnp-org:device-1-0") + "specVersion", new XElement(XNamespace.Get("urn:schemas-upnp-org:device-1-0") + "major", 1), new XElement(XNamespace.Get("urn:schemas-upnp-org:device-1-0") + "minor", 0)),
        Dev("device", Dev("deviceType", DeviceType), Dev("friendlyName", friendlyName), Dev("manufacturer", "Fotokronika"), Dev("modelName", "Fotokronika"),
            Dev("UDN", "uuid:" + uuid),
            new XElement(XNamespace.Get("urn:schemas-dlna-org:device-1-0") + "X_DLNADOC", "DMS-1.50"),
            Dev("serviceList",
                Dev("service", Dev("serviceType", Cds), Dev("serviceId", "urn:upnp-org:serviceId:ContentDirectory"), Dev("SCPDURL", "/dlna/cds.xml"), Dev("controlURL", "/dlna/cds/control"), Dev("eventSubURL", "/dlna/cds/event")),
                Dev("service", Dev("serviceType", Cms), Dev("serviceId", "urn:upnp-org:serviceId:ConnectionManager"), Dev("SCPDURL", "/dlna/cms.xml"), Dev("controlURL", "/dlna/cms/control"), Dev("eventSubURL", "/dlna/cms/event"))))
        ).ToString(SaveOptions.DisableFormatting);
    private static XElement Dev(string name, params object[] content) => new(XNamespace.Get("urn:schemas-upnp-org:device-1-0") + name, content);

    private static string Scpd(params (string name, (string arg, string dir, string variable)[] args)[] actions) =>
        "<?xml version=\"1.0\"?><scpd xmlns=\"urn:schemas-upnp-org:service-1-0\"><specVersion><major>1</major><minor>0</minor></specVersion><actionList>" +
        string.Concat(actions.Select(a => $"<action><name>{a.name}</name><argumentList>" +
            string.Concat(a.args.Select(g => $"<argument><name>{g.arg}</name><direction>{g.dir}</direction><relatedStateVariable>{g.variable}</relatedStateVariable></argument>")) +
            "</argumentList></action>")) + "</actionList><serviceStateTable>" +
        string.Concat(actions.SelectMany(a => a.args).Select(g => g.variable).Distinct().Select(v =>
            $"<stateVariable sendEvents=\"no\"><name>{v}</name><dataType>{(v.StartsWith("A_ARG_TYPE_Index") || v.StartsWith("A_ARG_TYPE_Count") || v.EndsWith("UpdateID") || v == "A_ARG_TYPE_ConnectionID" || v is "A_ARG_TYPE_RcsID" or "A_ARG_TYPE_AVTransportID" ? "ui4" : "string")}</dataType></stateVariable>")) +
        "</serviceStateTable></scpd>";

    private static readonly string CdsScpd = Scpd(
        ("Browse", [("ObjectID", "in", "A_ARG_TYPE_ObjectID"), ("BrowseFlag", "in", "A_ARG_TYPE_BrowseFlag"), ("Filter", "in", "A_ARG_TYPE_Filter"),
            ("StartingIndex", "in", "A_ARG_TYPE_Index"), ("RequestedCount", "in", "A_ARG_TYPE_Count"), ("SortCriteria", "in", "A_ARG_TYPE_SortCriteria"),
            ("Result", "out", "A_ARG_TYPE_Result"), ("NumberReturned", "out", "A_ARG_TYPE_Count"), ("TotalMatches", "out", "A_ARG_TYPE_Count"), ("UpdateID", "out", "A_ARG_TYPE_UpdateID")]),
        ("GetSearchCapabilities", [("SearchCaps", "out", "SearchCapabilities")]),
        ("GetSortCapabilities", [("SortCaps", "out", "SortCapabilities")]),
        ("GetSystemUpdateID", [("Id", "out", "SystemUpdateID")]));
    private static readonly string CmsScpd = Scpd(
        ("GetProtocolInfo", [("Source", "out", "SourceProtocolInfo"), ("Sink", "out", "SinkProtocolInfo")]),
        ("GetCurrentConnectionIDs", [("ConnectionIDs", "out", "CurrentConnectionIDs")]),
        ("GetCurrentConnectionInfo", [("ConnectionID", "in", "A_ARG_TYPE_ConnectionID"), ("RcsID", "out", "A_ARG_TYPE_RcsID"), ("AVTransportID", "out", "A_ARG_TYPE_AVTransportID"),
            ("ProtocolInfo", "out", "A_ARG_TYPE_ProtocolInfo"), ("PeerConnectionManager", "out", "A_ARG_TYPE_ConnectionManager"),
            ("PeerConnectionID", "out", "A_ARG_TYPE_ConnectionID"), ("Direction", "out", "A_ARG_TYPE_Direction"), ("Status", "out", "A_ARG_TYPE_ConnectionStatus")]));

    // ---------- SSDP ----------

    private static IEnumerable<UnicastIPAddressInformation> Adapters() =>
        NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork && Allowed(a.Address) && a.PrefixLength > 0);

    private IEnumerable<string> Targets()
    {
        yield return "upnp:rootdevice";
        yield return "uuid:" + uuid;
        yield return DeviceType;
        yield return Cds;
        yield return Cms;
    }
    private string Usn(string nt) => nt == "uuid:" + uuid ? nt : $"uuid:{uuid}::{nt}";
    private const string ServerLine = "Windows/10 UPnP/1.0 Fotokronika/1.0";

    private string Message(string kind, string nt, IPAddress local) =>
        (kind == "reply" ? "HTTP/1.1 200 OK\r\n" : "NOTIFY * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\n") +
        "CACHE-CONTROL: max-age=1800\r\n" +
        (kind == "reply" ? "EXT:\r\nST: " + nt + "\r\n" : "NT: " + nt + "\r\nNTS: " + kind + "\r\n") +
        (kind == "ssdp:byebye" ? "" : $"LOCATION: http://{local}:{Port}/dlna/device.xml\r\n") +
        $"SERVER: {ServerLine}\r\nUSN: {Usn(nt)}\r\n\r\n";

    /// <summary>Ohlásí se (alive) nebo rozloučí (byebye) na všech domácích rozhraních.</summary>
    private void Announce(string nts)
    {
        foreach (var adapter in Adapters())
        {
            try
            {
                using var udp = new UdpClient(new IPEndPoint(adapter.Address, 0)) { Ttl = 2 };
                foreach (var nt in Targets())
                    udp.Send(Encoding.ASCII.GetBytes(Message(nts, nt, adapter.Address)), new IPEndPoint(Group, 1900));
            }
            catch (SocketException) { }
        }
    }

    private async Task SsdpLoop(CancellationToken ct)
    {
        try
        {
            socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            socket.Bind(new IPEndPoint(IPAddress.Any, 1900));
            foreach (var a in Adapters())
                try { socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.AddMembership, new MulticastOption(Group, a.Address)); }
                catch (SocketException) { }
        }
        catch (SocketException) { return; } // port 1900 obsazený – televize server neuvidí, program běží dál
        _ = Task.Run(async () =>
        {
            try { while (!ct.IsCancellationRequested) { Announce("ssdp:alive"); await Task.Delay(TimeSpan.FromMinutes(5), ct); } }
            catch (OperationCanceledException) { }
        });
        var buffer = new byte[2048];
        EndPoint any = new IPEndPoint(IPAddress.Any, 0);
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var got = await socket.ReceiveFromAsync(buffer, SocketFlags.None, any, ct);
                if (got.RemoteEndPoint is IPEndPoint remote && Allowed(remote.Address))
                    _ = Reply(Encoding.ASCII.GetString(buffer, 0, got.ReceivedBytes), remote, ct);
            }
            catch (OperationCanceledException) { return; }
            catch (ObjectDisposedException) { return; }
            catch (SocketException) { if (ct.IsCancellationRequested) return; await Task.Delay(500, ct).ContinueWith(_ => { }); }
        }
    }

    private async Task Reply(string request, IPEndPoint remote, CancellationToken ct)
    {
        if (!request.StartsWith("M-SEARCH", StringComparison.OrdinalIgnoreCase)) return;
        string? Header(string name) => request.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase))?[(name.Length + 1)..].Trim();
        var st = Header("ST");
        if (st is null) return;
        var wanted = st == "ssdp:all" ? Targets().ToList() : Targets().Where(t => t == st).ToList();
        if (wanted.Count == 0) return;
        var mx = int.TryParse(Header("MX"), out var m) ? Math.Clamp(m, 1, 5) : 1;
        var local = Adapters().FirstOrDefault(a => new System.Net.IPNetwork(a.Address, a.PrefixLength).Contains(remote.Address))?.Address;
        if (local is null) return;
        try
        {
            await Task.Delay(Random.Shared.Next(0, mx * 400), ct);
            foreach (var nt in wanted)
                await socket!.SendToAsync(Encoding.ASCII.GetBytes(Message("reply", nt, local)), SocketFlags.None, remote, ct);
        }
        catch (Exception e) when (e is SocketException or ObjectDisposedException or OperationCanceledException) { }
    }
}
