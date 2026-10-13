using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using KLoud.Core.Audio;
using KLoud.Core.Config;
using KLoud.Core.Device;
using KLoud.Core.Mixing;
using KLoud.Core.Platform;
using KLoud.Core.Protocol;

namespace KLoud.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly MixerHost _host;
    private readonly DeviceConnection _connection;
    private readonly Dispatcher _dispatcher;
    private AppConfig _saved;
    private bool _loading;
    private bool _isDirty;
    private ConnectionState _connectionState = ConnectionState.Disconnected;
    private string? _connectedPort;
    private PowerMessage? _power;
    private string _statusMessage = string.Empty;

    public MainViewModel(AppConfig saved, MixerHost host, DeviceConnection connection)
    {
        _saved = saved;
        _host = host;
        _connection = connection;
        _dispatcher = Application.Current.Dispatcher;

        for (var i = 0; i < AppConfig.ChannelCount; i++)
        {
            var ch = new ChannelViewModel(i);
            ch.Changed += MarkDirty;
            Channels.Add(ch);
        }
        Settings.Changed += MarkDirty;

        SaveCommand = new RelayCommand(Save);
        RevertCommand = new RelayCommand(Revert, () => IsDirty);
        RefreshAppsCommand = new RelayCommand(async () => await RefreshAppsAsync());
        RefreshPortsCommand = new RelayCommand(RefreshPorts);
        ReconnectCommand = new RelayCommand(() => _connection.Reconnect());

        LoadFrom(saved);
        RefreshPorts();
    }

    /// <summary>Testo del tooltip dell'icona nella tray.</summary>
    public event Action<string>? TrayTextChanged;

    public ObservableCollection<ChannelViewModel> Channels { get; } = [];

    public SettingsViewModel Settings { get; } = new();

    public ObservableCollection<AudioAppInfo> AvailableApps { get; } = [];

    public ObservableCollection<string> AvailablePorts { get; } = [];

    public IReadOnlyList<Option<TargetKind>> TargetOptions { get; } =
    [
        new(TargetKind.Master, "Volume generale"),
        new(TargetKind.ActiveApplication, "Applicazione attiva"),
        new(TargetKind.Applications, "Applicazioni specifiche"),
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

    public string ConfigPath => ConfigStore.DefaultPath;

    public bool IsDirty
    {
        get => _isDirty;
        private set => SetProperty(ref _isDirty, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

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
            return text.Length > 63 ? text[..63] : text; // limite di NotifyIcon.Text
        }
    }

    // --- Eventi dal mixer / connessione (thread di background) ---------------

    public void OnChannelChanged(ChannelSnapshot snapshot) =>
        _dispatcher.BeginInvoke(() => Channels[snapshot.Channel].UpdateLive(snapshot));

    public void OnPowerChanged(PowerMessage power) =>
        _dispatcher.BeginInvoke(() =>
        {
            _power = power;
            NotifyStatus();
        });

    public void OnConnectionChanged(ConnectionState state, string? port) =>
        _dispatcher.BeginInvoke(() =>
        {
            _connectionState = state;
            _connectedPort = port;
            NotifyStatus();
        });

    /// <summary>Memorizza la porta trovata in auto-rilevamento per provarla per prima.</summary>
    public void OnPortDiscovered(string port) =>
        _dispatcher.BeginInvoke(() =>
        {
            if (string.Equals(_saved.LastWorkingPort, port, StringComparison.OrdinalIgnoreCase)) return;
            _saved.LastWorkingPort = port;
            TrySave(_saved);
        });

    public async Task RefreshAppsAsync()
    {
        var apps = await _host.InvokeAsync(m => m.GetAudioApps());
        AvailableApps.Clear();
        foreach (var app in apps) AvailableApps.Add(app);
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
            AutoStart.SetEnabled(config.StartWithWindows, Environment.ProcessPath!);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            StatusMessage = "Impossibile aggiornare l'avvio automatico: " + ex.Message;
            return;
        }

        _saved = config;
        var forMixer = config.Clone();
        _host.Post(m => m.ApplyConfig(forMixer));
        _connection.Configure(config.PortName, config.LastWorkingPort);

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
