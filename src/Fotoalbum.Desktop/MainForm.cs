using Fotoalbum.Server;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Fotoalbum.Desktop;

/// <summary>
/// Okno Fotoalba: rozhraní z lokálního serveru zobrazené přes WebView2 (součást Windows 10/11).
/// Zavření okna nejdřív předá rozhraní, aby ukázalo souhrn fotek ke smazání a vše uložilo.
/// Server a hlídání karet běží dál (ikona u hodin).
/// </summary>
internal sealed class MainForm : Form
{
    private readonly WebView2 _web = new() { Dock = DockStyle.Fill };
    private readonly RunningServer _server;
    private bool _allowClose;
    private DateTime _closeAskedAt = DateTime.MinValue;
    private bool _loaded;
    private bool _settingsPending;

    /// <summary>Stav tlačítek pro Stream Deck (JSON), který posílá rozhraní přes chrome.webview.postMessage.</summary>
    public event Action<string>? DeckState;

    public MainForm(RunningServer server)
    {
        _server = server;
        Text = "Fotokronika";
        Icon = TrayContext.AppIcon.Load(new Size(32, 32));
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1000, 640);
        BackColor = Color.FromArgb(245, 247, 245);
        Controls.Add(_web);
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        try
        {
            var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Fotoalbum", "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(userDataFolder: dataDir);
            await _web.EnsureCoreWebView2Async(env);
            var core = _web.CoreWebView2;
#if !DEBUG
            core.Settings.AreDevToolsEnabled = false;
#endif
            core.Settings.IsStatusBarEnabled = false;
            core.NewWindowRequested += (_, a) => a.Handled = true;
            // mikrofon pro diktování povolit jen vlastnímu rozhraní Fotoalba
            core.PermissionRequested += (_, a) =>
            {
                if (a.PermissionKind == CoreWebView2PermissionKind.Microphone && a.Uri.StartsWith(_server.BaseUrl, StringComparison.OrdinalIgnoreCase))
                    a.State = CoreWebView2PermissionState.Allow;
            };
            // „Celá obrazovka“ ve čtení: roztáhnout celé okno přes obrazovku (bez rámečku a hlavního panelu)
            core.ContainsFullScreenElementChanged += (_, _) => SetFullScreen(core.ContainsFullScreenElement);
            core.WebMessageReceived += (_, a) =>
            {
                if (!a.Source.StartsWith(_server.BaseUrl, StringComparison.OrdinalIgnoreCase)) return;
                string? msg = null;
                try { msg = a.TryGetWebMessageAsString(); } catch (ArgumentException) { }
                if (msg is { Length: < 2000 } && msg.StartsWith('{')) DeckState?.Invoke(msg);
            };
            core.NavigationStarting += (_, a) =>
            {
                if (!a.Uri.StartsWith(_server.BaseUrl, StringComparison.OrdinalIgnoreCase)) a.Cancel = true;
            };
            core.NavigationCompleted += async (_, _) =>
            {
                _loaded = true;
                if (_settingsPending) { _settingsPending = false; await Task.Delay(800); ShowSettings(); }
            };
            core.Navigate(_server.StartUrl);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            MessageBox.Show("Chybí součást Windows „Microsoft Edge WebView2“. Nainstalujte ji prosím ze stránek Microsoftu a spusťte Fotokroniku znovu.",
                "Fotokronika", MessageBoxButtons.OK, MessageBoxIcon.Error);
            CloseConfirmed();
        }
        catch (Exception ex)
        {
            Log.Error(ex);
            MessageBox.Show("Okno Fotokroniky se nepodařilo otevřít: " + ex.Message, "Fotokronika", MessageBoxButtons.OK, MessageBoxIcon.Error);
            CloseConfirmed();
        }
    }

    private FormWindowState _stateBeforeFullScreen;
    private bool _fullScreen;

    /// <summary>Přepne okno na celou obrazovku (bez rámečku, přes hlavní panel Windows) a zpět.</summary>
    private void SetFullScreen(bool on)
    {
        if (on == _fullScreen) return;
        _fullScreen = on;
        SuspendLayout();
        if (on)
        {
            _stateBeforeFullScreen = WindowState;
            WindowState = FormWindowState.Normal; // jinak maximalizované okno nepřekryje hlavní panel
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            WindowState = _stateBeforeFullScreen == FormWindowState.Minimized ? FormWindowState.Normal : _stateBeforeFullScreen;
        }
        ResumeLayout();
    }

    /// <summary>Rozhraní potvrdilo zavření (souhrn mazání vyřešen, vše uloženo).</summary>
    public void CloseConfirmed()
    {
        _allowClose = true;
        Close();
    }

    /// <summary>Otevře skryté nastavení (správce) – z menu ikony u hodin.</summary>
    public void ShowSettings()
    {
        if (!_loaded || _web.CoreWebView2 is null) { _settingsPending = true; return; }
        _ = _web.CoreWebView2.ExecuteScriptAsync("window.fotoalbum && window.fotoalbum.showSettings && window.fotoalbum.showSettings()");
    }

    /// <summary>Příkaz ze Stream Decku (F13–F18) – rozhraní ho provede jako stisk tlačítka na obrazovce.</summary>
    public void SendCommand(string command)
    {
        if (!_loaded || _web.CoreWebView2 is null || !GlobalKeys.Commands.Contains(command)) return;
        _ = _web.CoreWebView2.ExecuteScriptAsync($"window.fotoalbum && window.fotoalbum.command && window.fotoalbum.command('{command}')");
    }

    /// <summary>Po zkopírování fotek z karty obnoví strom složek, pokud je okno otevřené.</summary>
    public void RefreshFolders()
    {
        if (_web.CoreWebView2 is not null)
            _ = _web.CoreWebView2.ExecuteScriptAsync("window.fotoalbum && window.fotoalbum.refreshFolders && window.fotoalbum.refreshFolders()");
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        if (_allowClose || _web.CoreWebView2 is null || e.CloseReason == CloseReason.WindowsShutDown)
        {
            if (!_allowClose) _server.Service.Shutdown();
            base.OnFormClosing(e);
            return;
        }
        // Druhé zavření během krátké doby (např. rozhraní neodpovídá): uložit a zavřít bez dotazu.
        if (DateTime.UtcNow - _closeAskedAt < TimeSpan.FromSeconds(8))
        {
            _server.Service.Shutdown();
            base.OnFormClosing(e);
            return;
        }
        e.Cancel = true;
        _closeAskedAt = DateTime.UtcNow;
        await _web.CoreWebView2.ExecuteScriptAsync("window.fotoalbum && window.fotoalbum.requestClose()");
    }
}
