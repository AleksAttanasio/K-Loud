using System.Text.Json;
using KLoud.Core.Localization;

namespace KLoud.Core.Config;

/// <summary>Cosa controlla un encoder.</summary>
public enum TargetKind
{
    /// <summary>Volume generale del dispositivo di uscita predefinito.</summary>
    Master,
    /// <summary>Applicazione in primo piano (l'ultima con una sessione audio).</summary>
    ActiveApplication,
    /// <summary>Una o più applicazioni scelte, per nome processo.</summary>
    Applications,
    /// <summary>Dispositivo di input predefinito.</summary>
    Microphone,
    /// <summary>Suoni di sistema di Windows.</summary>
    SystemSounds,
}

/// <summary>Azione eseguita con la pressione lunga del pulsante dell'encoder.</summary>
public enum LongPressAction
{
    None,
    MediaPlayPause,
    MediaNextTrack,
    MediaPreviousTrack,
}

/// <summary>Come l'app raggiunge il device.</summary>
public enum DeviceTransport
{
    /// <summary>Porta COM (variante Nano + HC-05, Bluetooth classico SPP).</summary>
    Serial,
    /// <summary>Bluetooth Low Energy, servizio Nordic UART (variante ESP32-C3).</summary>
    Ble,
}

public sealed class ChannelConfig
{
    public TargetKind Target { get; set; } = TargetKind.Master;

    /// <summary>Nomi processo (senza ".exe") usati con <see cref="TargetKind.Applications"/>.</summary>
    public List<string> Applications { get; set; } = [];

    /// <summary>Nome mostrato sul display; se vuoto viene ricavato dal target.</summary>
    public string? Label { get; set; }

    /// <summary>Variazione di volume per scatto, in punti percentuali (0.5 .. 10).</summary>
    public double StepPercent { get; set; } = 2;

    /// <summary>Rotazione veloce = passi più grandi.</summary>
    public bool Acceleration { get; set; } = true;

    public bool Invert { get; set; }

    public LongPressAction LongPress { get; set; } = LongPressAction.MediaPlayPause;
}

/// <summary>Impostazioni energy saver inviate al device (comando C).</summary>
public sealed class DeviceSettings
{
    public int DimSeconds { get; set; } = 15;
    public int OffSeconds { get; set; } = 60;
    public int SleepMinutes { get; set; } = 10;
    public int Contrast { get; set; } = 200;
    public bool EnergySaverOnUsb { get; set; }
}

public sealed class AppConfig
{
    public const int ChannelCount = 4;
    public const string AutoPort = "auto";

    /// <summary>Trasporto usato per il device; il default resta la porta COM.</summary>
    public DeviceTransport Transport { get; set; } = DeviceTransport.Serial;

    /// <summary>"auto" oppure il nome della porta COM (es. "COM7").</summary>
    public string PortName { get; set; } = AutoPort;

    /// <summary>Ultima porta su cui è stato trovato il device (provata per prima in modalità auto).</summary>
    public string? LastWorkingPort { get; set; }

    /// <summary>Indirizzo BLE dell'ultimo device trovato (es. "24:6F:28:AB:CD:EF"), provato prima della scansione.</summary>
    public string? LastBleAddress { get; set; }

    public bool StartWithWindows { get; set; }

    public bool StartMinimized { get; set; } = true;

    /// <summary>Lingua dell'interfaccia; il default è l'inglese.</summary>
    public AppLanguage Language { get; set; } = AppLanguage.English;

    public DeviceSettings Device { get; set; } = new();

    public List<ChannelConfig> Channels { get; set; } = CreateDefaultChannels();

    public static List<ChannelConfig> CreateDefaultChannels() =>
    [
        new() { Target = TargetKind.Master },
        new() { Target = TargetKind.ActiveApplication },
        new() { Target = TargetKind.Applications, Applications = ["spotify"] },
        new() { Target = TargetKind.Applications, Applications = ["discord"] },
    ];

    /// <summary>Garantisce esattamente 4 canali e valori nei limiti.</summary>
    public void Normalize()
    {
        Channels ??= [];
        var defaults = CreateDefaultChannels();
        while (Channels.Count < ChannelCount) Channels.Add(defaults[Channels.Count]);
        if (Channels.Count > ChannelCount) Channels.RemoveRange(ChannelCount, Channels.Count - ChannelCount);

        foreach (var c in Channels)
        {
            c.Applications = (c.Applications ?? [])
                .Select(NormalizeProcessName)
                .Where(n => n.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            c.StepPercent = Math.Clamp(c.StepPercent, 0.5, 10);
        }

        Device ??= new DeviceSettings();
        Device.DimSeconds = Math.Clamp(Device.DimSeconds, 0, 3600);
        Device.OffSeconds = Math.Clamp(Device.OffSeconds, 0, 3600);
        Device.SleepMinutes = Math.Clamp(Device.SleepMinutes, 0, 1440);
        Device.Contrast = Math.Clamp(Device.Contrast, 1, 255);
        if (string.IsNullOrWhiteSpace(PortName)) PortName = AutoPort;
        if (!Enum.IsDefined(Transport)) Transport = DeviceTransport.Serial;
        if (!Enum.IsDefined(Language)) Language = AppLanguage.English;
    }

    public AppConfig Clone() =>
        JsonSerializer.Deserialize<AppConfig>(JsonSerializer.Serialize(this, ConfigStore.JsonOptions), ConfigStore.JsonOptions)!;

    /// <summary>"Spotify.exe " → "spotify".</summary>
    public static string NormalizeProcessName(string? name)
    {
        var n = (name ?? string.Empty).Trim();
        if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n[..^4];
        return n.ToLowerInvariant();
    }
}
