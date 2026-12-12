using System.Collections.ObjectModel;
using System.Globalization;
using KLoud.App.Behaviors;
using KLoud.Core.Config;
using KLoud.Core.Localization;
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
    private readonly Func<string, AudioAppViewModel> _resolveApp;

    private string _liveName = "---";
    private int _liveVolume;
    private bool _liveAvailable;
    private bool _liveMuted;

    /// <param name="resolveApp">Restituisce l'istanza condivisa (icona, nome) di un'app dato il nome processo.</param>
    public ChannelViewModel(int index, Func<string, AudioAppViewModel> resolveApp)
    {
        Index = index;
        _resolveApp = resolveApp;
        Loc.Instance.LanguageChanged += () =>
        {
            OnPropertyChanged(nameof(Title));
            OnPropertyChanged(nameof(StepText));
            OnPropertyChanged(nameof(LiveVolumeText));
        };
        Applications.CollectionChanged += (_, _) =>
        {
            SyncAssignedApps();
            Changed?.Invoke();
        };
        AcceptAppCommand = new RelayCommand(
            p =>
            {
                if (p is not AppDropInfo info) return;
                AcceptApp(info.ProcessName);
                info.Source?.RemoveApp(info.ProcessName); // da un altro encoder: spostamento
            },
            p => p is AppDropInfo info && info.Source != this);
        RemoveApplicationCommand = new RelayCommand(p =>
        {
            if (p is AudioAppViewModel app) RemoveApp(app.ProcessName);
            else if (p is string name) RemoveApp(name);
        });
    }

    /// <summary>Sollevato a ogni modifica della configurazione (non dell'anteprima).</summary>
    public event Action? Changed;

    public int Index { get; }

    public string Title => Loc.Instance.Format("ChannelTitle", Index + 1);

    /// <summary>Nomi processo assegnati (quelli salvati nella configurazione).</summary>
    public ObservableCollection<string> Applications { get; } = [];

    /// <summary>Le stesse app di <see cref="Applications"/>, con icona e nome, per la vista.</summary>
    public ObservableCollection<AudioAppViewModel> AssignedApps { get; } = [];

    /// <summary>Drop di un'app (dal pool o da un altro encoder) su questo encoder.</summary>
    public RelayCommand AcceptAppCommand { get; }

    public RelayCommand RemoveApplicationCommand { get; }

    public TargetKind Target
    {
        get => _target;
        set
        {
            if (!SetProperty(ref _target, value)) return;
            OnPropertyChanged(nameof(IsApplications));
            OnPropertyChanged(nameof(HasAssignedApps));
            Changed?.Invoke();
        }
    }

    public bool IsApplications => Target == TargetKind.Applications;

    /// <summary>Mostra i chip delle app (solo in modalità "Applicazioni specifiche").</summary>
    public bool HasAssignedApps => IsApplications && Applications.Count > 0;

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

    public string StepText => Loc.Instance.Format("ChannelStep", StepPercent);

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
        !LiveAvailable ? Loc.Instance["PreviewInactive"] : LiveMuted ? "MUTE" : $"{LiveVolume}%";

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

    /// <summary>Assegna un'app: l'encoder passa ad "Applicazioni specifiche" se controllava altro.</summary>
    public void AcceptApp(string processName)
    {
        var name = AppConfig.NormalizeProcessName(processName);
        if (name.Length == 0) return;
        Target = TargetKind.Applications;
        if (!Applications.Contains(name, StringComparer.OrdinalIgnoreCase)) Applications.Add(name);
    }

    public void RemoveApp(string processName)
    {
        var existing = Applications.FirstOrDefault(a => string.Equals(a, processName, StringComparison.OrdinalIgnoreCase));
        if (existing != null) Applications.Remove(existing);
    }

    private void SyncAssignedApps()
    {
        AssignedApps.Clear();
        foreach (var name in Applications) AssignedApps.Add(_resolveApp(name));
        OnPropertyChanged(nameof(HasAssignedApps));
    }
}
