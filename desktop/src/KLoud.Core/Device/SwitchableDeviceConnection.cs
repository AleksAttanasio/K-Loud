using KLoud.Core.Config;
using KLoud.Core.Protocol;

namespace KLoud.Core.Device;

/// <summary>
/// Connessione usata dall'app: delega al trasporto scelto in configurazione
/// (seriale o BLE) e lo sostituisce quando l'utente lo cambia. Il mixer e la UI
/// tengono sempre questo oggetto, quindi non serve ricrearli.
/// </summary>
public sealed class SwitchableDeviceConnection : IDeviceConnection
{
    private readonly Func<DeviceTransport, IDeviceConnection> _factory;
    private readonly object _lock = new();
    private IDeviceConnection _current;
    private bool _started;
    private bool _disposed;

    public SwitchableDeviceConnection(AppConfig config, Func<DeviceTransport, IDeviceConnection>? factory = null)
    {
#if WINDOWS
        _factory = factory ?? Create;
#else
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
#endif
        _current = Attach(config);
    }

    public event Action<DeviceMessage>? MessageReceived;

    public event Action<ConnectionState, string?>? StateChanged;

    public event Action<DeviceTransport, string>? DeviceDiscovered;

    public DeviceTransport Transport => _current.Transport;

    public ConnectionState State => _current.State;

    public bool IsConnected => _current.IsConnected;

#if WINDOWS
    public static IDeviceConnection Create(DeviceTransport transport) => transport switch
    {
        DeviceTransport.Ble => new BleDeviceConnection(),
        _ => new DeviceConnection(),
    };
#endif

    public void Send(string line) => _current.Send(line);

    public void Configure(AppConfig config)
    {
        IDeviceConnection? old = null;
        lock (_lock)
        {
            if (_disposed) return;
            if (config.Transport == _current.Transport)
            {
                _current.Configure(config);
                return;
            }

            old = _current;
            _current = Attach(config);
            if (_started) _current.Start();
        }

        // Gli eventi del vecchio trasporto non vengono più inoltrati: la UI riparte
        // dallo stato del nuovo. La chiusura può richiedere qualche secondo.
        StateChanged?.Invoke(_current.State, null);
        Task.Run(old.Dispose);
    }

    public void Start()
    {
        lock (_lock)
        {
            if (_disposed || _started) return;
            _started = true;
            _current.Start();
        }
    }

    public void Reconnect() => _current.Reconnect();

    public void Dispose()
    {
        IDeviceConnection current;
        lock (_lock)
        {
            if (_disposed) return;
            _disposed = true;
            current = _current;
        }
        current.Dispose();
    }

    private IDeviceConnection Attach(AppConfig config)
    {
        var connection = _factory(config.Transport);
        connection.Configure(config);
        connection.MessageReceived += msg =>
        {
            if (IsCurrent(connection)) MessageReceived?.Invoke(msg);
        };
        connection.StateChanged += (state, endpoint) =>
        {
            if (IsCurrent(connection)) StateChanged?.Invoke(state, endpoint);
        };
        connection.DeviceDiscovered += (transport, id) =>
        {
            if (IsCurrent(connection)) DeviceDiscovered?.Invoke(transport, id);
        };
        return connection;
    }

    private bool IsCurrent(IDeviceConnection connection) => ReferenceEquals(Volatile.Read(ref _current), connection);
}
