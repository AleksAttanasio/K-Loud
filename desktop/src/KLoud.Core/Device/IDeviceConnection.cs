using KLoud.Core.Config;
using KLoud.Core.Protocol;

namespace KLoud.Core.Device;

/// <summary>
/// Connessione completa al device, indipendente dal trasporto (porta COM o BLE):
/// rilevamento con PING → PONG, heartbeat, riconnessione automatica.
/// Gli eventi arrivano da un thread di background.
/// </summary>
public interface IDeviceConnection : IDeviceLink, IDisposable
{
    event Action<DeviceMessage>? MessageReceived;

    /// <summary>Stato e descrizione del collegamento corrente (es. "COM7", "BLE"; null se non connesso).</summary>
    event Action<ConnectionState, string?>? StateChanged;

    /// <summary>Device trovato: porta COM o indirizzo BLE, da salvare in configurazione.</summary>
    event Action<DeviceTransport, string>? DeviceDiscovered;

    DeviceTransport Transport { get; }

    ConnectionState State { get; }

    /// <summary>Applica le impostazioni di connessione (porta, ultimo device trovato).</summary>
    void Configure(AppConfig config);

    void Start();

    /// <summary>Chiude il collegamento corrente e ricomincia la ricerca.</summary>
    void Reconnect();
}
