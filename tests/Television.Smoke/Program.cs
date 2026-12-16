using System.Net;
using System.Text.Json;
using System.Xml.Linq;
using Fotoalbum.Server;

// Kontrola přehrávače bez hledání zařízení v domácí síti.
var local = IPAddress.Loopback;
var builder = WebApplication.CreateSlimBuilder();
builder.WebHost.ConfigureKestrel(k => k.Listen(local, 0));
builder.Logging.ClearProviders();
await using var receiver = builder.Build();
var commands = new List<string>();
var urls = new List<string>();
receiver.MapPost("/control", async (HttpContext ctx) =>
{
    var message = await XDocument.LoadAsync(ctx.Request.Body, LoadOptions.None, ctx.RequestAborted);
    var action = message.Descendants().Single(e => e.Name.LocalName == "Body").Elements().Single();
    commands.Add(action.Name.LocalName);
    if (action.Name.LocalName == "SetAVTransportURI")
    {
        var url = action.Element("CurrentURI")!.Value;
        var meta = XDocument.Parse(action.Element("CurrentURIMetaData")!.Value);
        Check(meta.Descendants().Single(e => e.Name.LocalName == "res").Value == url);
        urls.Add(url);
    }
});
await receiver.StartAsync();
try
{
    var control = new Uri(receiver.Urls.Single() + "/control");
    Check(Television.SameDevice(control, local));
    Check(!Television.SameDevice(new Uri("http://192.168.1.2/"), local));
    await using var tv = new Television();
    var devices = tv.Register([new("Test", local, local, control, "urn:schemas-upnp-org:service:AVTransport:1")]);
    var id = JsonSerializer.SerializeToElement(devices)[0].GetProperty("id").GetGuid();
    using var client = new HttpClient(new HttpClientHandler { UseProxy = false });
    byte[] first = [255, 216, 1, 255, 217];
    byte[] second = [255, 216, 2, 255, 217];
    await tv.Show(id, first);
    Check((await client.GetByteArrayAsync(urls.Single())).SequenceEqual(first));
    Check((await client.GetAsync(new Uri(new Uri(urls[0]), "/api/state"))).StatusCode == HttpStatusCode.NotFound);
    await tv.Show(id, second);
    Check((await client.GetAsync(urls[0])).StatusCode == HttpStatusCode.NotFound);
    Check((await client.GetByteArrayAsync(urls[1])).SequenceEqual(second));
    await tv.Update(id, true);
    Check(commands.SequenceEqual(["SetAVTransportURI", "Play", "SetAVTransportURI", "Play", "Stop"]));
    try { await client.GetAsync(urls[1]); throw new Exception("Přenos stále běží."); }
    catch (HttpRequestException) { }
    Console.WriteLine("OK – dvě stránky, ukončení a omezený přístup.");
}
finally { await receiver.StopAsync(); }

static void Check(bool success)
{
    if (!success) throw new Exception("Chyba při testu DLNA.");
}
