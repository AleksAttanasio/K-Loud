using System.Diagnostics;
using System.IO.Ports;
using KLoud.Core.Config;
using KLoud.Core.Protocol;

namespace KLoud.Core.Device;

/// <summary>
/// Connessione al device tramite la porta COM virtuale creata da Windows per l'HC-05.
/// Gira su un thread dedicato: rileva il device (PING → PONG), legge i messaggi,
/// invia un heartbeat e si riconnette da solo con backoff esponenziale.
/// </summary>
public sealed class DeviceConnection : IDeviceConnection
{
    public const int BaudRate = 38400;

    private static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan SilenceTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan MinBackoff = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(30);

    private readonly object _writeLock = new();
    private readonly object _stateLock = new();
    private CancellationTokenSource? _cts;
    private Thread? _thread;
    private SerialPort? _port;
    private volatile bool _reconnectRequested;
    private string _portSetting = AppConfig.AutoPort;
    private string? _lastWorkingPort;

    public event Action<DeviceMessage>? MessageReceived;

    /// <summary>Stato e porta corrente (null se non connesso).</summary>
    public event Action<ConnectionState, string?>? StateChanged;

    /// <summary>Porta su cui il device ha risposto: da salvare in configurazione.</summary>
    public event Action<DeviceTransport, string>? DeviceDiscovered;

    public DeviceTransport Transport => DeviceTransport.Serial;

    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

    public string? CurrentPort { get; private set; }

    public bool IsConnected => State == ConnectionState.Connected;

    public void Configure(AppConfig config) => Configure(config.PortName, config.LastWorkingPort);

    public void Configure(string portSetting, string? lastWorkingPort)
    {
        lock (_stateLock)
        {
            var changed = !string.Equals(_portSetting, portSetting, StringComparison.OrdinalIgnoreCase);
            _portSetting = string.IsNullOrWhiteSpace(portSetting) ? AppConfig.AutoPort : portSetting;
            _lastWorkingPort = lastWorkingPort;
            if (changed) Reconnect();
        }
    }

    public void Start()
    {
        if (_thread != null) return;
        _cts = new CancellationTokenSource();
        _thread = new Thread(() => Run(_cts.Token)) { IsBackground = true, Name = "K-Loud serial" };
        _thread.Start();
    }

    /// <summary>Chiude la porta corrente e ricomincia la ricerca.</summary>
    public void Reconnect()
    {
        _reconnectRequested = true;
        ClosePort();
    }

    public void Send(string line)
    {
        lock (_writeLock)
        {
            var port = _port;
            if (port is not { IsOpen: true }) return;
            try
            {
                port.Write(line + "\n");
            }
            catch (Exception ex) when (IsPortError(ex))
            {
                Debug.WriteLine($"K-Loud: write failed: {ex.Message}");
                ClosePort();
            }
        }
    }

    public static string[] GetPortNames() => FilterPortNames(SerialPort.GetPortNames(), OperatingSystem.IsMacOS());

    /// <summary>
    /// Su macOS ogni porta compare due volte (/dev/tty.* e /dev/cu.*): si usano solo le
    /// /dev/cu.*, che non attendono il carrier detect, escludendo le porte di sistema;
    /// prima quelle che sembrano l'HC-05 del K-Loud.
    /// </summary>
    public static string[] FilterPortNames(IEnumerable<string> names, bool macOS)
    {
        var ports = names.Distinct();
        if (!macOS) return ports.OrderBy(PortSortKey).ThenBy(n => n).ToArray();

        return ports
            .Where(n => n.StartsWith("/dev/cu.", StringComparison.Ordinal))
            .Where(n => !n.Contains("Bluetooth-Incoming-Port", StringComparison.OrdinalIgnoreCase)
                        && !n.Contains("debug-console", StringComparison.OrdinalIgnoreCase))
            .OrderBy(n => LooksLikeKLoud(n) ? 0 : 1)
            .ThenBy(n => n, StringComparer.Ordinal)
            .ToArray();
    }

    private static bool LooksLikeKLoud(string name) =>
        name.Contains("K-Loud", StringComparison.OrdinalIgnoreCase)
        || name.Contains("KLoud", StringComparison.OrdinalIgnoreCase)
        || name.Contains("HC-05", StringComparison.OrdinalIgnoreCase);

    public void Dispose()
    {
        _cts?.Cancel();
        ClosePort();
        _thread?.Join(TimeSpan.FromSeconds(3));
        _cts?.Dispose();
    }

    private void Run(CancellationToken ct)
    {
        // Rete di sicurezza: un errore imprevisto non deve terminare il thread
        // (né l'applicazione), ma solo far ripartire la ricerca.
        while (!ct.IsCancellationRequested)
        {
            try
            {
                RunLoop(ct);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"K-Loud: serial loop error: {ex}");
                ClosePort();
                CurrentPort = null;
                SetState(ConnectionState.Disconnected, null);
                WaitOrReconnect(MinBackoff, ct);
            }
        }
    }

    private void RunLoop(CancellationToken ct)
    {
        var backoff = MinBackoff;
        while (!ct.IsCancellationRequested)
        {
            _reconnectRequested = false;
            SetState(ConnectionState.Connecting, null);

            var connected = false;
            foreach (var name in CandidatePorts())
            {
                if (ct.IsCancellationRequested || _reconnectRequested) break;
                var port = TryOpen(name, ct);
                if (port == null) continue;

                connected = true;
                backoff = MinBackoff;
                RunSession(port, name, ct);
                break;
            }

            if (ct.IsCancellationRequested) break;
            SetState(ConnectionState.Disconnected, null);

            if (_reconnectRequested) continue;
            var wait = connected ? MinBackoff : backoff;
            if (!connected) backoff = TimeSpan.FromTicks(Math.Min(backoff.Ticks * 2, MaxBackoff.Ticks));
            WaitOrReconnect(wait, ct);
        }
        SetState(ConnectionState.Disconnected, null);
    }

    private IEnumerable<string> CandidatePorts()
    {
        // Installer del firmware al lavoro: nessuna porta va aperta (vedi SerialScan).
        if (SerialScan.IsPaused) yield break;

        string setting;
        string? last;
        lock (_stateLock)
        {
            setting = _portSetting;
            last = _lastWorkingPort;
        }

        if (!string.Equals(setting, AppConfig.AutoPort, StringComparison.OrdinalIgnoreCase))
        {
            yield return setting;
            yield break;
        }

        var ports = GetPortNames();
        if (last != null && ports.Contains(last, StringComparer.OrdinalIgnoreCase)) yield return last;
        foreach (var p in ports)
        {
            if (!string.Equals(p, last, StringComparison.OrdinalIgnoreCase)) yield return p;
        }
    }

    private SerialPort? TryOpen(string name, CancellationToken ct)
    {
        var port = new SerialPort(name, BaudRate)
        {
            NewLine = "\n",
            ReadTimeout = 500,
            WriteTimeout = 2000,
            // DTR spento: non resetta eventuali Arduino collegati via USB durante la scansione.
            DtrEnable = false,
            RtsEnable = false,
        };

        try
        {
            port.Open(); // su una porta BT può richiedere qualche secondo
            port.DiscardInBuffer();
            port.Write(ProtocolWriter.Ping() + "\n");

            var sw = Stopwatch.StartNew();
            while (sw.Elapsed < HandshakeTimeout && !ct.IsCancellationRequested)
            {
                try
                {
                    var msg = ProtocolParser.Parse(port.ReadLine());
                    if (msg is PongMessage or HelloMessage)
                    {
                        lock (_writeLock) _port = port;
                        return port;
                    }
                }
                catch (TimeoutException)
                {
                }
            }
        }
        catch (Exception ex) when (IsPortError(ex) || ex is ArgumentException)
        {
            // Es. porta BT di un altro dispositivo associato ma spento: la
            // scrittura va in timeout.
            Debug.WriteLine($"K-Loud: {name} not available: {ex.Message}");
        }

        SafeDispose(port);
        return null;
    }

    private void RunSession(SerialPort port, string name, CancellationToken ct)
    {
        CurrentPort = name;
        SetState(ConnectionState.Connected, name);
        DeviceDiscovered?.Invoke(DeviceTransport.Serial, name);

        var lastRx = Stopwatch.StartNew();
        var lastPing = Stopwatch.StartNew();

        while (!ct.IsCancellationRequested && !_reconnectRequested && port.IsOpen)
        {
            try
            {
                var msg = ProtocolParser.Parse(port.ReadLine());
                lastRx.Restart();
                if (msg != null) MessageReceived?.Invoke(msg);
            }
            catch (TimeoutException)
            {
            }
            catch (Exception ex) when (IsPortError(ex))
            {
                break;
            }

            if (lastPing.Elapsed >= PingInterval)
            {
                lastPing.Restart();
                Send(ProtocolWriter.Ping());
            }
            if (lastRx.Elapsed >= SilenceTimeout) break; // il device non risponde più
        }

        ClosePort();
        CurrentPort = null;
    }

    private void WaitOrReconnect(TimeSpan wait, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < wait && !ct.IsCancellationRequested && !_reconnectRequested)
        {
            Thread.Sleep(100);
        }
    }

    private void ClosePort()
    {
        SerialPort? port;
        lock (_writeLock)
        {
            port = _port;
            _port = null;
        }
        if (port != null) SafeDispose(port);
    }

    private static void SafeDispose(SerialPort port)
    {
        try
        {
            if (port.IsOpen) port.Close();
        }
        catch (Exception ex) when (IsPortError(ex))
        {
        }
        port.Dispose();
    }

    private static bool IsPortError(Exception ex) =>
        ex is IOException or InvalidOperationException or UnauthorizedAccessException or TimeoutException;

    private void SetState(ConnectionState state, string? port)
    {
        if (State == state && CurrentPort == port) return;
        State = state;
        StateChanged?.Invoke(state, port);
    }

    private static int PortSortKey(string name) =>
        name.StartsWith("COM", StringComparison.OrdinalIgnoreCase) && int.TryParse(name.AsSpan(3), out var n) ? n : int.MaxValue;
}
