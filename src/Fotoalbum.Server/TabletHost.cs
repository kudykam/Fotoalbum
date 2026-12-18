using System.Net;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.FileProviders;
using QRCoder;

namespace Fotoalbum.Server;

// Samostatný HTTPS port pouze po zapnutí správcem. Stejná knihovna i TV jako na PC.
internal sealed class TabletHost(RunningServer pc, string dir, IFileProvider ui) : IAsyncDisposable
{
    readonly SemaphoreSlim gate = new(1);
    readonly string file = Path.Combine(dir, "tablet.pfx");
    readonly string paired = Path.Combine(dir, "tablet.sha256");
    WebApplication? host;
    X509Certificate2? cert;
    volatile string? hash;
    string? ticket;
    DateTime expires;
    string? address;
    const int Port = 48732;

    static UnicastIPAddressInformation Adapter() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(n => n.OperationalStatus == OperationalStatus.Up)
        .Select(n => n.GetIPProperties()).OrderByDescending(p => p.GatewayAddresses.Count > 0)
        .SelectMany(p => p.UnicastAddresses)
        .FirstOrDefault(a => a.PrefixLength > 0 && a.Address.GetAddressBytes() is
            [10, _, _, _] or [192, 168, _, _] or [172, >= 16 and <= 31, _, _])
        ?? throw new InvalidOperationException("Připojte počítač k domácí síti.");

    public async Task Restore()
    {
        if (!File.Exists(paired) || !File.Exists(file)) return;
        try { hash = File.ReadAllText(paired); await Start(); }
        catch (Exception e) { pc.App.Logger.LogWarning("Tablet nelze připojit: {Error}", e.Message); }
    }

    async Task Start()
    {
        if (host != null) return;
        var adapter = Adapter();
        var network = new System.Net.IPNetwork(adapter.Address, adapter.PrefixLength);
        address = adapter.Address.ToString();
        if (!File.Exists(file))
        {
            using var key = RSA.Create(2048);
            var req = new CertificateRequest("CN=Fotokronika", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var c = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(10));
            File.WriteAllBytes(file, c.Export(X509ContentType.Pfx));
        }
        cert?.Dispose();
        // Windows Schannel potřebuje při TLS klíč dostupný v profilu uživatele.
        cert = X509CertificateLoader.LoadPkcs12FromFile(file, null, X509KeyStorageFlags.UserKeySet);
        var b = WebApplication.CreateBuilder();
        b.Logging.SetMinimumLevel(LogLevel.Warning);
        b.WebHost.ConfigureKestrel(k => k.Listen(adapter.Address, Port, l => l.UseHttps(cert)));
        b.Services.AddSingleton(pc.App.Services.GetRequiredService<Television>());
        var app = b.Build();
        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers.CacheControl = "no-store";
            var auth = ctx.Request.Headers.Authorization.ToString();
            if (ctx.Connection.RemoteIpAddress is not {} ip || !network.Contains(ip) || !auth.StartsWith("Bearer "))
            { ctx.Response.StatusCode = 403; return; }
            var key = auth[7..];
            if (ctx.Request.Path == "/pair" && HttpMethods.IsPost(ctx.Request.Method))
            {
                string secret;
                lock (this)
                {
                    if (ticket != key || DateTime.UtcNow >= expires) { ctx.Response.StatusCode = 401; return; }
                    secret = RandomNumberGenerator.GetHexString(64);
                    File.WriteAllText(paired, Digest(secret));
                    hash = Digest(secret);
                    ticket = null;
                    ctx.Response.ContentType = "text/plain";
                }
                await ctx.Response.WriteAsync(secret);
                return;
            }
            if (hash != Digest(key)) { ctx.Response.StatusCode = 401; return; }
            var path = ctx.Request.Path.Value!;
            if (path.StartsWith("/api", StringComparison.OrdinalIgnoreCase) && !Allowed.Contains(path))
            { ctx.Response.StatusCode = 403; return; }
            try { await next(); }
            catch (Exception e) when (!ctx.Response.HasStarted)
            {
                ctx.Response.StatusCode = 400;
                await ctx.Response.WriteAsJsonAsync(new { error = e.Message });
            }
        });
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = ui });
        app.UseStaticFiles(new StaticFileOptions { FileProvider = ui });
        ServerHost.MapApi(app, pc, new ServerOptions { HostKind = "tablet" });
        try { await app.StartAsync(); host = app; }
        catch { await app.DisposeAsync(); throw; }
    }

    static string Digest(string key) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key)));
    static readonly HashSet<string> Allowed = new(StringComparer.Ordinal)
    {
        "/api/state", "/api/reading/layout", "/api/reading/albums", "/api/reading/album", "/api/reading/intro",
        "/api/tv/find", "/api/tv/slide", "/api/tv/session", "/api/search/index", "/api/index/status",
        "/api/tree", "/api/folder", "/api/folder/kind", "/api/folder/complete", "/api/photo", "/api/photo/caption",
        "/api/photo/flags", "/api/photo/leave", "/api/photo/position", "/api/photo/history", "/api/thumb",
        "/api/image", "/api/ai", "/api/ai/search", "/api/ai/active", "/api/ai/transcribe", "/api/ai/locate",
        "/api/photo/cost", "/api/photo/place", "/api/photo/title", "/api/ai/improve", "/api/ai/fix", "/api/photos/reset"
    };

    public async Task<object> Pair()
    {
        await gate.WaitAsync();
        try
        {
            await Start();
            lock (this)
            {
                ticket = RandomNumberGenerator.GetHexString(48);
                expires = DateTime.UtcNow.AddMinutes(5);
                var value = $"FK1|{address}|{cert!.GetCertHashString(HashAlgorithmName.SHA256)}|{ticket}";
                var png = PngByteQRCodeHelper.GetQRCode(value, QRCodeGenerator.ECCLevel.M, 7);
                return new { qr = Convert.ToBase64String(png), address };
            }
        }
        finally { gate.Release(); }
    }

    public async Task Stop(bool revoke)
    {
        await gate.WaitAsync();
        try
        {
            lock (this)
            {
                ticket = hash = null;
                if (revoke) File.Delete(paired);
            }
            if (host != null) { await host.StopAsync(); await host.DisposeAsync(); host = null; }
            cert?.Dispose();
        }
        finally { gate.Release(); }
    }
    public async ValueTask DisposeAsync() => await Stop(false);
}
