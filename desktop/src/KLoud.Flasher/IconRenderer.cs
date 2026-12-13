using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace KLoud.Flasher;

/// <summary>Icona della finestra: il logo K-Loud (4 cursori di un mixer), come l'app.</summary>
public static class IconRenderer
{
    public static Bitmap Render()
    {
        const double scale = 2;
        var bitmap = new RenderTargetBitmap(new PixelSize(64, 64), new Vector(96 * scale, 96 * scale));
        using (var dc = bitmap.CreateDrawingContext())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x16, 0x16, 0x16)), null, new Rect(0, 0, 31, 31), 7, 7);
            var track = new Pen(new SolidColorBrush(Color.FromRgb(0x5A, 0x5A, 0x5A)), 2);
            var knob = new SolidColorBrush(Color.FromRgb(0xFF, 0x6B, 0x00));
            int[] levels = [18, 9, 14, 6];
            for (var i = 0; i < 4; i++)
            {
                var x = 7 + i * 6;
                dc.DrawLine(track, new Point(x, 6), new Point(x, 26));
                dc.DrawRectangle(knob, null, new Rect(x - 2, levels[i], 5, 4));
            }
        }
        return bitmap;
    }
}
