using Avalonia;

namespace KLoud.App;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Istanza singola: un secondo avvio mostra la finestra di quella già attiva ed esce.
        using var instance = SingleInstance.TryAcquire();
        if (instance == null)
        {
            SingleInstance.SignalExisting();
            return 0;
        }

        // Senza display attivi (schermo spento all'avvio al login) Avalonia non riesce ad avviare il rendering.
        KLoud.Platform.Mac.MacUi.WaitForActiveDisplay();

        return BuildAvaloniaApp()
            .AfterSetup(_ => App.Instance = instance)
            .StartWithClassicDesktopLifetime(args, Avalonia.Controls.ShutdownMode.OnExplicitShutdown);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .With(new MacOSPlatformOptions { ShowInDock = true, DisableDefaultApplicationMenuItems = true })
            .LogToTrace();
}
