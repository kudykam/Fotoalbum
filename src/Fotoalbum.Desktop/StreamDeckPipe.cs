using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace Fotoalbum.Desktop;

/// <summary>
/// Spojení s doplňkem pro Stream Deck (specifikace 2.16.1, krok 2): pojmenovaná roura jen v tomto počítači.
/// Doplněk posílá stisky tlačítek (řádek <c>{"cmd":"next"}</c>), Fotokronika mu posílá stav tlačítek
/// (co je zašedlé, jestli se nahrává a jak dlouho), aby je doplněk mohl živě překreslit.
/// </summary>
internal sealed class StreamDeckPipe : IDisposable
{
    public static string PipeName => "Fotokronika-StreamDeck-" + Environment.UserName;

    private readonly Action<string> _command;
    private readonly SynchronizationContext _ui;
    private readonly CancellationTokenSource _stop = new();
    private readonly object _lock = new();
    private StreamWriter? _writer;
    private string _state = "{\"open\":false}";

    public StreamDeckPipe(Action<string> command, SynchronizationContext ui)
    {
        _command = command;
        _ui = ui;
        _ = Task.Run(LoopAsync);
    }

    /// <summary>Nový stav tlačítek (JSON z rozhraní, nebo <c>{"open":false}</c> po zavření okna).</summary>
    public void SendState(string json)
    {
        lock (_lock)
        {
            if (json == _state) return;
            _state = json;
        }
        Write(json);
    }

    private void Write(string line)
    {
        StreamWriter? w;
        lock (_lock) w = _writer;
        if (w is null) return;
        try { lock (w) { w.WriteLine(line); w.Flush(); } }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
    }

    private async Task LoopAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                await using var pipe = new NamedPipeServerStream(PipeName, PipeDirection.InOut, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(_stop.Token);
                var writer = new StreamWriter(pipe, new UTF8Encoding(false)) { NewLine = "\n" };
                string state;
                lock (_lock) { _writer = writer; state = _state; }
                Write(state);
                using var reader = new StreamReader(pipe, Encoding.UTF8);
                while (await reader.ReadLineAsync(_stop.Token) is { } line)
                {
                    var cmd = ParseCommand(line);
                    if (cmd is not null) _ui.Post(_ => _command(cmd), null);
                }
            }
            catch (OperationCanceledException) { return; }
            catch (IOException) { /* doplněk se odpojil (Stream Deck se zavřel) – čekat na nové spojení */ }
            catch (Exception e) { Log.Error(e); await Task.Delay(2000); }
            finally { lock (_lock) _writer = null; }
        }
    }

    private static string? ParseCommand(string line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);
            var cmd = doc.RootElement.TryGetProperty("cmd", out var c) ? c.GetString() : null;
            return cmd is not null && GlobalKeys.Commands.Contains(cmd) ? cmd : null;
        }
        catch (JsonException) { return null; }
    }

    public void Dispose() => _stop.Cancel();
}
