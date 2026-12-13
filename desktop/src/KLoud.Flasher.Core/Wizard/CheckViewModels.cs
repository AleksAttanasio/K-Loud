
namespace KLoud.Flasher.Core.Wizard;

/// <summary>Riga di un controllo (automatico o manuale) con icona di stato.</summary>
public sealed class CheckItemViewModel : ObservableObject
{
    private string _name = "";
    private string _detail = "";
    private SelfTestStatus? _status;

    public string Id { get; init; } = "";

    /// <summary>Testi ricalcolati al cambio di lingua (vedi <see cref="Refresh"/>).</summary>
    public Func<string>? NameSource { get; init; }

    public Func<string>? DetailSource { get; set; }

    public void Refresh()
    {
        if (NameSource != null) Name = NameSource();
        Detail = DetailSource?.Invoke() ?? "";
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Detail
    {
        get => _detail;
        set => SetProperty(ref _detail, value);
    }

    /// <summary>Null = in attesa.</summary>
    public SelfTestStatus? Status
    {
        get => _status;
        set
        {
            if (!SetProperty(ref _status, value)) return;
            OnPropertyChanged(nameof(Symbol));
            OnPropertyChanged(nameof(IsPass));
            OnPropertyChanged(nameof(IsFail));
            OnPropertyChanged(nameof(IsWarning));
            OnPropertyChanged(nameof(IsNeutral));
        }
    }

    public string Symbol => _status switch
    {
        SelfTestStatus.Pass => "✓",
        SelfTestStatus.Fail => "✗",
        SelfTestStatus.Warning => "!",
        SelfTestStatus.Info => "i",
        _ => "…",
    };

    public bool IsPass => _status == SelfTestStatus.Pass;
    public bool IsFail => _status == SelfTestStatus.Fail;
    public bool IsWarning => _status == SelfTestStatus.Warning;
    public bool IsNeutral => _status is null or SelfTestStatus.Info;
}

/// <summary>Prova di una manopola: rotazione nei due sensi e pressione, o saltata.</summary>
public sealed class KnobTestViewModel(int channel, Action changed) : ObservableObject
{
    private bool _cw;
    private bool _ccw;
    private bool _press;
    private bool _skipped;
    private string _title = "";

    public int Channel { get; } = channel;

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public bool Cw
    {
        get => _cw;
        private set => Set(ref _cw, value);
    }

    public bool Ccw
    {
        get => _ccw;
        private set => Set(ref _ccw, value);
    }

    public bool Press
    {
        get => _press;
        private set => Set(ref _press, value);
    }

    public bool Skipped
    {
        get => _skipped;
        private set => Set(ref _skipped, value);
    }

    public bool Complete => _cw && _ccw && _press;

    public bool Done => Complete || _skipped;

    public bool CanSkip => !Done;

    public RelayCommand? SkipCommand { get; private set; }

    public KnobTestViewModel Init()
    {
        SkipCommand = new RelayCommand(() => Skipped = true);
        return this;
    }

    public void Apply(InputKind kind)
    {
        switch (kind)
        {
            case InputKind.Clockwise: Cw = true; break;
            case InputKind.CounterClockwise: Ccw = true; break;
            default: Press = true; break;
        }
    }

    private void Set(ref bool field, bool value, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (!SetProperty(ref field, value, name)) return;
        OnPropertyChanged(nameof(Complete));
        OnPropertyChanged(nameof(Done));
        OnPropertyChanged(nameof(CanSkip));
        changed();
    }
}
