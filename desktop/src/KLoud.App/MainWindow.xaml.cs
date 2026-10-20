using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace KLoud.App;

public partial class MainWindow : Window
{
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaCaptionColor = 35;
    private const int CaptionColor = 0x161616; // COLORREF (0x00BBGGRR) = #161616

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ApplyDarkTitleBar();
        // Fuori dalle destinazioni del drag & drop il rilascio non è consentito.
        Root.DragOver += (_, e) =>
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
        };
    }

    /// <summary>Barra del titolo scura (Windows 10 20H1+; il colore personalizzato solo su Windows 11).</summary>
    private void ApplyDarkTitleBar()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var on = 1;
        DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref on, sizeof(int));
        var color = CaptionColor;
        DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref color, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
