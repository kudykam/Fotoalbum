using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Xml.Linq;

namespace Fotoalbum.Server;

// Jen ovládání přijímače. Hlavní server s katalogem zůstává na loopbacku.
internal sealed class Television : IAsyncDisposable
{
    internal record Receiver(string Name, IPAddress Local, IPAddress Remote, Uri Control, string Service);
    private readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false, UseCookies = false })
        { Timeout = TimeSpan.FromSeconds(4), MaxResponseContentBufferSize = 512 * 1024 };
    private readonly SemaphoreSlim gate = new(1);
    private System.Collections.Concurrent.ConcurrentDictionary<Guid, Receiver> found = new();
    private Receiver? target;
    private WebApplication? host;
    private Guid session;
    private volatile Frame? frame;
    private record Frame(string Path, byte[] Bytes);
    private DateTime expires;
    private readonly Timer timer;

    public Television()
    {
        timer = new Timer(async _ => await Expire(), null, 10000, 10000);
    }

    private static bool Private(IPAddress ip) => ip.GetAddressBytes() is
        [10, _, _, _] or [192, 168, _, _] or [172, >= 16 and <= 31, _, _];

    internal static bool SameDevice(Uri uri, IPAddress ip) =>
        uri.Scheme == "http" && uri.Host == ip.ToString() && uri.UserInfo == "" && uri.Port > 0;

    private async Task<IEnumerable<Receiver>> Discover(UnicastIPAddressInformation adapter, CancellationToken ct)
    {
        var local = adapter.Address;
        var network = new System.Net.IPNetwork(local, adapter.PrefixLength);
        var result = new List<Receiver>();
        try
        {
            using var udp = new UdpClient(new IPEndPoint(local, 0)) { Ttl = 1 };
            const string request = "M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: \"ssdp:discover\"\r\nMX: 2\r\nST: urn:schemas-upnp-org:device:MediaRenderer:1\r\n\r\n";
            await udp.SendAsync(Encoding.ASCII.GetBytes(request), new IPEndPoint(IPAddress.Parse("239.255.255.250"), 1900), ct);
            var locations = new Dictionary<IPAddress, Uri>();
            using var wait = CancellationTokenSource.CreateLinkedTokenSource(ct);
            wait.CancelAfter(2600);
            try
            {
                while (locations.Count < 12)
                {
                    var reply = await udp.ReceiveAsync(wait.Token);
                    var ip = reply.RemoteEndPoint.Address;
                    if (!Private(ip) || !network.Contains(ip) || ip.Equals(local)) continue;
                    var line = Encoding.ASCII.GetString(reply.Buffer).Split('\n')
                        .FirstOrDefault(l => l.StartsWith("location:", StringComparison.OrdinalIgnoreCase));
                    if (Uri.TryCreate(line?[9..].Trim(), UriKind.Absolute, out var url) && SameDevice(url, ip))
                        locations.TryAdd(ip, url);
                }
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
            foreach (var (ip, url) in locations)
            {
                try
                {
                    var xml = XDocument.Parse(await http.GetStringAsync(url, ct));
                    string? Value(XContainer x, string name) => x.Descendants().FirstOrDefault(e => e.Name.LocalName == name)?.Value.Trim();
                    foreach (var s in xml.Descendants().Where(e => e.Name.LocalName == "service"))
                    {
                        var type = Value(s, "serviceType");
                        if (type is not ("urn:schemas-upnp-org:service:AVTransport:1" or "urn:schemas-upnp-org:service:AVTransport:2")) continue;
                        if (!Uri.TryCreate(url, Value(s, "controlURL"), out var control) || !SameDevice(control, ip)) continue;
                        result.Add(new(Value(xml, "friendlyName") ?? "TV", local, ip, control, type));
                        break;
                    }
                }
                catch (Exception e) when (e is HttpRequestException or System.Xml.XmlException or TaskCanceledException) { }
            }
        }
        catch (SocketException) { }
        return result;
    }

    public async Task<object> Find(CancellationToken ct)
    {
        var adapters = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses).Where(a => Private(a.Address) && a.PrefixLength > 0);
        var devices = await Task.WhenAll(adapters.Select(a => Discover(a, ct)));
        return Register(devices.SelectMany(d => d));
    }

    internal object Register(IEnumerable<Receiver> devices)
    {
        var list = devices.DistinctBy(d => d.Remote).ToDictionary(_ => Guid.NewGuid());
        found = new(list);
        return list.Select(p => new { id = p.Key, name = p.Value.Name, address = p.Value.Remote.ToString() });
    }

    private async Task Command(Receiver tv, string action, params XElement[] args) => await CommandText(tv, action, args);

    private async Task<string> CommandText(Receiver tv, string action, params XElement[] args)
    {
        XNamespace soap = "http://schemas.xmlsoap.org/soap/envelope/";
        var xml = new XElement(soap + "Envelope", new XAttribute(XNamespace.Xmlns + "s", soap),
            new XAttribute(soap + "encodingStyle", "http://schemas.xmlsoap.org/soap/encoding/"),
            new XElement(soap + "Body", new XElement(XName.Get(action, tv.Service),
                new XAttribute(XNamespace.Xmlns + "u", tv.Service), new XElement("InstanceID", 0), args)));
        using var request = new HttpRequestMessage(HttpMethod.Post, tv.Control);
        request.Headers.Add("SOAPACTION", $"\"{tv.Service}#{action}\"");
        request.Content = new StringContent(xml.ToString(SaveOptions.DisableFormatting), Encoding.UTF8, "text/xml");
        using var response = await http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    private async Task Start(Receiver tv, Guid id)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(tv.Local, 0));
        host = builder.Build();
        session = id;
        target = tv;
        host.Run(async ctx =>
        {
            var current = frame;
            if (current == null || !tv.Remote.Equals(ctx.Connection.RemoteIpAddress) ||
                ctx.Request.Path.Value != current.Path || ctx.Request.Method is not ("GET" or "HEAD"))
            {
                ctx.Response.StatusCode = 404;
                return;
            }
            ctx.Response.Headers.CacheControl = "no-store";
            ctx.Response.Headers["transferMode.dlna.org"] = "Interactive";
            ctx.Response.Headers["contentFeatures.dlna.org"] = "DLNA.ORG_PN=JPEG_LRG;DLNA.ORG_OP=01;DLNA.ORG_CI=1";
            await Results.File(current.Bytes, "image/jpeg", enableRangeProcessing: true).ExecuteAsync(ctx);
        });
        await host.StartAsync();
    }

    public async Task Show(Guid id, byte[] jpeg)
    {
        if (jpeg.Length is < 4 or > 4000000 || jpeg[0] != 255 || jpeg[1] != 216) throw new ArgumentException("Neplatný snímek.");
        await gate.WaitAsync();
        try
        {
            if (host == null)
            {
                if (!found.TryRemove(id, out var device)) throw new InvalidOperationException("Vyhledejte televizi znovu.");
                await Start(device, id);
            }
            if (id != session) throw new InvalidOperationException("Televize už promítá jiné album.");
            expires = DateTime.UtcNow.AddSeconds(70);
            frame = new Frame($"/{Guid.NewGuid():N}.jpg", jpeg);
            var url = host!.Urls.Single() + frame.Path;
            XNamespace didl = "urn:schemas-upnp-org:metadata-1-0/DIDL-Lite/";
            XNamespace dc = "http://purl.org/dc/elements/1.1/";
            XNamespace upnp = "urn:schemas-upnp-org:metadata-1-0/upnp/";
            var meta = new XElement(didl + "DIDL-Lite", new XAttribute(XNamespace.Xmlns + "dc", dc),
                new XAttribute(XNamespace.Xmlns + "upnp", upnp),
                new XElement(didl + "item", new XAttribute("id", "1"), new XAttribute("parentID", "0"), new XAttribute("restricted", "1"),
                new XElement(dc + "title", "Fotokronika"), new XElement(upnp + "class", "object.item.imageItem.photo"),
                new XElement(didl + "res", new XAttribute("protocolInfo", "http-get:*:image/jpeg:DLNA.ORG_PN=JPEG_LRG"),
                    new XAttribute("resolution", "1920x1080"), new XAttribute("size", jpeg.Length), url)));
            await Command(target!, "SetAVTransportURI", new XElement("CurrentURI", url), new XElement("CurrentURIMetaData", meta.ToString(SaveOptions.DisableFormatting)));
            // Play jen když ho TV potřebuje: zbytečný Play vysouvá ovládací lištu přehrávače (LG) u každé fotky (2.22)
            if (!await IsPlaying(target!)) await Command(target!, "Play", new XElement("Speed", 1));
        }
        catch
        {
            if (session == id) await Close();
            throw;
        }
        finally { gate.Release(); }
    }

    private async Task<bool> IsPlaying(Receiver tv)
    {
        try
        {
            var reply = await CommandText(tv, "GetTransportInfo");
            return reply.Contains("<CurrentTransportState>PLAYING<", StringComparison.OrdinalIgnoreCase)
                || reply.Contains("<CurrentTransportState>TRANSITIONING<", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { return false; }
    }

    private async Task Close()
    {
        frame = null;
        if (host == null) return;
        var old = host;
        host = null;
        try { await Command(target!, "Stop"); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { }
        await old.StopAsync(TimeSpan.FromSeconds(2));
        await old.DisposeAsync();
    }

    private async Task Expire()
    {
        await gate.WaitAsync();
        try { if (host != null && DateTime.UtcNow > expires) await Close(); }
        catch (Exception) { /* časovač nesmí ukončit aplikaci */ }
        finally { gate.Release(); }
    }

    public async Task Update(Guid id, bool stop)
    {
        await gate.WaitAsync();
        try
        {
            if (stop) found.TryRemove(id, out _);
            if (id != session || host == null) return;
            if (stop) await Close();
            else expires = DateTime.UtcNow.AddSeconds(70);
        }
        finally { gate.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        await timer.DisposeAsync();
        await gate.WaitAsync();
        try { await Close(); http.Dispose(); }
        finally { gate.Release(); }
    }
}
