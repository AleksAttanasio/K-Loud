using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace KLoud.Platform.Mac;

/// <summary>
/// Funzioni della libreria Swift <c>libKLoudMacNative.dylib</c> (desktop/native/KLoudMacNative),
/// distribuita accanto all'eseguibile nel bundle .app.
/// </summary>
[SupportedOSPlatform("macos")]
internal static unsafe partial class Native
{
    private const string Lib = "KLoudMacNative";

    public const int TargetOutput = 0;
    public const int TargetInput = 1;
    public const int TargetAlerts = 2;

    [LibraryImport(Lib, EntryPoint = "kl_free")]
    public static partial void Free(void* pointer);

    [LibraryImport(Lib, EntryPoint = "kl_init")]
    public static partial void Init();

    [LibraryImport(Lib, EntryPoint = "kl_audio_refresh")]
    public static partial void AudioRefresh();

    [LibraryImport(Lib, EntryPoint = "kl_audio_get")]
    public static partial int AudioGet(int target, out float volume, out int muted);

    [LibraryImport(Lib, EntryPoint = "kl_audio_set_volume")]
    public static partial void AudioSetVolume(int target, float volume);

    [LibraryImport(Lib, EntryPoint = "kl_audio_set_mute")]
    public static partial void AudioSetMute(int target, int muted);

    [LibraryImport(Lib, EntryPoint = "kl_audio_apps")]
    private static partial byte* AudioAppsRaw();

    [LibraryImport(Lib, EntryPoint = "kl_app_get", StringMarshalling = StringMarshalling.Utf8)]
    public static partial int AppGet(string name, out float volume, out int muted);

    [LibraryImport(Lib, EntryPoint = "kl_app_set_volume", StringMarshalling = StringMarshalling.Utf8)]
    public static partial void AppSetVolume(string name, float volume);

    [LibraryImport(Lib, EntryPoint = "kl_app_set_mute", StringMarshalling = StringMarshalling.Utf8)]
    public static partial void AppSetMute(string name, int muted);

    [LibraryImport(Lib, EntryPoint = "kl_frontmost_app")]
    private static partial byte* FrontmostAppRaw();

    [LibraryImport(Lib, EntryPoint = "kl_media_key")]
    public static partial void MediaKey(int key);

    [LibraryImport(Lib, EntryPoint = "kl_accessibility_trusted")]
    public static partial int AccessibilityTrusted(int prompt);

    [LibraryImport(Lib, EntryPoint = "kl_icon_png", StringMarshalling = StringMarshalling.Utf8)]
    private static partial byte* IconPngRaw(string path, int size, out int length);

    [LibraryImport(Lib, EntryPoint = "kl_set_dock_visible")]
    public static partial void SetDockVisible(int visible);

    [LibraryImport(Lib, EntryPoint = "kl_active_display_count")]
    public static partial int ActiveDisplayCount();

    [LibraryImport(Lib, EntryPoint = "kl_ble_start")]
    public static partial void BleStart(delegate* unmanaged<int, byte*, byte*, int, void> callback);

    [LibraryImport(Lib, EntryPoint = "kl_ble_state")]
    public static partial int BleState();

    [LibraryImport(Lib, EntryPoint = "kl_ble_scan")]
    public static partial void BleScan(int on);

    [LibraryImport(Lib, EntryPoint = "kl_ble_connect", StringMarshalling = StringMarshalling.Utf8)]
    public static partial void BleConnect(string id);

    [LibraryImport(Lib, EntryPoint = "kl_ble_disconnect")]
    public static partial void BleDisconnect();

    [LibraryImport(Lib, EntryPoint = "kl_ble_write")]
    public static partial void BleWrite(byte* data, int length);

    public static string AudioAppsJson() => TakeString(AudioAppsRaw()) ?? "[]";

    public static string? FrontmostApp() => TakeString(FrontmostAppRaw());

    /// <summary>Icona del file o bundle come PNG, null se non disponibile.</summary>
    public static byte[]? IconPng(string path, int size)
    {
        var data = IconPngRaw(path, size, out var length);
        if (data == null) return null;
        try
        {
            return new ReadOnlySpan<byte>(data, length).ToArray();
        }
        finally
        {
            Free(data);
        }
    }

    private static string? TakeString(byte* value)
    {
        if (value == null) return null;
        try
        {
            return Marshal.PtrToStringUTF8((IntPtr)value);
        }
        finally
        {
            Free(value);
        }
    }
}
