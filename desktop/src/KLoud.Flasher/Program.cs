using Avalonia;

namespace KLoud.Flasher;

internal static class Program
{
    /// <summary>Argomento passato dagli installer combinati: la finestra lo segnala come ultimo passo.</summary>
    public const string FromInstallerArg = "--from-installer";

    /// <summary>Lingua dell'interfaccia imposta dall'installer: --lang=it oppure --lang=en.</summary>
    public const string LangArg = "--lang=";

    [STAThread]
    public static int Main(string[] args)
    {
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        return App.ExitCode;
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .With(new MacOSPlatformOptions { ShowInDock = true, DisableDefaultApplicationMenuItems = true })
            .LogToTrace();
}
