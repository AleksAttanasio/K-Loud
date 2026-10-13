namespace KLoud.Core.Protocol;

/// <summary>Messaggio ricevuto dal device. I canali sono 0-based.</summary>
public abstract record DeviceMessage;

public sealed record HelloMessage(string Version) : DeviceMessage;

public sealed record PongMessage : DeviceMessage;

public sealed record EncoderMessage(int Channel, int Delta) : DeviceMessage;

public sealed record ButtonMessage(int Channel, bool LongPress) : DeviceMessage;

public sealed record PowerMessage(int MilliVolts, bool Usb, int Percent) : DeviceMessage;
