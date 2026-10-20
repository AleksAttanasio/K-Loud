using KLoud.Core.Config;
using KLoud.Core.Device;
using KLoud.Core.Protocol;

namespace KLoud.Core.Tests;

public class SwitchableDeviceConnectionTests
{
    private readonly List<FakeConnection> _created = [];

    private SwitchableDeviceConnection Create(AppConfig config) =>
        new(config, t =>
        {
            var c = new FakeConnection(t);
            _created.Add(c);
            return c;
        });

    [Fact]
    public void Default_configuration_uses_serial()
    {
        using var connection = Create(new AppConfig());
        Assert.Equal(DeviceTransport.Serial, connection.Transport);
        Assert.Single(_created);
    }

    [Fact]
    public void Same_transport_is_reconfigured_in_place()
    {
        using var connection = Create(new AppConfig());
        connection.Start();
        connection.Configure(new AppConfig { PortName = "COM7" });

        Assert.Single(_created);
        Assert.Equal("COM7", _created[0].LastConfig?.PortName);
    }

    [Fact]
    public void Changing_transport_replaces_and_starts_the_connection()
    {
        using var connection = Create(new AppConfig());
        connection.Start();
        connection.Configure(new AppConfig { Transport = DeviceTransport.Ble, LastBleAddress = "24:6F:28:AB:CD:EF" });

        Assert.Equal(2, _created.Count);
        Assert.Equal(DeviceTransport.Ble, connection.Transport);
        Assert.True(_created[1].Started);
        Assert.Equal("24:6F:28:AB:CD:EF", _created[1].LastConfig?.LastBleAddress);
        Assert.True(_created[0].Disposed.Wait(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void Not_started_connection_is_not_started_on_switch()
    {
        using var connection = Create(new AppConfig());
        connection.Configure(new AppConfig { Transport = DeviceTransport.Ble });
        Assert.False(_created[1].Started);
    }

    [Fact]
    public void Only_current_transport_events_are_forwarded()
    {
        using var connection = Create(new AppConfig());
        var messages = new List<DeviceMessage>();
        var states = new List<ConnectionState>();
        var discovered = new List<(DeviceTransport, string)>();
        connection.MessageReceived += messages.Add;
        connection.StateChanged += (s, _) => states.Add(s);
        connection.DeviceDiscovered += (t, id) => discovered.Add((t, id));

        var serial = _created[0];
        serial.RaiseConnected("COM7");
        serial.RaiseMessage(new PongMessage());

        connection.Configure(new AppConfig { Transport = DeviceTransport.Ble });
        var ble = _created[1];
        serial.RaiseMessage(new EncoderMessage(0, 1)); // vecchio trasporto: ignorato
        ble.RaiseConnected("AA:BB:CC:DD:EE:FF");

        Assert.IsType<PongMessage>(Assert.Single(messages));
        Assert.Equal(new[] { ConnectionState.Connected, ConnectionState.Disconnected, ConnectionState.Connected }, states);
        Assert.Equal(new[] { (DeviceTransport.Serial, "COM7"), (DeviceTransport.Ble, "AA:BB:CC:DD:EE:FF") }, discovered);
    }

    [Fact]
    public void Send_goes_to_current_transport()
    {
        using var connection = Create(new AppConfig());
        connection.Configure(new AppConfig { Transport = DeviceTransport.Ble });
        connection.Send("V1:40:0");

        Assert.Empty(_created[0].Sent);
        Assert.Equal(new[] { "V1:40:0" }, _created[1].Sent);
    }

    private sealed class FakeConnection(DeviceTransport transport) : IDeviceConnection
    {
        public event Action<DeviceMessage>? MessageReceived;

        public event Action<ConnectionState, string?>? StateChanged;

        public event Action<DeviceTransport, string>? DeviceDiscovered;

        public DeviceTransport Transport { get; } = transport;

        public ConnectionState State { get; private set; }

        public bool IsConnected => State == ConnectionState.Connected;

        public AppConfig? LastConfig { get; private set; }

        public bool Started { get; private set; }

        public ManualResetEventSlim Disposed { get; } = new();

        public List<string> Sent { get; } = [];

        public void Configure(AppConfig config) => LastConfig = config;

        public void Start() => Started = true;

        public void Reconnect()
        {
        }

        public void Send(string line) => Sent.Add(line);

        public void Dispose() => Disposed.Set();

        public void RaiseConnected(string id)
        {
            State = ConnectionState.Connected;
            StateChanged?.Invoke(State, id);
            DeviceDiscovered?.Invoke(Transport, id);
        }

        public void RaiseMessage(DeviceMessage msg) => MessageReceived?.Invoke(msg);
    }
}
