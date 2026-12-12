using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security;
using KLoud.Core.Config;
using KLoud.Core.Platform;

namespace KLoud.Platform.Mac;

/// <summary>App in primo piano (NSWorkspace), con la stessa chiave dei processi audio.</summary>
[SupportedOSPlatform("macos")]
public sealed class MacForegroundTracker : IForegroundTracker
{
    public string? GetForegroundProcessName()
    {
        var key = Native.FrontmostApp();
        return string.IsNullOrEmpty(key) ? null : AppConfig.NormalizeProcessName(key);
    }
}

/// <summary>Tasti multimediali come eventi di sistema; serve il permesso Accessibilità.</summary>
[SupportedOSPlatform("macos")]
public sealed class MacMediaKeys : IMediaKeys
{
    private const int KeyPlay = 16;
    private const int KeyNext = 17;
    private const int KeyPrevious = 18;

    private bool _prompted;

    public void Send(LongPressAction action)
    {
        int? key = action switch
        {
            LongPressAction.MediaPlayPause => KeyPlay,
            LongPressAction.MediaNextTrack => KeyNext,
            LongPressAction.MediaPreviousTrack => KeyPrevious,
            _ => null,
        };
        if (key is not { } k) return;

        if (Native.AccessibilityTrusted(0) == 0)
        {
            // La prima volta macOS mostra la richiesta del permesso; senza, l'evento viene ignorato.
            if (!_prompted) Native.AccessibilityTrusted(1);
            _prompted = true;
        }
        Native.MediaKey(k);
    }
}

/// <summary>
/// Avvio automatico al login con un LaunchAgent dell'utente
/// (~/Library/LaunchAgents/com.kloud.app.plist): non richiede privilegi né firma Developer.
/// </summary>
[SupportedOSPlatform("macos")]
public static class MacAutoStart
{
    public const string Label = "com.kloud.app";

    public static string PlistPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents", Label + ".plist");

    public static bool IsEnabled() => File.Exists(PlistPath);

    public static void SetEnabled(bool enabled, string executablePath)
    {
        if (enabled)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PlistPath)!);
            File.WriteAllText(PlistPath, $"""
                <?xml version="1.0" encoding="UTF-8"?>
                <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
                <plist version="1.0">
                <dict>
                    <key>Label</key>
                    <string>{Label}</string>
                    <key>ProgramArguments</key>
                    <array>
                        <string>{SecurityElement.Escape(executablePath)}</string>
                        <string>{StartupArguments.Minimized}</string>
                    </array>
                    <key>RunAtLoad</key>
                    <true/>
                    <key>ProcessType</key>
                    <string>Interactive</string>
                </dict>
                </plist>
                """);
        }
        else if (File.Exists(PlistPath))
        {
            File.Delete(PlistPath);
        }
    }

    /// <summary>Applica la configurazione solo se diversa dallo stato attuale.</summary>
    public static void Sync(bool enabled, string executablePath)
    {
        try
        {
            if (enabled) SetEnabled(true, executablePath); // aggiorna anche il percorso se l'app è stata spostata
            else if (IsEnabled()) SetEnabled(false, executablePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine($"K-Loud: LaunchAgent: {ex.Message}");
        }
    }
}

/// <summary>Funzioni AppKit per l'interfaccia (thread principale).</summary>
[SupportedOSPlatform("macos")]
public static class MacUi
{
    /// <summary>Da chiamare all'avvio sul thread principale.</summary>
    public static void Initialize() => Native.Init();

    public static void SetDockVisible(bool visible) => Native.SetDockVisible(visible ? 1 : 0);

    public static byte[]? IconPng(string path, int size) => Native.IconPng(path, size);

    /// <summary>Attende che ci sia almeno un display attivo (schermo acceso).</summary>
    public static void WaitForActiveDisplay()
    {
        while (Native.ActiveDisplayCount() == 0) Thread.Sleep(TimeSpan.FromSeconds(2));
    }
}
