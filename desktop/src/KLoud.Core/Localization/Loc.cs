using System.ComponentModel;
using System.Globalization;

namespace KLoud.Core.Localization;

/// <summary>
/// Lingua corrente dell'interfaccia. Le viste si legano all'indicizzatore
/// (<c>{Binding [Chiave], Source={x:Static loc:Loc.Instance}}</c>): al cambio di lingua
/// viene notificato "Item[]" e tutti i testi si aggiornano senza riavviare l'app.
/// Va usata dal thread della UI.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    private static readonly CultureInfo EnglishCulture = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo ItalianCulture = CultureInfo.GetCultureInfo("it-IT");

    private AppLanguage _language = AppLanguage.English;

    private Loc()
    {
    }

    public static Loc Instance { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Sollevato dopo il cambio di lingua, per i testi costruiti nel codice.</summary>
    public event Action? LanguageChanged;

    public AppLanguage Language
    {
        get => _language;
        set
        {
            if (!Enum.IsDefined(value)) value = AppLanguage.English;
            if (_language == value) return;
            _language = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Culture)));
            LanguageChanged?.Invoke();
        }
    }

    /// <summary>Cultura usata per numeri e orari nei testi formattati.</summary>
    public CultureInfo Culture => _language == AppLanguage.Italian ? ItalianCulture : EnglishCulture;

    public string this[string key] => Strings.Get(_language, key);

    public string Format(string key, params object?[] args) => string.Format(Culture, this[key], args);
}
