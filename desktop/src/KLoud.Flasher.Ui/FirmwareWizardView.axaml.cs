using Avalonia.Controls;
using Avalonia.Input.Platform;
using KLoud.Flasher.Core.Wizard;

namespace KLoud.Flasher.Ui;

/// <summary>Vista della procedura guidata; il DataContext è un <see cref="WizardViewModel"/>.</summary>
public partial class FirmwareWizardView : UserControl
{
    private WizardViewModel? _vm;

    public FirmwareWizardView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (_vm != null) _vm.CopyRequested -= OnCopyRequested;
            _vm = DataContext as WizardViewModel;
            if (_vm != null) _vm.CopyRequested += OnCopyRequested;
        };
    }

    private async void OnCopyRequested(string text)
    {
        if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard) await clipboard.SetTextAsync(text);
    }
}
