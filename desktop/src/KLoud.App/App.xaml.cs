using System.Diagnostics;
using System.Windows;
using KLoud.App.ViewModels;
using KLoud.Core.Audio;
using KLoud.Core.Config;
using KLoud.Core.Localization;
using KLoud.Core.Device;
using KLoud.Core.Mixing;
using KLoud.Core.Platform;

namespace KLoud.App;

public partial class App : Application
{
    private const string MutexName = "KLoud.SingleInstance";
    private const string ShowEventName = "KLoud.ShowWindow";

    private Mutex? _mutex;
    private EventWaitHandle? _showEvent;
    private RegisteredWaitHandle? _showWait;
    private IDeviceConnection? _connection;
    private MixerHost? _host;
    private TrayIcon? _tray;
    private MainWindow? _window;
    private bool _exiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            LogError(args.Exception);
            args.Handled = true; // un errore della UI non deve chiudere l'app nella tray
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) => LogError(args.ExceptionObject as Exception);

        // Istanza singola: un secondo avvio mostra la finestra di quella già attiva.
        _mutex = new Mutex(true, MutexName, out var isFirst);
        if (!isFirst)
        {
            if (EventWaitHandle.TryOpenExisting(ShowEventName, out var existing)) existing.Set();
            _mutex.Dispose();
            _mutex = null;
            Shutdown();
            return;
        }
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        _showWait = ThreadPool.RegisterWaitForSingleObject(_showEvent,
            (_, _) => Dispatcher.BeginInvoke(ShowMainWindow), null, Timeout.Infinite, executeOnlyOnce: false);

        var config = ConfigStore.Load();
        Loc.Instance.Language = config.Language;
        SyncAutoStart(config);

        _connection = new SwitchableDeviceConnection(config);

        var mixerConfig = config.Clone();
        var ownProcess = Process.GetCurrentProcess().ProcessName;
        _host = new MixerHost(() => new Mixer(
            new CoreAudioBackend(), new ForegroundTracker(), new MediaKeys(), _connection, mixerConfig, ownProcess));

        var vm = new MainViewModel(config, _host, _connection);

        _host.Created += mixer =>
        {
            mixer.ChannelChanged += vm.OnChannelChanged;
            mixer.PowerChanged += vm.OnPowerChanged;
        };
        _connection.MessageReceived += msg => _host.Post(m => m.Handle(msg, DateTime.UtcNow));
        _connection.StateChanged += (state, port) =>
        {
            if (state == ConnectionState.Connected) _host.Post(m => m.Resync());
            vm.OnConnectionChanged(state, port);
        };
        _connection.DeviceDiscovered += vm.OnDeviceDiscovered;

        _tray = new TrayIcon();
        _tray.OpenRequested += ShowMainWindow;
        _tray.ReconnectRequested += _connection.Reconnect;
        _tray.ExitRequested += ExitApplication;
        vm.TrayTextChanged += text => _tray?.SetText(text);

        _window = new MainWindow { DataContext = vm, Icon = _tray.WindowIcon };
        _window.Closing += (_, args) =>
        {
            // Chiudere la finestra la nasconde: l'app resta attiva nella tray.
            if (_exiting) return;
            args.Cancel = true;
            _window.Hide();
        };
        _window.IsVisibleChanged += (_, args) => vm.SetAppsPolling((bool)args.NewValue);

        _host.Start();
        _connection.Start();

        var autoStarted = e.Args.Contains(AutoStart.MinimizedArgument, StringComparer.OrdinalIgnoreCase);
        if (!(autoStarted && config.StartMinimized)) ShowMainWindow();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Cleanup();
        base.OnExit(e);
    }

    private void ShowMainWindow()
    {
        if (_window == null) return;
        if (!_window.IsVisible) _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void ExitApplication()
    {
        _exiting = true;
        _window?.Close();
        Cleanup();
        Shutdown();
    }

    private void Cleanup()
    {
        _tray?.Dispose();
        _tray = null;
        _connection?.Dispose();
        _connection = null;
        _host?.Dispose();
        _host = null;
        _showWait?.Unregister(null);
        _showWait = null;
        _showEvent?.Dispose();
        _showEvent = null;
        if (_mutex != null)
        {
            _mutex.ReleaseMutex();
            _mutex.Dispose();
            _mutex = null;
        }
    }

    private static void LogError(Exception? ex)
    {
        if (ex == null) return;
        try
        {
            var path = Path.Combine(Path.GetDirectoryName(ConfigStore.DefaultPath)!, "error.log");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.AppendAllText(path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}");
        }
        catch (Exception logEx) when (logEx is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Riallinea la voce di avvio automatico (l'eseguibile potrebbe essere stato spostato).</summary>
    private static void SyncAutoStart(AppConfig config)
    {
        try
        {
            if (config.StartWithWindows) AutoStart.SetEnabled(true, Environment.ProcessPath!);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            Debug.WriteLine($"K-Loud: autostart sync failed: {ex.Message}");
        }
    }
}
