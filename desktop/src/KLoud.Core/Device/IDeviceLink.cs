namespace KLoud.Core.Device;

/// <summary>Canale di invio verso il device.</summary>
public interface IDeviceLink
{
    bool IsConnected { get; }

    /// <summary>Invia una riga (senza terminatore). Ignorata se non connesso.</summary>
    void Send(string line);
}

public enum ConnectionState
{
    Disconnected,
    Connecting,
    Connected,
}
