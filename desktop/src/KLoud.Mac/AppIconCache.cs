using Avalonia.Media;
using Avalonia.Media.Imaging;
using KLoud.Platform.Mac;

namespace KLoud.App;

/// <summary>Icone delle applicazioni (dal bundle .app), memorizzate per percorso.</summary>
public static class AppIconCache
{
    private const int IconSize = 64;
    private static readonly Dictionary<string, IImage?> Cache = new(StringComparer.Ordinal);

    /// <summary>null se il percorso non è noto o il file non ha icone.</summary>
    public static IImage? Get(string? bundlePath)
    {
        if (string.IsNullOrEmpty(bundlePath)) return null;
        if (Cache.TryGetValue(bundlePath, out var cached)) return cached;

        IImage? image = null;
        try
        {
            var png = MacUi.IconPng(bundlePath, IconSize);
            if (png != null) image = new Bitmap(new MemoryStream(png));
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or DllNotFoundException)
        {
            // Icona non disponibile: la tile mostra l'iniziale.
        }
        Cache[bundlePath] = image;
        return image;
    }
}
