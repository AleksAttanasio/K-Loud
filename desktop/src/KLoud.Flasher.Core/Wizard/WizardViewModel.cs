using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using KLoud.Core.Device;

namespace KLoud.Flasher.Core.Wizard;

public enum WizardStep
{
    Board,
    Unplug,
    Plug,
    Flash,
    Test,
    Done,
}

public enum TestState
{
    Starting,
    Running,
    NoAnswer,
}

/// <summary>Esito con cui si chiude l'installer (codice di uscita per gli installer combinati).</summary>
public static class ExitCodes
{
    public const int Completed = 0;
    public const int Failed = 1;
    public const int Aborted = 2;
}

/// <summary>
/// Procedura guidata: scheda e lingua → scollega → collega (porta trovata da sola) →
/// scrittura → test dei componenti → fine. "Interrompi" è disponibile in ogni passo.
/// La usano l'installer del firmware (finestra a sé) e la scheda Firmware dell'app
/// (<see cref="Embedded"/>: interrompere riporta al primo passo invece di chiudere).
/// Va creata e usata dal thread della UI: gli eventi dei thread di background passano
/// dal suo SynchronizationContext.
/// </summary>
public sealed class WizardViewModel : ObservableObject
{
    private static readonly TimeSpan PlugTimeout = TimeSpan.FromSeconds(60);

    private readonly FirmwareCatalog? _catalog;
    private readonly PortWatcher _watcher = new();
    private readonly StringBuilder _log = new();
    private readonly List<RelayCommand> _commands = [];

    private WizardStep _step = WizardStep.Board;
    private Board _board = Board.Nano;
    private FirmwareLanguage _language;
    private CancellationTokenSource? _stepCts;
    private Task _operation = Task.CompletedTask;
    private IReadOnlyList<string> _plugBaseline = [];
    private string? _port;
    private bool _plugTimedOut;
    private string? _selectedPort;
    private double _progress;
    private Func<string> _phase = () => "";
    private bool _isFlashing;
    private Func<string>? _flashError;
    private TestState _testState;
    private SelfTestSession? _session;
    private bool? _displaysOk;
    private bool _displaysSkipped;
    private int _ignoredErrors;
    private bool _testSkipped;
    private bool _confirmVisible;
    private bool _hadError;
    private IDisposable? _scanPause;
    private readonly SynchronizationContext _ui;

    public WizardViewModel(FirmwareCatalog? catalog, bool italian, bool fromInstaller = false, bool embedded = false)
    {
        _ui = SynchronizationContext.Current ?? new SynchronizationContext();
        _catalog = catalog;
        Embedded = embedded;
        S = new WizardStrings(italian);
        _language = italian ? FirmwareLanguage.Italian : FirmwareLanguage.English;
        FromInstaller = fromInstaller;

        NextCommand = Command(GoUnplug, () => HasFirmware);
        UnplugDoneCommand = Command(() => GoPlug(newBaseline: true));
        RetryPlugCommand = Command(() => GoPlug(newBaseline: false));
        RefreshPortsCommand = Command(RefreshPorts);
        UsePortCommand = Command(() => StartFlash(SelectedPort!), () => SelectedPort != null);
        RetryFlashCommand = Command(() => StartFlash(_port!), () => _port != null);
        StartOverCommand = Command(GoUnplug);
        SkipTestCommand = Command(() =>
        {
            _testSkipped = true;
            GoDone();
        });
        RetryTestCommand = Command(StartTest);
        IgnoreAndFinishCommand = Command(() =>
        {
            _ignoredErrors = FailureCount;
            GoDone();
        });
        FinishTestCommand = Command(GoDone);
        DisplaysYesCommand = Command(() => AnswerDisplays(true));
        DisplaysNoCommand = Command(() => AnswerDisplays(false));
        DisplaysSkipCommand = Command(() =>
        {
            _displaysSkipped = true;
            AnswerDisplays(null);
        });
        AbortCommand = Command(RequestAbort);
        ConfirmAbortCommand = Command(Abort);
        CancelAbortCommand = Command(() => ConfirmVisible = false);
        CloseCommand = Command(() =>
        {
            ExitCode = ExitCodes.Completed;
            if (Embedded) Reset();
            else CloseRequested?.Invoke(ExitCode);
        });
        CopyLogCommand = Command(() => CopyRequested?.Invoke(_log.ToString()));
        EnglishCommand = Command(() => S.Italian = false);
        ItalianCommand = Command(() => S.Italian = true);

        for (var ch = 1; ch <= 4; ch++) Knobs.Add(new KnobTestViewModel(ch, UpdateTest) { Title = S.Format("Knob", ch) }.Init());

        S.PropertyChanged += OnLanguageChanged;
    }

    public WizardStrings S { get; }

    public bool FromInstaller { get; }

    /// <summary>Dentro l'app: niente chiusura, si torna al primo passo.</summary>
    public bool Embedded { get; }

    public bool IsStandalone => !Embedded;

    public string CloseText => S[Embedded ? "InstallAgain" : "Close"];

    /// <summary>
    /// true fra "scollega" e la fine del test: la scheda è (o sarà) sulla USB. Intanto
    /// la scansione delle porte dell'app è sospesa (<see cref="SerialScan"/>).
    /// </summary>
    public bool IsBusy => Step is not (WizardStep.Board or WizardStep.Done);

    /// <summary>Torna al primo passo (dentro l'app, dopo la fine o un'interruzione).</summary>
    public void Reset()
    {
        _stepCts?.Cancel();
        EndSession();
        SetFlashError(null);
        SetPort(null);
        _testSkipped = false;
        _ignoredErrors = 0;
        _hadError = false;
        ConfirmVisible = false;
        Step = WizardStep.Board;
    }

    /// <summary>Chiude la finestra con il codice di uscita indicato.</summary>
    public event Action<int>? CloseRequested;

    /// <summary>Testo da copiare negli appunti (il log).</summary>
    public event Action<string>? CopyRequested;

    // ------------------------------------------------------------------ comandi

    public RelayCommand NextCommand { get; }
    public RelayCommand UnplugDoneCommand { get; }
    public RelayCommand RetryPlugCommand { get; }
    public RelayCommand RefreshPortsCommand { get; }
    public RelayCommand UsePortCommand { get; }
    public RelayCommand RetryFlashCommand { get; }
    public RelayCommand StartOverCommand { get; }
    public RelayCommand SkipTestCommand { get; }
    public RelayCommand RetryTestCommand { get; }
    public RelayCommand IgnoreAndFinishCommand { get; }
    public RelayCommand FinishTestCommand { get; }
    public RelayCommand DisplaysYesCommand { get; }
    public RelayCommand DisplaysNoCommand { get; }
    public RelayCommand DisplaysSkipCommand { get; }
    public RelayCommand AbortCommand { get; }
    public RelayCommand ConfirmAbortCommand { get; }
    public RelayCommand CancelAbortCommand { get; }
    public RelayCommand CloseCommand { get; }
    public RelayCommand CopyLogCommand { get; }
    public RelayCommand EnglishCommand { get; }
    public RelayCommand ItalianCommand { get; }

    private RelayCommand Command(Action execute, Func<bool>? canExecute = null)
    {
        var c = new RelayCommand(execute, canExecute);
        _commands.Add(c);
        return c;
    }

    private void RefreshCommands()
    {
        foreach (var c in _commands) c.Refresh();
    }

    // ------------------------------------------------------------------ passi

    public WizardStep Step
    {
        get => _step;
        private set
        {
            if (!SetProperty(ref _step, value)) return;
            foreach (var n in new[] { nameof(IsBoardStep), nameof(IsUnplugStep), nameof(IsPlugStep), nameof(IsFlashStep), nameof(IsTestStep), nameof(IsDoneStep), nameof(StepIndex), nameof(CanAbort), nameof(IsBusy) })
                OnPropertyChanged(n);
            if (IsBusy) _scanPause ??= SerialScan.Pause();
            else
            {
                _scanPause?.Dispose();
                _scanPause = null;
            }
            UpdateTest();
            RefreshCommands();
        }
    }

    public bool IsBoardStep => Step == WizardStep.Board;
    public bool IsUnplugStep => Step == WizardStep.Unplug;
    public bool IsPlugStep => Step == WizardStep.Plug;
    public bool IsFlashStep => Step == WizardStep.Flash;
    public bool IsTestStep => Step == WizardStep.Test;
    public bool IsDoneStep => Step == WizardStep.Done;
    public bool CanAbort => Step != WizardStep.Done && !(Embedded && Step == WizardStep.Board);

    /// <summary>Indicatore in alto: 0 scheda, 1 collega, 2 installa, 3 test, 4 fine.</summary>
    public int StepIndex => Step switch
    {
        WizardStep.Board => 0,
        WizardStep.Unplug or WizardStep.Plug => 1,
        WizardStep.Flash => 2,
        WizardStep.Test => 3,
        _ => 4,
    };

    private CancellationToken NewStepToken()
    {
        _stepCts?.Cancel();
        _stepCts?.Dispose();
        _stepCts = new CancellationTokenSource();
        return _stepCts.Token;
    }

    // ------------------------------------------------------------------ scheda e lingua

    public bool HasFirmware => _catalog?.Get(_board, _language) != null;

    public bool IsNano
    {
        get => _board == Board.Nano;
        set { if (value) SetBoard(Board.Nano); }
    }

    public bool IsC3
    {
        get => _board == Board.Esp32C3;
        set { if (value) SetBoard(Board.Esp32C3); }
    }

    public bool IsEnglishFirmware
    {
        get => _language == FirmwareLanguage.English;
        set { if (value) SetLanguage(FirmwareLanguage.English); }
    }

    public bool IsItalianFirmware
    {
        get => _language == FirmwareLanguage.Italian;
        set { if (value) SetLanguage(FirmwareLanguage.Italian); }
    }

    public string FirmwareVersionText => _catalog?.VersionOf(_board) is { } v ? S.Format("FirmwareVersion", v) : S["NoFirmware"];

    public bool IsUiItalian => S.Italian;

    private void SetBoard(Board board)
    {
        if (_board == board) return;
        _board = board;
        OnPropertyChanged(nameof(IsNano));
        OnPropertyChanged(nameof(IsC3));
        OnPropertyChanged(nameof(HasFirmware));
        OnPropertyChanged(nameof(FirmwareVersionText));
        OnPropertyChanged(nameof(PlugText));
        RefreshCommands();
    }

    private void SetLanguage(FirmwareLanguage language)
    {
        if (_language == language) return;
        _language = language;
        OnPropertyChanged(nameof(IsEnglishFirmware));
        OnPropertyChanged(nameof(IsItalianFirmware));
        OnPropertyChanged(nameof(HasFirmware));
        RefreshCommands();
    }

    // ------------------------------------------------------------------ scollega / collega

    private void GoUnplug()
    {
        EndSession();
        var ct = NewStepToken();
        SetFlashError(null);
        Step = WizardStep.Unplug;
        var baseline = _watcher.Snapshot();
        Run(async () =>
        {
            await _watcher.WaitForRemovalAsync(baseline, ct);
            GoPlug(newBaseline: true);
        });
    }

    public string PlugText => S[_board == Board.Nano ? "PlugTextNano" : "PlugTextC3"];

    public bool PlugTimedOut
    {
        get => _plugTimedOut;
        private set
        {
            if (!SetProperty(ref _plugTimedOut, value)) return;
            OnPropertyChanged(nameof(PlugStatus));
            OnPropertyChanged(nameof(IsWaitingForPort));
        }
    }

    public bool IsWaitingForPort => !_plugTimedOut && _port == null;

    public string PlugStatus =>
        _plugTimedOut ? S["PlugTimeout"] : _port != null ? S.Format("PlugFound", _port) : S["PlugWaiting"];

    public bool ShowCh340Hint => OperatingSystem.IsWindows() && _board == Board.Nano;

    public bool ShowC3BootHint => _board == Board.Esp32C3;

    public ObservableCollection<string> Ports { get; } = [];

    public string? SelectedPort
    {
        get => _selectedPort;
        set
        {
            if (SetProperty(ref _selectedPort, value)) RefreshCommands();
        }
    }

    private void GoPlug(bool newBaseline)
    {
        var ct = NewStepToken();
        if (newBaseline) _plugBaseline = _watcher.Snapshot();
        SetPort(null);
        PlugTimedOut = false;
        Step = WizardStep.Plug;
        OnPropertyChanged(nameof(ShowCh340Hint));
        OnPropertyChanged(nameof(ShowC3BootHint));
        Run(async () =>
        {
            var port = await _watcher.WaitForNewPortAsync(_plugBaseline, PlugTimeout, ct);
            if (port == null)
            {
                PlugTimedOut = true;
                RefreshPorts();
                return;
            }
            SetPort(port);
            await Task.Delay(800, ct);
            StartFlash(port);
        });
    }

    private void SetPort(string? port)
    {
        _port = port;
        OnPropertyChanged(nameof(PlugStatus));
        OnPropertyChanged(nameof(IsWaitingForPort));
        OnPropertyChanged(nameof(FlashTarget));
    }

    private void RefreshPorts()
    {
        Ports.Clear();
        foreach (var p in _watcher.Snapshot()) Ports.Add(p);
        SelectedPort = PortWatcher.Added(_plugBaseline, Ports).FirstOrDefault() ?? Ports.FirstOrDefault();
    }

    // ------------------------------------------------------------------ scrittura

    public double Progress
    {
        get => _progress;
        private set => SetProperty(ref _progress, value);
    }

    public string PhaseText => _phase();

    public bool IsFlashing
    {
        get => _isFlashing;
        private set
        {
            if (SetProperty(ref _isFlashing, value)) OnPropertyChanged(nameof(ShowFlashProgress));
        }
    }

    public string? FlashError => _flashError?.Invoke();

    public bool HasFlashError => _flashError != null;

    public bool ShowFlashProgress => !HasFlashError;

    public string FlashTarget => S.Format("FlashOnPort", BoardName, _port ?? "");

    public string LogText => _log.ToString();

    private string BoardName => S[_board == Board.Nano ? "BoardNano" : "BoardC3"];

    private void SetPhase(Func<string> phase)
    {
        _phase = phase;
        OnPropertyChanged(nameof(PhaseText));
    }

    private void SetFlashError(Func<string>? error)
    {
        _flashError = error;
        _hadError |= error != null;
        OnPropertyChanged(nameof(FlashError));
        OnPropertyChanged(nameof(HasFlashError));
        OnPropertyChanged(nameof(ShowFlashProgress));
    }

    private void Log(string line)
    {
        _ui.Post(_ =>
        {
            _log.Append(DateTime.Now.ToString("HH:mm:ss ")).AppendLine(line);
            OnPropertyChanged(nameof(LogText));
        }, null);
    }

    private void StartFlash(string port)
    {
        var image = _catalog?.Get(_board, _language);
        if (image == null) return;
        var ct = NewStepToken();
        SetPort(port);
        Step = WizardStep.Flash;
        SetFlashError(null);
        Progress = 0;
        SetPhase(() => S["PhaseConnecting"]);
        IsFlashing = true;
        Log($"{image.FileName} ({image.Version}) → {port}");

        var nano = _board == Board.Nano;
        var progress = new Progress<FlashProgress>(p =>
        {
            switch (p.Phase)
            {
                case FlashPhase.Connecting:
                    SetPhase(() => S["PhaseConnecting"]);
                    break;
                case FlashPhase.Erasing:
                    SetPhase(() => S["PhaseErasing"]);
                    break;
                case FlashPhase.Writing:
                    Progress = p.Fraction * (nano ? 70 : 100);
                    SetPhase(() => S.Format("PhaseWriting", p.Fraction * 100));
                    break;
                case FlashPhase.Verifying:
                    Progress = nano ? 70 + p.Fraction * 30 : 100;
                    SetPhase(() => S.Format("PhaseVerifying", p.Fraction * 100));
                    break;
                case FlashPhase.Done:
                    Progress = 100;
                    SetPhase(() => S["PhaseDone"]);
                    break;
            }
        });

        Run(async () =>
        {
            try
            {
                if (nano)
                {
                    var hex = IntelHex.Parse(Encoding.ASCII.GetString(image.Data));
                    await Stk500Programmer.ForPort(port).FlashAsync(hex, progress, Log, ct);
                }
                else
                {
                    var exe = EsptoolRunner.Locate(typeof(EsptoolRunner).Assembly)
                              ?? throw new FlashException(FlashErrorKind.ToolMissing, "esptool non trovato.");
                    await new EsptoolRunner(exe).FlashAsync(port, image.Data, progress, Log, ct);
                }
                IsFlashing = false;
                Progress = 100;
                SetPhase(() => S["PhaseDone"]);
                Log("OK");
                await Task.Delay(800, ct);
                StartTest();
            }
            catch (FlashException ex)
            {
                IsFlashing = false;
                Log(ex.Message);
                var key = "Err" + ex.Kind;
                SetFlashError(() => S[key]);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                IsFlashing = false;
                Log(ex.ToString());
                SetFlashError(() => S.Format("ErrUnexpected", ex.Message));
            }
            finally
            {
                IsFlashing = false;
            }
        });
    }

    // ------------------------------------------------------------------ test

    public TestState TestState
    {
        get => _testState;
        private set
        {
            if (!SetProperty(ref _testState, value)) return;
            OnPropertyChanged(nameof(IsTestStarting));
            OnPropertyChanged(nameof(IsTestRunning));
            OnPropertyChanged(nameof(IsTestNoAnswer));
            UpdateTest();
        }
    }

    public bool IsTestStarting => TestState == TestState.Starting;
    public bool IsTestRunning => TestState == TestState.Running;
    public bool IsTestNoAnswer => TestState == TestState.NoAnswer;

    public ObservableCollection<CheckItemViewModel> AutoChecks { get; } = [];

    public ObservableCollection<KnobTestViewModel> Knobs { get; } = [];

    public CheckItemViewModel DisplayCheck { get; } = new();

    public bool DisplaysAnswered => _displaysOk != null || _displaysSkipped;

    public bool AskDisplays => IsTestRunning && !DisplaysAnswered;

    public bool ShowDisplayHint => AutoChecks.Any(c => c.IsFail && c.Id is "OLED" or "MUX") || _displaysOk == false;

    public bool TestFinished =>
        TestState == TestState.NoAnswer || (TestState == TestState.Running && DisplaysAnswered && Knobs.All(k => k.Done));

    public int FailureCount =>
        TestState == TestState.NoAnswer ? 1 : AutoChecks.Count(c => c.IsFail) + (_displaysOk == false ? 1 : 0);

    public bool HasFailures => FailureCount > 0;

    public bool ShowSkipTest => IsTestStep && !TestFinished;

    public bool ShowFinishTest => IsTestStep && TestFinished && !HasFailures;

    public bool ShowIgnoreErrors => IsTestStep && TestFinished && HasFailures;

    public string TestResultText => HasFailures ? S["TestHasFailures"] : S["TestPassed"];

    private void StartTest()
    {
        EndSession();
        var ct = NewStepToken();
        Step = WizardStep.Test;
        AutoChecks.Clear();
        _displaysOk = null;
        _displaysSkipped = false;
        DisplayCheck.Status = null;
        Knobs.Clear();
        for (var ch = 1; ch <= 4; ch++) Knobs.Add(new KnobTestViewModel(ch, UpdateTest) { Title = S.Format("Knob", ch) }.Init());
        TestState = TestState.Starting;
        UpdateTest();

        var port = _port!;
        var board = _board;
        var image = _catalog?.Get(_board, _language);
        Run(async () =>
        {
            try
            {
                var session = await OpenSessionAsync(port, board, ct);
                _session = session;
                var lines = await session.RunReportAsync(
                    board == Board.Nano ? TimeSpan.FromSeconds(2) : TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(12), ct);
                foreach (var l in lines) Log(l);
                var checks = SelfTestParser.Parse(lines, board, image?.Version ?? "", _language);
                foreach (var c in checks) AutoChecks.Add(ToItem(c));
                DisplayCheck.Status = null;
                TestState = TestState.Running;
                session.InputReceived += ev => _ui.Post(_ => OnInput(ev), null);
                session.StartEvents();
            }
            catch (Exception ex) when (ex is TimeoutException or FlashException)
            {
                Log(ex.Message);
                EndSession();
                TestState = TestState.NoAnswer;
            }
        });
    }

    /// <summary>
    /// Apre la porta per il test. L'ESP32-C3 dopo il reset di esptool si ricollega alla USB:
    /// la porta può sparire per un attimo, quindi si riprova per qualche secondo.
    /// </summary>
    private static async Task<SelfTestSession> OpenSessionAsync(string port, Board board, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
        while (true)
        {
            try
            {
                return SelfTestSession.Open(port, board);
            }
            catch (FlashException) when (DateTime.UtcNow < deadline)
            {
                await Task.Delay(500, ct);
            }
        }
    }

    private void OnInput(InputEvent ev)
    {
        if (!IsTestRunning) return;
        var knob = Knobs.FirstOrDefault(k => k.Channel == ev.Channel);
        if (knob is { Skipped: false }) knob.Apply(ev.Kind);
    }

    private void AnswerDisplays(bool? ok)
    {
        _displaysOk = ok;
        DisplayCheck.Status = ok switch
        {
            true => SelfTestStatus.Pass,
            false => SelfTestStatus.Fail,
            null => SelfTestStatus.Info,
        };
        DisplayCheck.DetailSource = ok == null ? () => S["Skipped"] : null;
        DisplayCheck.Refresh();
        UpdateTest();
    }

    private void UpdateTest()
    {
        foreach (var n in new[]
                 {
                     nameof(DisplaysAnswered), nameof(AskDisplays), nameof(ShowDisplayHint), nameof(TestFinished),
                     nameof(FailureCount), nameof(HasFailures), nameof(ShowSkipTest), nameof(ShowFinishTest),
                     nameof(ShowIgnoreErrors), nameof(TestResultText),
                 })
            OnPropertyChanged(n);
    }

    private CheckItemViewModel ToItem(SelfTestCheck c)
    {
        var item = new CheckItemViewModel
        {
            Id = c.Id,
            Status = c.Status,
            NameSource = () => c.Id == "OLED" ? S.Format("CheckOLED", c.Channel) : S["Check" + c.Id],
            DetailSource = () => Detail(c),
        };
        item.Refresh();
        return item;
    }

    private string Detail(SelfTestCheck c)
    {
        switch (c.Id)
        {
            case "FW":
                return c.Actual == null ? S["DetailNoAnswer"]
                    : c.Status == SelfTestStatus.Pass ? c.Actual.Replace(':', ' ')
                    : S.Format("DetailFwExpected", c.Expected!, c.Actual);
            case "BT":
                return c.BtPowered == true ? S["DetailBtOn"] : c.BtPowered == false ? S["DetailBtOff"] : S["DetailNoAnswer"];
            case "PWR":
                if (c.Millivolts == null) return S["DetailNoAnswer"];
                var text = c.Millivolts < SelfTestParser.BatteryMissingMv
                    ? S["DetailNoBattery"]
                    : S.Format("DetailBattery", c.Millivolts.Value / 1000.0);
                return c.Usb == true ? $"{text} · {S["DetailUsbCharge"]}" : text;
            case "BLE":
                return c.Status == SelfTestStatus.Pass ? S["DetailOk"] : S["DetailNoAnswer"];
            default:
                return c.Status == SelfTestStatus.Pass ? S["DetailOk"] : S["DetailNotFound"];
        }
    }

    private void EndSession()
    {
        var s = _session;
        _session = null;
        s?.Dispose();
    }

    // ------------------------------------------------------------------ fine

    public string DoneSummary => _port == null
        ? ""
        : S.Format("DoneSummary", BoardName, _catalog?.VersionOf(_board) ?? "", S[_language == FirmwareLanguage.Italian ? "LangItalian" : "LangEnglish"], _port);

    public string DoneTestText =>
        _testSkipped ? S["DoneTestSkipped"] : _ignoredErrors > 0 ? S.Format("DoneTestIgnored", _ignoredErrors) : S["DoneTestPassed"];

    public bool DoneHasWarnings => _testSkipped || _ignoredErrors > 0;

    public string DoneNext => S[_board == Board.Nano ? "DoneNextNano" : "DoneNextC3"];

    private void GoDone()
    {
        EndSession();
        NewStepToken();
        Step = WizardStep.Done;
        OnPropertyChanged(nameof(DoneSummary));
        OnPropertyChanged(nameof(DoneTestText));
        OnPropertyChanged(nameof(DoneHasWarnings));
        OnPropertyChanged(nameof(DoneNext));
        UpdateTest();
    }

    // ------------------------------------------------------------------ interruzione

    public bool ConfirmVisible
    {
        get => _confirmVisible;
        private set
        {
            if (SetProperty(ref _confirmVisible, value)) OnPropertyChanged(nameof(ConfirmDetail));
        }
    }

    public string ConfirmDetail => IsFlashing ? S["ConfirmAbortFlashing"] : S[Embedded ? "ConfirmAbortEmbedded" : "ConfirmAbortText"];

    /// <summary>Chiamato dal pulsante Interrompi e dalla chiusura della finestra. True se si può chiudere subito.</summary>
    public bool RequestClose()
    {
        if (Step == WizardStep.Done)
        {
            ExitCode = ExitCodes.Completed;
            return true;
        }
        if (Step == WizardStep.Board)
        {
            ExitCode = _hadError ? ExitCodes.Failed : ExitCodes.Aborted;
            return true;
        }
        ConfirmVisible = true;
        return false;
    }

    public int ExitCode { get; private set; } = ExitCodes.Aborted;

    private void RequestAbort()
    {
        if (Embedded)
        {
            ConfirmVisible = true;
            return;
        }
        if (RequestClose()) CloseRequested?.Invoke(ExitCode);
    }

    private async void Abort()
    {
        ConfirmVisible = false;
        _stepCts?.Cancel();
        EndSession();
        // Attende che la scrittura in corso si fermi (porta chiusa, esptool terminato).
        await Task.WhenAny(_operation, Task.Delay(TimeSpan.FromSeconds(5)));
        ExitCode = _hadError ? ExitCodes.Failed : ExitCodes.Aborted;
        if (Embedded) Reset();
        else CloseRequested?.Invoke(ExitCode);
    }

    /// <summary>Esegue un'operazione del passo corrente sul thread della UI; l'annullamento non è un errore.</summary>
    private void Run(Func<Task> operation)
    {
        async Task Wrapper()
        {
            try
            {
                await operation();
            }
            catch (OperationCanceledException)
            {
            }
        }

        _operation = Wrapper();
    }

    private void OnLanguageChanged(object? sender, PropertyChangedEventArgs e)
    {
        foreach (var item in AutoChecks) item.Refresh();
        DisplayCheck.Refresh();
        foreach (var k in Knobs) k.Title = S.Format("Knob", k.Channel);
        foreach (var n in new[]
                 {
                     nameof(IsUiItalian), nameof(FirmwareVersionText), nameof(PlugText), nameof(PlugStatus), nameof(PhaseText),
                     nameof(FlashError), nameof(FlashTarget), nameof(TestResultText), nameof(DoneSummary), nameof(DoneTestText),
                     nameof(DoneNext), nameof(ConfirmDetail), nameof(CloseText),
                 })
            OnPropertyChanged(n);
    }
}
