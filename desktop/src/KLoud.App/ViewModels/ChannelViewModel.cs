using System.Collections.ObjectModel;
using System.Globalization;
using KLoud.Core.Config;
using KLoud.Core.Mixing;

namespace KLoud.App.ViewModels;

/// <summary>Configurazione modificabile di un encoder + anteprima del suo display.</summary>
public sealed class ChannelViewModel : ObservableObject
{
    private TargetKind _target;
    private string? _label;
    private double _stepPercent;
    private bool _acceleration;
    private bool _invert;
    private LongPressAction _longPress;
    private string? _newApplication;

    private string _liveName = "---";
    private int _liveVolume;
    private bool _liveAvailable;
    private bool _liveMuted;

    public ChannelViewModel(int index)
    {
        Index = index;
        Applications.CollectionChanged += (_, _) => Changed?.Invoke();
        AddApplicationCommand = new RelayCommand(AddApplication, () => !string.IsNullOrWhiteSpace(NewApplication));
        RemoveApplicationCommand = new RelayCommand(p =>
        {
            if (p is string name) Applications.Remove(name);
        });
    }

    /// <summary>Sollevato a ogni modifica della configurazione (non dell'anteprima).</summary>
    public event Action? Changed;

    public int Index { get; }

    public string Title => $"Encoder {Index + 1}";

    public ObservableCollection<string> Applications { get; } = [];

    public RelayCommand AddApplicationCommand { get; }

    public RelayCommand RemoveApplicationCommand { get; }

    public TargetKind Target
    {
        get => _target;
        set
        {
            if (!SetProperty(ref _target, value)) return;
            OnPropertyChanged(nameof(IsApplications));
            Changed?.Invoke();
        }
    }

    public bool IsApplications => Target == TargetKind.Applications;

    public string? Label
    {
        get => _label;
        set
        {
            if (SetProperty(ref _label, value)) Changed?.Invoke();
        }
    }

    public double StepPercent
    {
        get => _stepPercent;
        set
        {
            if (!SetProperty(ref _stepPercent, value)) return;
            OnPropertyChanged(nameof(StepText));
            Changed?.Invoke();
        }
    }

    public string StepText => string.Format(CultureInfo.CurrentCulture, "{0:0.#}% per scatto", StepPercent);

    public bool Acceleration
    {
        get => _acceleration;
        set
        {
            if (SetProperty(ref _acceleration, value)) Changed?.Invoke();
        }
    }

    public bool Invert
    {
        get => _invert;
        set
        {
            if (SetProperty(ref _invert, value)) Changed?.Invoke();
        }
    }

    public LongPressAction LongPress
    {
        get => _longPress;
        set
        {
            if (SetProperty(ref _longPress, value)) Changed?.Invoke();
        }
    }

    /// <summary>Testo della ComboBox modificabile per aggiungere un'app.</summary>
    public string? NewApplication
    {
        get => _newApplication;
        set => SetProperty(ref _newApplication, value);
    }

    // --- Anteprima live -----------------------------------------------------

    public string LiveName
    {
        get => _liveName;
        private set => SetProperty(ref _liveName, value);
    }

    public int LiveVolume
    {
        get => _liveVolume;
        private set => SetProperty(ref _liveVolume, value);
    }

    public bool LiveMuted
    {
        get => _liveMuted;
        private set => SetProperty(ref _liveMuted, value);
    }

    public bool LiveAvailable
    {
        get => _liveAvailable;
        private set => SetProperty(ref _liveAvailable, value);
    }

    public string LiveVolumeText =>
        !LiveAvailable ? "non attivo" : LiveMuted ? "MUTE" : $"{LiveVolume}%";

    public void UpdateLive(ChannelSnapshot s)
    {
        LiveName = s.Name;
        LiveAvailable = s.Volume.HasValue;
        LiveVolume = s.Volume ?? 0;
        LiveMuted = s.Muted;
        OnPropertyChanged(nameof(LiveVolumeText));
    }

    public void Load(ChannelConfig c)
    {
        Target = c.Target;
        Label = c.Label;
        StepPercent = c.StepPercent;
        Acceleration = c.Acceleration;
        Invert = c.Invert;
        LongPress = c.LongPress;
        Applications.Clear();
        foreach (var app in c.Applications) Applications.Add(app);
        NewApplication = null;
    }

    public ChannelConfig ToConfig() => new()
    {
        Target = Target,
        Label = string.IsNullOrWhiteSpace(Label) ? null : Label.Trim(),
        StepPercent = StepPercent,
        Acceleration = Acceleration,
        Invert = Invert,
        LongPress = LongPress,
        Applications = [.. Applications],
    };

    private void AddApplication()
    {
        var name = AppConfig.NormalizeProcessName(NewApplication);
        if (name.Length > 0 && !Applications.Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            Applications.Add(name);
        }
        NewApplication = null;
    }
}
