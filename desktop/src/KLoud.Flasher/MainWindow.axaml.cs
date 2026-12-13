using Avalonia.Controls;
using KLoud.Flasher.Core.Wizard;

namespace KLoud.Flasher;

public partial class MainWindow : Window
{
    private bool _closeConfirmed;

    public MainWindow()
    {
        InitializeComponent();
        Icon = new WindowIcon(IconRenderer.Render());
        Closing += OnClosing;
    }

    /// <summary>Chiusura decisa dal view model (Interrompi confermato o Chiudi alla fine).</summary>
    public void CloseConfirmed()
    {
        _closeConfirmed = true;
        Close();
    }

    // La X della finestra equivale a "Interrompi": a metà procedura chiede conferma.
    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_closeConfirmed || DataContext is not WizardViewModel vm) return;
        if (!vm.RequestClose()) e.Cancel = true;
    }
}
