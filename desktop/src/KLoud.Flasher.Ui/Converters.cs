using System.Globalization;
using Avalonia.Data.Converters;

namespace KLoud.Flasher.Ui;

/// <summary>Indicatore dei passi: true se l'indice corrente è uguale al parametro.</summary>
public sealed class StepActiveConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int step && int.TryParse(parameter?.ToString(), out var index) && step == index;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Indicatore dei passi: true se il passo del parametro è già stato superato.</summary>
public sealed class StepPastConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int step && int.TryParse(parameter?.ToString(), out var index) && step > index;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
