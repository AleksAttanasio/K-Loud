using System.Diagnostics;
using System.Threading.Channels;
using KLoud.Core.Config;
using KLoud.Core.Protocol;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;

namespace KLoud.Core.Device;

/// <summary>
/// Connessione alla variante ESP32-C3 tramite Bluetooth Low Energy (servizio Nordic UART).
/// Stesso comportamento di <see cref="DeviceConnection"/>: prova l'ultimo indirizzo noto,
/// altrimenti cerca l'advertising di K-Loud, rileva il device (PING → PONG / HELLO),
/// invia un heartbeat e si riconnette da solo con backoff esponenziale.
/// Non serve l'accoppiamento in Windows.
/// </summary>
public sealed class BleDeviceConnection : IDeviceConnection
{
    /// <summary>Descrizione del collegamento mostrata nella UI ("Connesso (BLE)").</summary>
    public const string Endpoint = "BLE";

    private static readonly TimeSpan ScanTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan OpenTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan SilenceTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan MinBackoff = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(30);

    private readonly object _stateLock = new();
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private CancellationTokenSource? _attemptCts;
    private volatile Channel<string>? _outgoing;
    private volatile bool _reconnectRequested;
    private ulong? _lastAddress;

    public event Action<DeviceMessage>? MessageReceived;

    public event Action<ConnectionState, string?>? StateChanged;

    /// <summary>Indirizzo del device trovato ("24:6F:28:AB:CD:EF"): da salvare in configurazione.</summary>
    public event Action<DeviceTransport, string>? DeviceDiscovered;

    public DeviceTransport Transport => DeviceTransport.Ble;

    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;

    public bool IsConnected => State == ConnectionState.Connected;

    public void Configure(AppConfig config)
    {
        lock (_stateLock)
        {
            _lastAddress = NordicUart.TryParseAddress(config.LastBleAddress, out var a) ? a : null;
        }
    }

    public void Start()
    {
        if (_loop != null) return;
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        _loop = Task.Run(() => RunAsync(ct));
    }

    public void Reconnect()
    {
        _reconnectRequested = true;
        lock (_stateLock)
        {
            _attemptCts?.Cancel();
        }
    }

    /// <summary>Accoda la riga: le scritture GATT avvengono in ordine su un task separato.</summary>
    public void Send(string line) => _outgoing?.Writer.TryWrite(line);

    public void Dispose()
    {
        _cts?.Cancel();
        try
        {
            _loop?.Wait(TimeSpan.FromSeconds(3));
        }
        catch (AggregateException)
        {
        }
        _cts?.Dispose();
    }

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
                    // Rete di sicurezza: un errore imprevisto (radio spenta, adattatore
                    // assente...) fa solo ripartire la ricerca.
                    Debug.WriteLine($"K-Loud: BLE loop error: {ex}");
                }
                finally
                {
                    lock (_stateLock) _attemptCts = null;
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

    /// <summary>Trova il device, apre la sessione e la porta avanti. false se non trovato.</summary>
    private async Task<bool> ConnectAndRunAsync(CancellationToken ct)
    {
        ulong? last;
        lock (_stateLock) last = _lastAddress;

        Session? session = null;
        if (last is { } known) session = await TryOpenAsync(known, ct);
        if (session == null)
        {
            var found = await ScanAsync(ct);
            if (found is { } address && address != last) session = await TryOpenAsync(address, ct);
        }
        if (session == null) return false;

        using (session)
        {
            await RunSessionAsync(session, ct);
        }
        return true;
    }

    /// <summary>Cerca l'advertising di un K-Loud (servizio NUS o nome) per al massimo <see cref="ScanTimeout"/>.</summary>
    private static async Task<ulong?> ScanAsync(CancellationToken ct)
    {
        var found = new TaskCompletionSource<ulong?>(TaskCreationOptions.RunContinuationsAsynchronously);
        // Scansione attiva: il nome può arrivare solo nella scan response.
        var watcher = new BluetoothLEAdvertisementWatcher { ScanningMode = BluetoothLEScanningMode.Active };
        watcher.Received += (_, args) =>
        {
            if (NordicUart.IsKLoud(args.Advertisement.ServiceUuids, args.Advertisement.LocalName))
            {
                found.TrySetResult(args.BluetoothAddress);
            }
        };
        // Fermato da Windows (es. Bluetooth spento): nessun device.
        watcher.Stopped += (_, args) =>
        {
            if (args.Error != BluetoothError.Success) Debug.WriteLine($"K-Loud: BLE scan stopped: {args.Error}");
            found.TrySetResult(null);
        };

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(ScanTimeout);
        using var registration = timeout.Token.Register(() => found.TrySetResult(null));

        watcher.Start();
        try
        {
            return await found.Task;
        }
        finally
        {
            if (watcher.Status == BluetoothLEAdvertisementWatcherStatus.Started) watcher.Stop();
        }
    }

    /// <summary>Si collega al servizio NUS, abilita le notifiche ed esegue l'handshake.</summary>
    private static async Task<Session?> TryOpenAsync(ulong address, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(OpenTimeout);
        var token = timeout.Token;

        BluetoothLEDevice? device = null;
        GattDeviceService? service = null;
        Session? session = null;
        try
        {
            device = await BluetoothLEDevice.FromBluetoothAddressAsync(address).AsTask(token);
            if (device == null) return null;

            var services = await device.GetGattServicesForUuidAsync(NordicUart.ServiceUuid, BluetoothCacheMode.Uncached)
                .AsTask(token);
            if (services.Status != GattCommunicationStatus.Success || services.Services.Count == 0)
            {
                Debug.WriteLine($"K-Loud: BLE {NordicUart.FormatAddress(address)} services: {services.Status}");
                return null;
            }
            service = services.Services[0];
            foreach (var extra in services.Services.Skip(1)) extra.Dispose();

            var rx = await FindCharacteristicAsync(service, NordicUart.RxUuid, token);
            var tx = await FindCharacteristicAsync(service, NordicUart.TxUuid, token);
            if (rx == null || tx == null) return null;

            session = new Session(address, device, service, rx, tx);
            device = null;
            service = null;

            if (!await session.EnableNotificationsAsync(token)) return null;

            await session.WriteLineAsync(ProtocolWriter.Ping(), token);
            var handshake = Stopwatch.StartNew();
            while (!session.Lost)
            {
                var left = HandshakeTimeout - handshake.Elapsed;
                if (left <= TimeSpan.Zero) break;
                var line = await session.ReadLineAsync(left, token);
                if (ProtocolParser.Parse(line) is PongMessage or HelloMessage)
                {
                    var opened = session;
                    session = null;
                    return opened;
                }
            }
            return null;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            Debug.WriteLine($"K-Loud: BLE {NordicUart.FormatAddress(address)} timeout");
            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Es. device spento o fuori portata: la connessione GATT fallisce.
            Debug.WriteLine($"K-Loud: BLE {NordicUart.FormatAddress(address)} not available: {ex.Message}");
            return null;
        }
        finally
        {
            session?.Dispose();
            service?.Dispose();
            device?.Dispose();
        }
    }

    private static async Task<GattCharacteristic?> FindCharacteristicAsync(GattDeviceService service, Guid uuid,
        CancellationToken ct)
    {
        var result = await service.GetCharacteristicsForUuidAsync(uuid, BluetoothCacheMode.Uncached).AsTask(ct);
        return result.Status == GattCommunicationStatus.Success && result.Characteristics.Count > 0
            ? result.Characteristics[0]
            : null;
    }

    private async Task RunSessionAsync(Session session, CancellationToken ct)
    {
        using var sessionCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var outgoing = Channel.CreateBounded<string>(new BoundedChannelOptions(256)
        {
            SingleReader = true,
            FullMode = BoundedChannelFullMode.DropOldest,
        });
        var writer = WriteLoopAsync(session, outgoing.Reader, sessionCts.Token);
        _outgoing = outgoing;

        lock (_stateLock) _lastAddress = session.Address;
        SetState(ConnectionState.Connected, Endpoint);
        DeviceDiscovered?.Invoke(DeviceTransport.Ble, NordicUart.FormatAddress(session.Address));

        var lastRx = Stopwatch.StartNew();
        var lastPing = Stopwatch.StartNew();
        try
        {
            while (!ct.IsCancellationRequested && !_reconnectRequested && !session.Lost && !writer.IsCompleted)
            {
                var line = await session.ReadLineAsync(PollInterval, ct);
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
        finally
        {
            _outgoing = null;
            outgoing.Writer.TryComplete();
            sessionCts.Cancel();
            try
            {
                await writer;
            }
            catch (Exception ex) when (ex is OperationCanceledException or IOException)
            {
            }
        }
    }

    private static async Task WriteLoopAsync(Session session, ChannelReader<string> lines, CancellationToken ct)
    {
        try
        {
            await foreach (var line in lines.ReadAllAsync(ct)) await session.WriteLineAsync(line, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Scrittura fallita: il loop della sessione se ne accorge e si riconnette.
            Debug.WriteLine($"K-Loud: BLE write failed: {ex.Message}");
            throw new IOException(ex.Message, ex);
        }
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

    /// <summary>
    /// Collegamento GATT aperto. Rilasciare device e servizio è ciò che fa chiudere
    /// la connessione a Windows.
    /// </summary>
    private sealed class Session : IDisposable
    {
        private readonly BluetoothLEDevice _device;
        private readonly GattDeviceService _service;
        private readonly GattCharacteristic _rx;
        private readonly GattCharacteristic _tx;
        private readonly GattWriteOption _writeOption;
        private readonly LineAssembler _assembler = new();
        private readonly Channel<string> _incoming = Channel.CreateUnbounded<string>(
            new UnboundedChannelOptions { SingleReader = true });
        private volatile bool _lost;

        public Session(ulong address, BluetoothLEDevice device, GattDeviceService service,
            GattCharacteristic rx, GattCharacteristic tx)
        {
            Address = address;
            _device = device;
            _service = service;
            _rx = rx;
            _tx = tx;
            _writeOption = rx.CharacteristicProperties.HasFlag(GattCharacteristicProperties.WriteWithoutResponse)
                ? GattWriteOption.WriteWithoutResponse
                : GattWriteOption.WriteWithResponse;
            _tx.ValueChanged += OnValueChanged;
            _device.ConnectionStatusChanged += OnConnectionStatusChanged;
        }

        public ulong Address { get; }

        /// <summary>Windows ha segnalato la disconnessione.</summary>
        public bool Lost => _lost;

        public async Task<bool> EnableNotificationsAsync(CancellationToken ct)
        {
            var status = await _tx.WriteClientCharacteristicConfigurationDescriptorAsync(
                GattClientCharacteristicConfigurationDescriptorValue.Notify).AsTask(ct);
            return status == GattCommunicationStatus.Success;
        }

        /// <summary>Scrive la riga in blocchi da 20 byte (MTU di default).</summary>
        public async Task WriteLineAsync(string line, CancellationToken ct)
        {
            foreach (var chunk in NordicUart.Split(line))
            {
                using var writer = new DataWriter();
                writer.WriteBytes(chunk);
                var status = await _rx.WriteValueAsync(writer.DetachBuffer(), _writeOption).AsTask(ct);
                if (status != GattCommunicationStatus.Success) throw new IOException($"GATT write: {status}");
            }
        }

        /// <summary>Prossima riga ricevuta, oppure null se non arriva nulla entro <paramref name="wait"/>.</summary>
        public async Task<string?> ReadLineAsync(TimeSpan wait, CancellationToken ct)
        {
            if (_incoming.Reader.TryRead(out var line)) return line;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(wait);
            try
            {
                if (await _incoming.Reader.WaitToReadAsync(timeout.Token) && _incoming.Reader.TryRead(out line)) return line;
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
            }
            return null;
        }

        public void Dispose()
        {
            _tx.ValueChanged -= OnValueChanged;
            _device.ConnectionStatusChanged -= OnConnectionStatusChanged;
            _incoming.Writer.TryComplete();
            _service.Dispose();
            _device.Dispose();
        }

        private void OnValueChanged(GattCharacteristic sender, GattValueChangedEventArgs args)
        {
            using var reader = DataReader.FromBuffer(args.CharacteristicValue);
            var bytes = new byte[reader.UnconsumedBufferLength];
            reader.ReadBytes(bytes);
            lock (_assembler)
            {
                foreach (var line in _assembler.Append(bytes)) _incoming.Writer.TryWrite(line);
            }
        }

        private void OnConnectionStatusChanged(BluetoothLEDevice sender, object args)
        {
            if (sender.ConnectionStatus == BluetoothConnectionStatus.Disconnected) _lost = true;
        }
    }
}
