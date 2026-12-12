using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using KLoud.Core.Localization;
using ImageSource = System.Windows.Media.ImageSource;
using Forms = System.Windows.Forms;

namespace KLoud.App;

/// <summary>Icona nell'area di notifica con menu Apri / Riconnetti / Esci.</summary>
public sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;

    public TrayIcon()
    {
        AppIcon = CreateIcon();

        var menu = new Forms.ContextMenuStrip();
        var open = menu.Items.Add(string.Empty, null, (_, _) => OpenRequested?.Invoke());
        var reconnect = menu.Items.Add(string.Empty, null, (_, _) => ReconnectRequested?.Invoke());
        menu.Items.Add(new Forms.ToolStripSeparator());
        var exit = menu.Items.Add(string.Empty, null, (_, _) => ExitRequested?.Invoke());
        void Localize()
        {
            open.Text = Loc.Instance["MenuOpen"];
            reconnect.Text = Loc.Instance["MenuReconnect"];
            exit.Text = Loc.Instance["MenuExit"];
        }
        Localize();
        Loc.Instance.LanguageChanged += Localize;

        _icon = new Forms.NotifyIcon
        {
            Icon = AppIcon,
            Text = "K-Loud",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) OpenRequested?.Invoke();
        };
    }

    public event Action? OpenRequested;

    public event Action? ReconnectRequested;

    public event Action? ExitRequested;

    public Icon AppIcon { get; }

    public ImageSource WindowIcon => Imaging.CreateBitmapSourceFromHIcon(
        AppIcon.Handle, System.Windows.Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());

    public void SetText(string text) => _icon.Text = text.Length > 63 ? text[..63] : text;

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        AppIcon.Dispose();
    }

    /// <summary>Disegna l'icona (4 cursori di un mixer) per non dipendere da file binari.</summary>
    private static Icon CreateIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var bg = new SolidBrush(Color.FromArgb(0x16, 0x16, 0x16));
            using var path = RoundedRect(new Rectangle(0, 0, 31, 31), 7);
            g.FillPath(bg, path);

            using var track = new Pen(Color.FromArgb(0x5A, 0x5A, 0x5A), 2);
            using var knob = new SolidBrush(Color.FromArgb(0xFF, 0x6B, 0x00));
            int[] levels = [18, 9, 14, 6];
            for (var i = 0; i < 4; i++)
            {
                var x = 7 + i * 6;
                g.DrawLine(track, x, 6, x, 26);
                g.FillRectangle(knob, x - 2, levels[i], 5, 4);
            }
        }

        var handle = bmp.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    private static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        var d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr handle);
}
