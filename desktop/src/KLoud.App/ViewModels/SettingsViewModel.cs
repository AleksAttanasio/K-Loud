using KLoud.Core.Config;
using KLoud.Core.Localization;

namespace KLoud.App.ViewModels;

/// <summary>Pannello Impostazioni: connessione, avvio e risparmio energetico del device.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    private DeviceTransport _transport = DeviceTransport.Serial;
    private string _portName = AppConfig.AutoPort;
    private bool _startWithWindows;
    private bool _startMinimized;
    private int _dimSeconds;
    private int _offSeconds;
    private int _sleepMinutes;
    private int _contrast;
    private bool _energySaverOnUsb;
    private AppLanguage _language = Loc.Instance.Language;

    public event Action? Changed;

    public DeviceTransport Transport
    {
        get => _transport;
        set
        {
            if (!Set(ref _transport, value)) return;
            OnPropertyChanged(nameof(IsSerial));
        }
    }

    /// <summary>La scelta della porta COM serve solo al trasporto seriale.</summary>
    public bool IsSerial => Transport == DeviceTransport.Serial;

    public string PortName
    {
        get => _portName;
        set => Set(ref _portName, value);
    }

    public bool StartWithWindows
    {
        get => _startWithWindows;
        set => Set(ref _startWithWindows, value);
    }

    public bool StartMinimized
    {
        get => _startMinimized;
        set => Set(ref _startMinimized, value);
    }

    public int DimSeconds
    {
        get => _dimSeconds;
        set => Set(ref _dimSeconds, Math.Clamp(value, 0, 3600));
    }

    public int OffSeconds
    {
        get => _offSeconds;
        set => Set(ref _offSeconds, Math.Clamp(value, 0, 3600));
    }

    public int SleepMinutes
    {
        get => _sleepMinutes;
        set => Set(ref _sleepMinutes, Math.Clamp(value, 0, 1440));
    }

    public int Contrast
    {
        get => _contrast;
        set => Set(ref _contrast, Math.Clamp(value, 1, 255));
    }

    public bool EnergySaverOnUsb
    {
        get => _energySaverOnUsb;
        set => Set(ref _energySaverOnUsb, value);
    }

    /// <summary>Lingua dell'app: applicata subito come anteprima, salvata con il resto.</summary>
    public AppLanguage Language
    {
        get => _language;
        set
        {
            if (Set(ref _language, value)) Loc.Instance.Language = value;
        }
    }

    public void Load(AppConfig c)
    {
        Language = c.Language;
        Loc.Instance.Language = c.Language;
        Transport = c.Transport;
        PortName = c.PortName;
        StartWithWindows = c.StartWithWindows;
        StartMinimized = c.StartMinimized;
        DimSeconds = c.Device.DimSeconds;
        OffSeconds = c.Device.OffSeconds;
        SleepMinutes = c.Device.SleepMinutes;
        Contrast = c.Device.Contrast;
        EnergySaverOnUsb = c.Device.EnergySaverOnUsb;
    }

    public void ApplyTo(AppConfig c)
    {
        c.Transport = Transport;
        c.PortName = string.IsNullOrWhiteSpace(PortName) ? AppConfig.AutoPort : PortName.Trim();
        c.StartWithWindows = StartWithWindows;
        c.StartMinimized = StartMinimized;
        c.Language = Language;
        c.Device = new DeviceSettings
        {
            DimSeconds = DimSeconds,
            OffSeconds = OffSeconds,
            SleepMinutes = SleepMinutes,
            Contrast = Contrast,
            EnergySaverOnUsb = EnergySaverOnUsb,
        };
    }

    private bool Set<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (!SetProperty(ref field, value, name)) return false;
        Changed?.Invoke();
        return true;
    }
}
