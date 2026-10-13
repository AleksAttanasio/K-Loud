using System.Globalization;
using System.Text;
using KLoud.Core.Config;

namespace KLoud.Core.Protocol;

/// <summary>Costruisce i comandi PC → device. I canali sono 0-based.</summary>
public static class ProtocolWriter
{
    public const int NameMaxLength = 16;

    public static string Ping() => "PING";

    public static string Name(int channel, string name) =>
        $"N{channel + 1}:{SanitizeName(name)}";

    /// <param name="volume">0..100, oppure null se il target non è disponibile.</param>
    public static string Volume(int channel, int? volume, bool muted) =>
        string.Create(CultureInfo.InvariantCulture,
            $"V{channel + 1}:{(volume is { } v ? Math.Clamp(v, 0, 100) : -1)}:{(muted ? 1 : 0)}");

    public static string Config(DeviceSettings s) =>
        string.Create(CultureInfo.InvariantCulture,
            $"C:{s.DimSeconds}:{s.OffSeconds}:{s.SleepMinutes}:{Math.Clamp(s.Contrast, 1, 255)}:{(s.EnergySaverOnUsb ? 1 : 0)}");

    /// <summary>
    /// Il display mostra solo ASCII stampabile: rimuove gli accenti
    /// ("Così" → "Cosi"), scarta gli altri caratteri e tronca a 16.
    /// </summary>
    public static string SanitizeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "---";
        var sb = new StringBuilder(NameMaxLength);
        foreach (var c in name.Normalize(NormalizationForm.FormD))
        {
            if (c is >= ' ' and <= '~') sb.Append(c);
            if (sb.Length == NameMaxLength) break;
        }
        var result = sb.ToString().Trim();
        return result.Length == 0 ? "---" : result;
    }
}
