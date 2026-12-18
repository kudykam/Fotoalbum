using System.Runtime.InteropServices;

namespace Fotoalbum.Desktop;

/// <summary>
/// Globální klávesy F13–F18 pro Stream Deck (specifikace 2.16.1). Běžná klávesnice je nemá, takže nekolidují
/// s jinými programy. Fungují, i když okno Fotokroniky není aktivní nebo je zavřené (běží jen ikona u hodin).
/// Pořadí odpovídá tlačítkům Stream Decku Mini 3 × 2: horní řada Předchozí, Diktovat, Další; dolní Zpět, Bez popisku, Schválit a další.
/// </summary>
internal sealed class GlobalKeys : NativeWindow, IDisposable
{
    private const int WmHotkey = 0x0312;
    private const uint ModNoRepeat = 0x4000;
    private const int VkF13 = 0x7C;

    /// <summary>Příkazy pro rozhraní (window.fotoalbum.command) v pořadí F13, F14, … F18.</summary>
    internal static readonly string[] Commands = ["prev", "mic", "next", "undo", "skip", "ok"];

    private readonly Action<string> _pressed;
    private readonly List<int> _registered = [];
    private const long RepeatGapMs = 400;
    private readonly long[] _last = new long[Commands.Length];

    public GlobalKeys(Action<string> pressed)
    {
        _pressed = pressed;
        // okno jen pro zprávy (HWND_MESSAGE), nikde se nezobrazuje
        CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
        for (var i = 0; i < Commands.Length; i++)
        {
            if (RegisterHotKey(Handle, i + 1, ModNoRepeat, (uint)(VkF13 + i))) _registered.Add(i + 1);
            else Log.Error(new InvalidOperationException($"Klávesu F{13 + i} pro Stream Deck se nepodařilo zaregistrovat (používá ji jiný program)."));
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey)
        {
            var index = m.WParam.ToInt32() - 1;
            if (index >= 0 && index < Commands.Length)
            {
                // Stream Deck (hlavně Mobile) někdy ztratí puštění tlačítka a klávesu pak posílá dokola
                // (asi 20× za sekundu). Souvislý proud stejné klávesy je jeden stisk; nový platí až po pauze.
                var now = Environment.TickCount64;
                var held = now - _last[index] < RepeatGapMs;
                _last[index] = now;
                if (!held) _pressed(Commands[index]);
            }
            return;
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        foreach (var id in _registered) UnregisterHotKey(Handle, id);
        _registered.Clear();
        DestroyHandle();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
