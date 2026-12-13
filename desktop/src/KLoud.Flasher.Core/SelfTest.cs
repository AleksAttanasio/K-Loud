using System.Globalization;

namespace KLoud.Flasher.Core;

public enum SelfTestStatus
{
    Pass,
    Fail,
    Warning,
    Info,
}

/// <summary>
/// Esito di un controllo automatico. <see cref="Id"/>: FW, MUX, OLED (con <see cref="Channel"/> 1..4),
/// MCP, BLE, BT, PWR.
/// </summary>
public sealed record SelfTestCheck(string Id, SelfTestStatus Status)
{
    public int Channel { get; init; }
    public string? Expected { get; init; }
    public string? Actual { get; init; }
    public int? Millivolts { get; init; }
    public bool? Usb { get; init; }
    public bool? BtPowered { get; init; }
    public bool? BtConnected { get; init; }
}

public enum InputKind
{
    Clockwise,
    CounterClockwise,
    ShortPress,
    LongPress,
}

/// <summary>Evento di encoder o pulsante ricevuto durante il test (canale 1..4).</summary>
public readonly record struct InputEvent(int Channel, InputKind Kind);

/// <summary>Interpretazione delle righe dell'autotest inviate dal firmware sulla seriale USB.</summary>
public static class SelfTestParser
{
    /// <summary>Soglia del firmware (BAT_MISSING_MV): sotto, la batteria non c'è.</summary>
    public const int BatteryMissingMv = 2500;

    public static IReadOnlyList<SelfTestCheck> Parse(IEnumerable<string> lines, Board board, string expectedVersion, FirmwareLanguage language)
    {
        var fields = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            if (!line.StartsWith("T:", StringComparison.Ordinal)) continue;
            var parts = line[2..].Split(':');
            if (parts.Length > 0 && parts[0].Length > 0) fields[parts[0]] = parts[1..];
        }

        var checks = new List<SelfTestCheck>();

        var expected = $"{expectedVersion}:{board.Id()}:{language.Id()}";
        if (fields.TryGetValue("FW", out var fw) && fw.Length >= 3)
        {
            var actual = string.Join(':', fw.Take(3));
            checks.Add(new SelfTestCheck("FW", actual == expected ? SelfTestStatus.Pass : SelfTestStatus.Fail)
            { Expected = expected, Actual = actual });
        }
        else checks.Add(new SelfTestCheck("FW", SelfTestStatus.Fail) { Expected = expected });

        checks.Add(OkFail(fields, "MUX", "MUX"));
        for (var ch = 1; ch <= 4; ch++) checks.Add(OkFail(fields, "OLED" + ch, "OLED") with { Channel = ch });

        if (board == Board.Esp32C3)
        {
            checks.Add(OkFail(fields, "MCP", "MCP"));
            checks.Add(OkFail(fields, "BLE", "BLE"));
        }
        else if (fields.TryGetValue("BT", out var bt) && bt.Length >= 2)
        {
            // Solo indicativo: l'HC-05 in modalità dati non si può interrogare.
            var powered = bt[0] == "1";
            checks.Add(new SelfTestCheck("BT", powered ? SelfTestStatus.Info : SelfTestStatus.Warning)
            { BtPowered = powered, BtConnected = bt[1] == "1" });
        }
        else checks.Add(new SelfTestCheck("BT", SelfTestStatus.Warning));

        if (fields.TryGetValue("PWR", out var pwr) && pwr.Length >= 2
            && int.TryParse(pwr[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var mv))
        {
            // Informativo: con la sola USB della scheda la batteria può mancare e il TP4056 non vede l'USB.
            checks.Add(new SelfTestCheck("PWR", mv < BatteryMissingMv ? SelfTestStatus.Warning : SelfTestStatus.Info)
            { Millivolts = mv, Usb = pwr[1] == "1" });
        }
        else checks.Add(new SelfTestCheck("PWR", SelfTestStatus.Warning));

        return checks;
    }

    private static SelfTestCheck OkFail(Dictionary<string, string[]> fields, string key, string id) =>
        new(id, fields.TryGetValue(key, out var v) && v.Length > 0 && v[0] == "OK" ? SelfTestStatus.Pass : SelfTestStatus.Fail);

    /// <summary>Righe "E&lt;i&gt;:&lt;delta&gt;" e "B&lt;i&gt;:S|L" (stesso formato del protocollo Bluetooth).</summary>
    public static bool TryParseEvent(string line, out InputEvent ev)
    {
        ev = default;
        if (line.Length < 4 || line[2] != ':' || line[1] is < '1' or > '4') return false;
        var ch = line[1] - '0';
        var value = line[3..];
        switch (line[0])
        {
            case 'E' when int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var delta) && delta != 0:
                ev = new InputEvent(ch, delta > 0 ? InputKind.Clockwise : InputKind.CounterClockwise);
                return true;
            case 'B' when value is "S" or "L":
                ev = new InputEvent(ch, value == "S" ? InputKind.ShortPress : InputKind.LongPress);
                return true;
            default:
                return false;
        }
    }
}

/// <summary>
/// Sessione di autotest sulla seriale USB: invia TEST, raccoglie il resoconto, poi
/// inoltra gli eventi di encoder e pulsanti finché non viene chiusa (TEST:END).
/// </summary>
public sealed class SelfTestSession : IDisposable
{
    public const int UsbBaud = 115200;

    private readonly ISerialLink _link;
    private readonly CancellationTokenSource _cts = new();
    private Task? _reader;
    private bool _disposed;

    public SelfTestSession(ISerialLink link) => _link = link;

    /// <summary>
    /// Apre la porta. Sul Nano l'apertura (DTR) riavvia la scheda; sull'ESP32-C3 DTR/RTS
    /// restano rilasciati, perché con la USB nativa comandano reset e modalità di boot.
    /// </summary>
    public static SelfTestSession Open(string port, Board board) =>
        new(SerialLink.Open(port, UsbBaud, assertDtr: board == Board.Nano));

    public event Action<InputEvent>? InputReceived;

    public Task<IReadOnlyList<string>> RunReportAsync(TimeSpan bootDelay, TimeSpan timeout, CancellationToken ct) =>
        Task.Run(() => RunReport(bootDelay, timeout, ct), ct);

    /// <summary>Restituisce le righe "T:" del resoconto (fino a T:END). Eccezione se il firmware non risponde.</summary>
    public IReadOnlyList<string> RunReport(TimeSpan bootDelay, TimeSpan timeout, CancellationToken ct)
    {
        if (bootDelay > TimeSpan.Zero) ct.WaitHandle.WaitOne(bootDelay);
        ct.ThrowIfCancellationRequested();
        _link.DiscardInput();

        var lines = new List<string>();
        var deadline = Environment.TickCount64 + (long)timeout.TotalMilliseconds;
        long nextSend = 0;
        var started = false;
        while (Environment.TickCount64 < deadline)
        {
            ct.ThrowIfCancellationRequested();
            if (!started && Environment.TickCount64 >= nextSend)
            {
                _link.WriteLine("TEST");
                nextSend = Environment.TickCount64 + 1000;
            }
            var line = _link.ReadLine(200, ct);
            if (line == null) continue;
            if (line.StartsWith("T:FW:", StringComparison.Ordinal))
            {
                started = true;
                lines.Clear();
            }
            if (!started || !line.StartsWith("T:", StringComparison.Ordinal)) continue;
            if (line == "T:END") return lines;
            lines.Add(line);
        }
        throw new TimeoutException(started ? "Resoconto incompleto." : "Il firmware non risponde al comando TEST.");
    }

    /// <summary>Avvia la lettura degli eventi in background (dopo il resoconto).</summary>
    public void StartEvents()
    {
        if (_reader != null) return;
        var ct = _cts.Token;
        _reader = Task.Run(() =>
        {
            while (!ct.IsCancellationRequested)
            {
                string? line;
                try
                {
                    line = _link.ReadLine(200, ct);
                }
                catch (Exception ex) when (ex is OperationCanceledException or FlashException)
                {
                    return;
                }
                if (line != null && SelfTestParser.TryParseEvent(line, out var ev)) InputReceived?.Invoke(ev);
            }
        }, ct);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cts.Cancel();
        try
        {
            _reader?.Wait(TimeSpan.FromSeconds(1));
        }
        catch (AggregateException)
        {
        }
        try
        {
            _link.WriteLine("TEST:END");
        }
        catch (FlashException)
        {
        }
        _link.Dispose();
        _cts.Dispose();
    }
}
