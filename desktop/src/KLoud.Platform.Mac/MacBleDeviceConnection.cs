using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading.Channels;
using KLoud.Core.Config;
using KLoud.Core.Device;
using KLoud.Core.Protocol;

namespace KLoud.Platform.Mac;

/// <summary>
/// Connessione alla variante ESP32-C3 via Bluetooth LE (servizio Nordic UART) con
/// CoreBluetooth. Stesso comportamento della versione Windows: prova l'ultimo device
/// noto, altrimenti cerca l'advertising di K-Loud, rileva il device (PING → PONG / HELLO),
/// invia un heartbeat e si riconnette da solo con backoff esponenziale.
/// L'identificatore salvato in <see cref="AppConfig.LastBleAddress"/> è l'UUID che macOS
/// assegna al device (CoreBluetooth non espone l'indirizzo MAC).
/// </summary>
[SupportedOSPlatform("macos")]
public sealed class MacBleDeviceConnection : IDeviceConnection
{
    public const string Endpoint = "BLE";

    private const int PoweredOn = 5;

    private static readonly TimeSpan PowerTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ScanTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan OpenTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan SilenceTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan MinBackoff = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(30);

    private static readonly object StartLock = new();
    private static bool _nativeStarted;
    private static event Action<int, string, byte[]>? NativeEvent;

    private readonly object _stateLock = new();
    private readonly LineAssembler _assembler = new();
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private CancellationTokenSource? _attemptCts;
    private Channel<string> _incoming = Channel.CreateUnbounded<string>();
    private TaskCompletionSource<string?>? _discovered;
    private TaskCompletionSource<bool>? _opened;
    private string? _target;
    private volatile bool _lost;
    private volatile bool _reconnectRequested;
    private string? _lastId;

    public MacBleDeviceConnection() => NativeEvent += OnNativeEvent;

    public event Action<DeviceMessage>? MessageReceived;

    public event Action<ConnectionState, string?>? StateChanged;

    public event Action<DeviceTransport, string>? DeviceDiscovered;

    public DeviceTransport Transport => DeviceTransport.Ble;

    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

    public bool IsConnected => State == ConnectionState.Connected;

    public void Configure(AppConfig config)
    {
        lock (_stateLock)
        {
            _lastId = Guid.TryParse(config.LastBleAddress, out var id) ? id.ToString().ToUpperInvariant() : null;
        }
    }

    public void Start()
    {
        if (_loop != null) return;
        EnsureNativeStarted();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        _loop = Task.Run(() => RunAsync(ct));
    }

    public void Reconnect()
    {
        _reconnectRequested = true;
        lock (_stateLock) _attemptCts?.Cancel();
    }

    /// <summary>Scrive la riga in blocchi da 20 byte; CoreBluetooth le invia in ordine.</summary>
    public void Send(string line)
    {
        if (!IsConnected) return;
        Write(line);
    }

    public void Dispose()
    {
        NativeEvent -= OnNativeEvent;
        _cts?.Cancel();
        try
        {
            _loop?.Wait(TimeSpan.FromSeconds(3));
        }
        catch (AggregateException)
        {
        }
        if (_nativeStarted) Native.BleDisconnect();
        _cts?.Dispose();
    }

    private static unsafe void EnsureNativeStarted()
    {
        lock (StartLock)
        {
            if (_nativeStarted) return;
            Native.BleStart(&OnNativeCallback);
            _nativeStarted = true;
        }
    }

    [UnmanagedCallersOnly]
    private static unsafe void OnNativeCallback(int kind, byte* id, byte* data, int length)
    {
        try
        {
            var identifier = Marshal.PtrToStringUTF8((IntPtr)id) ?? string.Empty;
            var bytes = data == null || length <= 0 ? [] : new ReadOnlySpan<byte>(data, length).ToArray();
            NativeEvent?.Invoke(kind, identifier, bytes);
        }
        catch (Exception ex)
        {
            // Un'eccezione non può attraversare il confine nativo.
            Debug.WriteLine($"K-Loud: BLE callback error: {ex}");
        }
    }

    private void OnNativeEvent(int kind, string id, byte[] data)
    {
        switch (kind)
        {
            case 1: // trovato
                _discovered?.TrySetResult(id);
                break;
            case 2: // pronto
                if (IsTarget(id)) _opened?.TrySetResult(true);
                break;
            case 3: // disconnesso
                if (IsTarget(id) || id.Length == 0)
                {
                    _lost = true;
                    _opened?.TrySetResult(false);
                }
                break;
            case 4: // dati
                if (!IsTarget(id)) return;
                lock (_assembler)
                {
                    foreach (var line in _assembler.Append(data)) _incoming.Writer.TryWrite(line);
                }
                break;
        }
    }

    private bool IsTarget(string id) => string.Equals(id, Volatile.Read(ref _target), StringComparison.OrdinalIgnoreCase);

    private async Task RunAsync(CancellationToken ct)
    {
        var backoff = MinBackoff;
        while (!ct.IsCancellationRequested)
        {
            var connected = false;
            using (var attempt = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                lock (_stateLock) _attemptCts = attempt;
                _reconnectRequested = false;
                SetState(ConnectionState.Connecting, null);
                try
                {
                    connected = await ConnectAndRunAsync(attempt.Token);
                }
                catch (OperationCanceledException) when (attempt.IsCancellationRequested)
                {
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"K-Loud: BLE loop error: {ex}");
                }
                finally
                {
                    lock (_stateLock) _attemptCts = null;
                    Close();
                }
            }

            if (ct.IsCancellationRequested) break;
            SetState(ConnectionState.Disconnected, null);

            if (connected) backoff = MinBackoff;
            if (_reconnectRequested) continue;
            var wait = connected ? MinBackoff : backoff;
            if (!connected) backoff = TimeSpan.FromTicks(Math.Min(backoff.Ticks * 2, MaxBackoff.Ticks));
            await WaitOrReconnectAsync(wait, ct);
        }
        SetState(ConnectionState.Disconnected, null);
    }

    private async Task<bool> ConnectAndRunAsync(CancellationToken ct)
    {
        // Bluetooth spento o permesso negato: si riprova con il backoff.
        if (!await WaitPoweredOnAsync(ct)) return false;

        string? last;
        lock (_stateLock) last = _lastId;

        var opened = last != null && await TryOpenAsync(last, ct);
        if (!opened)
        {
            var found = await ScanAsync(ct);
            if (found != null && !string.Equals(found, last, StringComparison.OrdinalIgnoreCase))
            {
                opened = await TryOpenAsync(found, ct);
            }
        }
        if (!opened) return false;

        await RunSessionAsync(_target!, ct);
        return true;
    }

    private static async Task<bool> WaitPoweredOnAsync(CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        while (Native.BleState() != PoweredOn)
        {
            if (sw.Elapsed >= PowerTimeout) return false;
            await Task.Delay(100, ct);
        }
        return true;
    }

    private async Task<string?> ScanAsync(CancellationToken ct)
    {
        var found = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _discovered = found;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(ScanTimeout);
        using var registration = timeout.Token.Register(() => found.TrySetResult(null));
        Native.BleScan(1);
        try
        {
            return await found.Task;
        }
        finally
        {
            Native.BleScan(0);
            _discovered = null;
        }
    }

    /// <summary>Si collega, abilita le notifiche ed esegue l'handshake.</summary>
    private async Task<bool> TryOpenAsync(string id, CancellationToken ct)
    {
        Close();
        _incoming = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true });
        lock (_assembler) _assembler.Reset();
        _lost = false;
        var opened = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _opened = opened;
        Volatile.Write(ref _target, id);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(OpenTimeout);
        using var registration = timeout.Token.Register(() => opened.TrySetResult(false));

        Native.BleConnect(id);
        var ok = await opened.Task;
        _opened = null;
        ct.ThrowIfCancellationRequested();
        if (!ok)
        {
            Debug.WriteLine($"K-Loud: BLE {id} not available");
            Close();
            return false;
        }

        Write(ProtocolWriter.Ping());
        var handshake = Stopwatch.StartNew();
        while (!_lost)
        {
            var left = HandshakeTimeout - handshake.Elapsed;
            if (left <= TimeSpan.Zero) break;
            var line = await ReadLineAsync(left, ct);
            if (ProtocolParser.Parse(line) is PongMessage or HelloMessage) return true;
        }
        Close();
        return false;
    }

    private async Task RunSessionAsync(string id, CancellationToken ct)
    {
        lock (_stateLock) _lastId = id;
        SetState(ConnectionState.Connected, Endpoint);
        DeviceDiscovered?.Invoke(DeviceTransport.Ble, id);

        var lastRx = Stopwatch.StartNew();
        var lastPing = Stopwatch.StartNew();
        while (!ct.IsCancellationRequested && !_reconnectRequested && !_lost)
        {
            var line = await ReadLineAsync(PollInterval, ct);
            if (line != null)
            {
                lastRx.Restart();
                var msg = ProtocolParser.Parse(line);
                if (msg != null) MessageReceived?.Invoke(msg);
            }

            if (lastPing.Elapsed >= PingInterval)
            {
                lastPing.Restart();
                Send(ProtocolWriter.Ping());
            }
            if (lastRx.Elapsed >= SilenceTimeout) break; // il device non risponde più
        }
    }

    private async Task<string?> ReadLineAsync(TimeSpan wait, CancellationToken ct)
    {
        var reader = _incoming.Reader;
        if (reader.TryRead(out var line)) return line;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(wait);
        try
        {
            if (await reader.WaitToReadAsync(timeout.Token) && reader.TryRead(out line)) return line;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
        }
        return null;
    }

    private static unsafe void Write(string line)
    {
        foreach (var chunk in NordicUart.Split(line))
        {
            fixed (byte* p = chunk) Native.BleWrite(p, chunk.Length);
        }
    }

    private void Close()
    {
        if (Volatile.Read(ref _target) == null) return;
        Volatile.Write(ref _target, null);
        Native.BleDisconnect();
        _incoming.Writer.TryComplete();
    }

    private async Task WaitOrReconnectAsync(TimeSpan wait, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        while (sw.Elapsed < wait && !ct.IsCancellationRequested && !_reconnectRequested)
        {
            try
            {
                await Task.Delay(100, ct);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }

    private void SetState(ConnectionState state, string? endpoint)
    {
        if (State == state) return;
        State = state;
        StateChanged?.Invoke(state, endpoint);
    }
}
