using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace KLoud.App;

/// <summary>true se il valore (pagina selezionata) è uguale al parametro: per IsVisible.</summary>
public sealed class PageEqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.Equals(System.Convert.ToString(value, culture), parameter as string, StringComparison.Ordinal);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Pagina selezionata (int) ↔ IsChecked di un pulsante di navigazione; il parametro è l'indice.</summary>
public sealed class PageToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int page && page == int.Parse((string)parameter!, CultureInfo.InvariantCulture);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? int.Parse((string)parameter!, CultureInfo.InvariantCulture) : BindingOperations.DoNothing;
}
