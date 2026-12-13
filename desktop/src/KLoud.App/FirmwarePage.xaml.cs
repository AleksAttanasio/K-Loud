using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using KLoud.Flasher.Core.Wizard;

namespace KLoud.App;

/// <summary>Scheda Firmware; il DataContext è un <see cref="WizardViewModel"/> in modalità integrata.</summary>
public partial class FirmwarePage : UserControl
{
    private WizardViewModel? _vm;

    public FirmwarePage()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (_vm != null) _vm.CopyRequested -= OnCopyRequested;
            _vm = DataContext as WizardViewModel;
            if (_vm != null) _vm.CopyRequested += OnCopyRequested;
        };
    }

    private static void OnCopyRequested(string text)
    {
        try
        {
            Clipboard.SetText(text);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // Appunti occupati da un'altra app: il log resta visibile nella casella.
        }
    }
}

/// <summary>Colore del cerchio di un passo: arancione il corrente, arancione tenue i superati.</summary>
public sealed class StepBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not int step || !int.TryParse(parameter?.ToString(), out var index)) return Brushes.Transparent;
        var key = step == index ? "Accent" : step > index ? "AccentSoft" : "SurfaceBg";
        return Application.Current.TryFindResource(key) as Brush ?? Brushes.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
