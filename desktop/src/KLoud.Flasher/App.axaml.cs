using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using KLoud.Flasher.Core;
using KLoud.Flasher.Core.Wizard;

namespace KLoud.Flasher;

public partial class App : Application
{
    /// <summary>Codice di uscita: 0 completato, 1 errore, 2 interrotto (vedi <see cref="ExitCodes"/>).</summary>
    public static int ExitCode { get; private set; } = ExitCodes.Aborted;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop) return;

        var args = desktop.Args ?? [];
        var fromInstaller = args.Contains(Program.FromInstallerArg, StringComparer.OrdinalIgnoreCase);
        // --lang=it|en: lingua scelta nell'installer combinato; altrimenti quella del sistema.
        var lang = args.FirstOrDefault(a => a.StartsWith(Program.LangArg, StringComparison.OrdinalIgnoreCase))?[Program.LangArg.Length..];
        var italian = lang != null ? lang.Equals("it", StringComparison.OrdinalIgnoreCase) : WizardStrings.SystemIsItalian();
        var vm = new WizardViewModel(FirmwareCatalog.Load(typeof(FirmwareCatalog).Assembly), italian, fromInstaller);
        var window = new MainWindow { DataContext = vm };
        vm.CloseRequested += _ => window.CloseConfirmed();
        window.Closed += (_, _) => ExitCode = vm.ExitCode;
        desktop.MainWindow = window;
    }
}
