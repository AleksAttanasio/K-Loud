using System.Globalization;
using KLoud.Core.Localization;
using ImageSource = System.Windows.Media.ImageSource;

namespace KLoud.App.ViewModels;

/// <summary>Un'applicazione (per nome processo) mostrata nel pool o assegnata a un encoder.</summary>
public sealed class AudioAppViewModel : ObservableObject
{
    private string _displayName;
    private ImageSource? _icon;
    private bool _isRunning;

    public AudioAppViewModel(string processName)
    {
        ProcessName = processName;
        _displayName = processName.Length == 0
            ? processName
            : char.ToUpper(processName[0], CultureInfo.CurrentCulture) + processName[1..];
        Loc.Instance.LanguageChanged += () => OnPropertyChanged(nameof(ToolTipText));
    }

    public string ProcessName { get; }

    public string DisplayName
    {
        get => _displayName;
        set
        {
            if (SetProperty(ref _displayName, value)) OnPropertyChanged(nameof(Initial));
        }
    }

    /// <summary>Lettera mostrata quando l'icona non è disponibile.</summary>
    public string Initial => DisplayName.Length > 0 ? DisplayName[..1].ToUpper(CultureInfo.CurrentCulture) : "?";

    public ImageSource? Icon
    {
        get => _icon;
        set
        {
            if (SetProperty(ref _icon, value)) OnPropertyChanged(nameof(HasIcon));
        }
    }

    public bool HasIcon => Icon != null;

    /// <summary>L'app ha una sessione audio attiva.</summary>
    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            if (SetProperty(ref _isRunning, value)) OnPropertyChanged(nameof(ToolTipText));
        }
    }

    public string ToolTipText => IsRunning ? $"{DisplayName} ({ProcessName})" : $"{DisplayName} ({ProcessName}) · {Loc.Instance["AppNotRunning"]}";
}
