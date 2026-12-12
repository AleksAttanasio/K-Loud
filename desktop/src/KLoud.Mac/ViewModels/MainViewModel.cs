using System.Collections.ObjectModel;
using Avalonia.Threading;
using KLoud.App.Behaviors;
using KLoud.Core.Audio;
using KLoud.Core.Config;
using KLoud.Core.Device;
using KLoud.Core.Mixing;
using KLoud.Platform.Mac;
using KLoud.Core.Protocol;

namespace KLoud.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly MixerHost _host;
    private readonly IDeviceConnection _connection;
    private readonly Dispatcher _dispatcher;
    private AppConfig _saved;
    private bool _loading;
    private bool _isDirty;
    private ConnectionState _connectionState = ConnectionState.Disconnected;
    private string? _connectedPort;
    private PowerMessage? _power;
    private string _statusMessage = string.Empty;
    private readonly Dictionary<string, AudioAppViewModel> _apps = new(StringComparer.OrdinalIgnoreCase);
    private readonly DispatcherTimer _appsTimer;
    private bool _refreshingApps;
    private bool _isSidebarCollapsed;
    private int _selectedPage;

    public MainViewModel(AppConfig saved, MixerHost host, IDeviceConnection connection)
    {
        _saved = saved;
        _host = host;
        _connection = connection;
        _dispatcher = Dispatcher.UIThread;

        for (var i = 0; i < AppConfig.ChannelCount; i++)
        {
            var ch = new ChannelViewModel(i, GetApp);
            ch.Changed += MarkDirty;
            Channels.Add(ch);
        }
        Settings.Changed += MarkDirty;

        SaveCommand = new RelayCommand(Save);
        RevertCommand = new RelayCommand(Revert, () => IsDirty);
        RefreshAppsCommand = new RelayCommand(async () => await RefreshAppsAsync());
        RefreshPortsCommand = new RelayCommand(RefreshPorts);
        ReconnectCommand = new RelayCommand(() => _connection.Reconnect());
        ToggleSidebarCommand = new RelayCommand(() => IsSidebarCollapsed = !IsSidebarCollapsed);
        // Un chip trascinato da un encoder sul pool viene rimosso dall'encoder.
        ReturnToPoolCommand = new RelayCommand(
            p =>
            {
                if (p is AppDropInfo { Source: { } source } info) source.RemoveApp(info.ProcessName);
            },
            p => p is AppDropInfo { Source: not null });

        _appsTimer = new DispatcherTimer(TimeSpan.FromSeconds(2), DispatcherPriority.Background,
            async (_, _) => await RefreshAppsAsync());
        _appsTimer.Stop();

        LoadFrom(saved);
        RefreshPorts();
    }

    /// <summary>Testo del tooltip dell'icona nella barra dei menu.</summary>
    public event Action<string>? TrayTextChanged;

    public ObservableCollection<ChannelViewModel> Channels { get; } = [];

    public SettingsViewModel Settings { get; } = new();

    /// <summary>Pool: app che hanno attualmente una sessione audio.</summary>
    public ObservableCollection<AudioAppViewModel> AvailableApps { get; } = [];

    public ObservableCollection<string> AvailablePorts { get; } = [];

    public IReadOnlyList<Option<DeviceTransport>> TransportOptions { get; } =
    [
        new(DeviceTransport.Serial, "Seriale (Arduino Nano + HC-05)"),
        new(DeviceTransport.Ble, "Bluetooth LE (ESP32-C3)"),
    ];

    public IReadOnlyList<Option<TargetKind>> TargetOptions { get; } =
    [
        new(TargetKind.Master, "Volume generale"),
        new(TargetKind.ActiveApplication, "Applicazione attiva"),
        new(TargetKind.Applications, "App specifiche"),
        new(TargetKind.Microphone, "Microfono"),
        new(TargetKind.SystemSounds, "Suoni di sistema"),
    ];

    public IReadOnlyList<Option<LongPressAction>> LongPressOptions { get; } =
    [
        new(LongPressAction.None, "Nessuna"),
        new(LongPressAction.MediaPlayPause, "Play / Pausa"),
        new(LongPressAction.MediaNextTrack, "Traccia successiva"),
        new(LongPressAction.MediaPreviousTrack, "Traccia precedente"),
    ];

    public RelayCommand SaveCommand { get; }

    public RelayCommand RevertCommand { get; }

    public RelayCommand RefreshAppsCommand { get; }

    public RelayCommand RefreshPortsCommand { get; }

    public RelayCommand ReconnectCommand { get; }

    public RelayCommand ToggleSidebarCommand { get; }

    public RelayCommand ReturnToPoolCommand { get; }

    public bool IsSidebarCollapsed
    {
        get => _isSidebarCollapsed;
        set => SetProperty(ref _isSidebarCollapsed, value);
    }

    /// <summary>0 = Encoder, 1 = Impostazioni.</summary>
    public int SelectedPage
    {
        get => _selectedPage;
        set
        {
            if (!SetProperty(ref _selectedPage, value)) return;
            OnPropertyChanged(nameof(PageTitle));
            OnPropertyChanged(nameof(PageSubtitle));
        }
    }

    public string PageTitle => SelectedPage == 0 ? "Encoder" : "Impostazioni";

    public string PageSubtitle => SelectedPage == 0
        ? "Scegli cosa controlla ogni manopola o trascina un'app dal pool"
        : "Connessione, avvio e risparmio energetico del dispositivo";

    public string ConfigPath => ConfigStore.DefaultPath;

    public bool IsDirty
    {
        get => _isDirty;
        private set
        {
            if (SetProperty(ref _isDirty, value)) CommandManager.InvalidateRequerySuggested();
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value)) OnPropertyChanged(nameof(StatusText));
        }
    }

    /// <summary>Testo della card di salvataggio (il messaggio di stato o il suggerimento iniziale).</summary>
    public string StatusText => StatusMessage.Length > 0
        ? StatusMessage
        : "Le modifiche diventano effettive dopo il salvataggio";

    public bool IsConnected => _connectionState == ConnectionState.Connected;

    public string ConnectionText => _connectionState switch
    {
        ConnectionState.Connected => $"Connesso ({_connectedPort})",
        ConnectionState.Connecting => "Ricerca del dispositivo...",
        _ => "Non connesso",
    };

    public string BatteryText => _power is not { } p || !IsConnected
        ? string.Empty
        : p.Usb ? $"Batteria {p.Percent}% · in carica" : $"Batteria {p.Percent}%";

    public string TrayText
    {
        get
        {
            var text = "K-Loud · " + ConnectionText;
            if (BatteryText.Length > 0) text += " · " + BatteryText;
            return text;
        }
    }

    // --- Eventi dal mixer / connessione (thread di background) ---------------

    public void OnChannelChanged(ChannelSnapshot snapshot) =>
        _dispatcher.Post(() => Channels[snapshot.Channel].UpdateLive(snapshot));

    public void OnPowerChanged(PowerMessage power) =>
        _dispatcher.Post(() =>
        {
            _power = power;
            NotifyStatus();
        });

    public void OnConnectionChanged(ConnectionState state, string? port) =>
        _dispatcher.Post(() =>
        {
            _connectionState = state;
            _connectedPort = port;
            NotifyStatus();
        });

    /// <summary>Memorizza la porta COM o l'indirizzo BLE trovato per provarlo per primo.</summary>
    public void OnDeviceDiscovered(DeviceTransport transport, string id) =>
        _dispatcher.Post(() =>
        {
            if (transport == DeviceTransport.Ble)
            {
                if (string.Equals(_saved.LastBleAddress, id, StringComparison.OrdinalIgnoreCase)) return;
                _saved.LastBleAddress = id;
            }
            else
            {
                if (string.Equals(_saved.LastWorkingPort, id, StringComparison.OrdinalIgnoreCase)) return;
                _saved.LastWorkingPort = id;
            }
            TrySave(_saved);
        });

    /// <summary>Aggiorna periodicamente il pool solo mentre la finestra è visibile.</summary>
    public void SetAppsPolling(bool enabled)
    {
        if (enabled)
        {
            _appsTimer.Start();
            _ = RefreshAppsAsync();
        }
        else
        {
            _appsTimer.Stop();
        }
    }

    public async Task RefreshAppsAsync()
    {
        if (_refreshingApps) return;
        _refreshingApps = true;
        try
        {
            var apps = await _host.InvokeAsync(m => m.GetAudioApps());
            var running = new List<AudioAppViewModel>(apps.Count);
            foreach (var info in apps)
            {
                var app = GetApp(info.ProcessName);
                app.DisplayName = info.DisplayName;
                app.Icon ??= AppIconCache.Get(info.ExecutablePath);
                running.Add(app);
            }
            foreach (var app in _apps.Values) app.IsRunning = running.Contains(app);

            // Aggiornamento in place: evita di ricreare le tile (e di interrompere un drag).
            for (var i = AvailableApps.Count - 1; i >= 0; i--)
            {
                if (!running.Contains(AvailableApps[i])) AvailableApps.RemoveAt(i);
            }
            for (var i = 0; i < running.Count; i++)
            {
                var current = AvailableApps.IndexOf(running[i]);
                if (current < 0) AvailableApps.Insert(i, running[i]);
                else if (current != i) AvailableApps.Move(current, i);
            }
        }
        finally
        {
            _refreshingApps = false;
        }
    }

    /// <summary>Istanza condivisa fra pool ed encoder per un nome processo.</summary>
    private AudioAppViewModel GetApp(string processName)
    {
        if (!_apps.TryGetValue(processName, out var app))
        {
            app = new AudioAppViewModel(AppConfig.NormalizeProcessName(processName));
            _apps[processName] = app;
        }
        return app;
    }

    // --- Comandi ---------------------------------------------------------------

    private void Save()
    {
        var config = _saved.Clone();
        Settings.ApplyTo(config);
        config.Channels = Channels.Select(c => c.ToConfig()).ToList();
        config.Normalize();

        if (!TrySave(config)) return;

        try
        {
            MacAutoStart.SetEnabled(config.StartWithWindows, Environment.ProcessPath!);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            StatusMessage = "Impossibile aggiornare l'avvio automatico: " + ex.Message;
            return;
        }

        _saved = config;
        var forMixer = config.Clone();
        _host.Post(m => m.ApplyConfig(forMixer));
        _connection.Configure(config);

        LoadFrom(config);
        StatusMessage = $"Configurazione salvata alle {DateTime.Now:HH:mm:ss}";
    }

    private void Revert()
    {
        LoadFrom(_saved);
        StatusMessage = "Modifiche annullate";
    }

    private void RefreshPorts()
    {
        var current = Settings.PortName;
        AvailablePorts.Clear();
        AvailablePorts.Add(AppConfig.AutoPort);
        foreach (var p in DeviceConnection.GetPortNames()) AvailablePorts.Add(p);
        Settings.PortName = current;
    }

    private bool TrySave(AppConfig config)
    {
        try
        {
            ConfigStore.Save(config);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusMessage = "Errore nel salvataggio: " + ex.Message;
            return false;
        }
    }

    private void LoadFrom(AppConfig config)
    {
        _loading = true;
        try
        {
            Settings.Load(config);
            for (var i = 0; i < Channels.Count; i++) Channels[i].Load(config.Channels[i]);
        }
        finally
        {
            _loading = false;
        }
        IsDirty = false;
    }

    private void MarkDirty()
    {
        if (_loading) return;
        IsDirty = true;
        StatusMessage = "Modifiche non salvate";
    }

    private void NotifyStatus()
    {
        OnPropertyChanged(nameof(IsConnected));
        OnPropertyChanged(nameof(ConnectionText));
        OnPropertyChanged(nameof(BatteryText));
        TrayTextChanged?.Invoke(TrayText);
    }
}
