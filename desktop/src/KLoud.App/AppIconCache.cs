using System.Drawing;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using ImageSource = System.Windows.Media.ImageSource;

namespace KLoud.App;

/// <summary>Icone degli eseguibili, convertite per WPF e memorizzate per percorso.</summary>
public static class AppIconCache
{
    private const int IconSize = 48;
    private static readonly Dictionary<string, ImageSource?> Cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>null se il percorso non è noto o il file non ha icone.</summary>
    public static ImageSource? Get(string? exePath)
    {
        if (string.IsNullOrEmpty(exePath)) return null;
        if (Cache.TryGetValue(exePath, out var cached)) return cached;

        ImageSource? image = null;
        try
        {
            using var icon = Icon.ExtractIcon(exePath, 0, IconSize) ?? Icon.ExtractAssociatedIcon(exePath);
            if (icon != null)
            {
                var source = Imaging.CreateBitmapSourceFromHIcon(
                    icon.Handle, System.Windows.Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                image = source;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException
                                       or System.ComponentModel.Win32Exception or System.Runtime.InteropServices.COMException)
        {
            // Eseguibile non accessibile (es. app dello Store): si usa l'iniziale.
        }

        Cache[exePath] = image;
        return image;
    }
}
