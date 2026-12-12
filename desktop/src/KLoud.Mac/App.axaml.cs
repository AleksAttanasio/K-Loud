using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using KLoud.App.ViewModels;
using KLoud.Core.Config;
using KLoud.Core.Device;
using KLoud.Core.Localization;
using KLoud.Core.Mixing;
using KLoud.Core.Platform;
using KLoud.Platform.Mac;

namespace KLoud.App;

public partial class App : Application
{
    private IClassicDesktopStyleApplicationLifetime? _desktop;
    private IDeviceConnection? _connection;
    private MixerHost? _host;
    private TrayIcon? _tray;
    private MainWindow? _window;
    private MainViewModel? _vm;
    private bool _exiting;
    private bool _cleanedUp;

    /// <summary>Istanza singola acquisita in <see cref="Program"/>.</summary>
    public static SingleInstance? Instance { get; set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop) return;
        _desktop = desktop;

        Dispatcher.UIThread.UnhandledException += (_, args) =>
        {
            LogError(args.Exception);
            args.Handled = true; // un errore della UI non deve chiudere l'app nella barra dei menu
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) => LogError(args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            LogError(args.Exception);
            args.SetObserved();
        };

        MacUi.Initialize();
        Instance?.Listen(() => Dispatcher.UIThread.Post(ShowMainWindow));

        var config = ConfigStore.Load();
        Loc.Instance.Language = config.Language;
        LocalizeAppMenu();
        Loc.Instance.LanguageChanged += LocalizeAppMenu;
        MacAutoStart.Sync(config.StartWithWindows, Environment.ProcessPath!);

        _connection = new SwitchableDeviceConnection(config, transport => transport switch
        {
            DeviceTransport.Ble => new MacBleDeviceConnection(),
            _ => new DeviceConnection(),
        });

        var mixerConfig = config.Clone();
        var ownProcess = Process.GetCurrentProcess().ProcessName;
        _host = new MixerHost(() => new Mixer(
            new MacAudioBackend(), new MacForegroundTracker(), new MacMediaKeys(), _connection, mixerConfig, ownProcess));

        var vm = new MainViewModel(config, _host, _connection);
        _vm = vm;

        _host.Created += mixer =>
        {
            mixer.ChannelChanged += vm.OnChannelChanged;
            mixer.PowerChanged += vm.OnPowerChanged;
        };
        var host = _host;
        _connection.MessageReceived += msg => host.Post(m => m.Handle(msg, DateTime.UtcNow));
        _connection.StateChanged += (state, port) =>
        {
            if (state == ConnectionState.Connected) host.Post(m => m.Resync());
            vm.OnConnectionChanged(state, port);
        };
        _connection.DeviceDiscovered += vm.OnDeviceDiscovered;

        CreateTrayIcon();
        vm.TrayTextChanged += text =>
        {
            if (_tray != null) _tray.ToolTipText = text;
        };

        _window = new MainWindow { DataContext = vm };
        _window.Closing += (_, args) =>
        {
            // Chiudere la finestra la nasconde: l'app resta attiva nella barra dei menu.
            if (_exiting) return;
            args.Cancel = true;
            HideMainWindow();
        };
        _window.PropertyChanged += (_, args) =>
        {
            if (args.Property == Visual.IsVisibleProperty) vm.SetAppsPolling(args.GetNewValue<bool>());
        };

        // Click sull'icona nel Dock o nuova apertura dal Finder con la finestra nascosta.
        if (TryGetFeature(typeof(IActivatableLifetime)) is IActivatableLifetime activatable)
        {
            activatable.Activated += (_, args) =>
            {
                if (args.Kind == ActivationKind.Reopen) ShowMainWindow();
            };
        }
        desktop.ShutdownRequested += (_, _) => Cleanup();
        desktop.Exit += (_, _) => Cleanup();

        _host.Start();
        _connection.Start();

        var autoStarted = desktop.Args?.Contains(StartupArguments.Minimized, StringComparer.OrdinalIgnoreCase) ?? false;
        if (autoStarted && config.StartMinimized) MacUi.SetDockVisible(false);
        else ShowMainWindow();
    }

    private void CreateTrayIcon()
    {
        var menu = new NativeMenu();
        var open = MenuItem(ShowMainWindow);
        var reconnect = MenuItem(() => _connection?.Reconnect());
        var exit = MenuItem(ExitApplication);
        menu.Add(open);
        menu.Add(reconnect);
        menu.Add(new NativeMenuItemSeparator());
        menu.Add(exit);
        void Localize()
        {
            open.Header = Loc.Instance["MenuOpen"];
            reconnect.Header = Loc.Instance["MenuReconnect"];
            exit.Header = Loc.Instance["MenuExit"];
        }
        Localize();
        Loc.Instance.LanguageChanged += Localize;

        _tray = new TrayIcon
        {
            Icon = new WindowIcon(TrayIconRenderer.Render()),
            ToolTipText = "K-Loud",
            Menu = menu,
            IsVisible = true,
        };
        _tray.Clicked += (_, _) => ShowMainWindow();
        TrayIcon.SetIcons(this, [_tray]);
    }

    // Voci del menu dell'app (App.axaml).
    private void OnOpenClick(object? sender, EventArgs e) => ShowMainWindow();

    private void OnReconnectClick(object? sender, EventArgs e) => _connection?.Reconnect();

    private void OnHideClick(object? sender, EventArgs e) => HideMainWindow();

    private void OnQuitClick(object? sender, EventArgs e) => ExitApplication();

    /// <summary>Testi del menu dell'app (App.axaml), nell'ordine in cui sono dichiarate le voci.</summary>
    private void LocalizeAppMenu()
    {
        string[] keys = ["MenuOpen", "MenuReconnect", "MenuHide", "MenuCloseWindow", "MenuQuitApp"];
        var items = NativeMenu.GetMenu(this)?.Items.OfType<NativeMenuItem>().ToList();
        if (items == null) return;
        for (var i = 0; i < items.Count && i < keys.Length; i++) items[i].Header = Loc.Instance[keys[i]];
    }

    private static NativeMenuItem MenuItem(Action action)
    {
        var item = new NativeMenuItem();
        item.Click += (_, _) => action();
        return item;
    }

    private void ShowMainWindow()
    {
        if (_window == null) return;
        MacUi.SetDockVisible(true);
        if (!_window.IsVisible) _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    private void HideMainWindow()
    {
        if (_window == null) return;
        _window.Hide();
        MacUi.SetDockVisible(false);
    }

    private void ExitApplication()
    {
        _exiting = true;
        _window?.Close();
        Cleanup();
        _desktop?.Shutdown();
    }

    private void Cleanup()
    {
        if (_cleanedUp) return;
        _cleanedUp = true;
        _exiting = true;
        if (_tray != null) _tray.IsVisible = false;
        _tray?.Dispose();
        _tray = null;
        _connection?.Dispose();
        _connection = null;
        _host?.Dispose();
        _host = null;
        Instance?.Dispose();
        Instance = null;
    }

    private static void LogError(Exception? ex)
    {
        if (ex == null) return;
        try
        {
            var path = Path.Combine(ConfigStore.DataDirectory, "error.log");
            Directory.CreateDirectory(ConfigStore.DataDirectory);
            File.AppendAllText(path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}");
        }
        catch (Exception logEx) when (logEx is IOException or UnauthorizedAccessException)
        {
        }
    }
}
