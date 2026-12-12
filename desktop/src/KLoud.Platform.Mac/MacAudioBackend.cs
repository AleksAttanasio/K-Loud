using System.Globalization;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Serialization;
using KLoud.Core.Audio;
using KLoud.Core.Config;

namespace KLoud.Platform.Mac;

/// <summary>
/// Backend audio macOS: volume dell'uscita e dell'ingresso predefiniti, volume degli
/// avvisi come "suoni di sistema" e volume per applicazione tramite i process tap
/// di Core Audio (macOS 14.2+). I nomi processo sono gli eseguibili dei bundle .app
/// in minuscolo, così configurazione e <see cref="KLoud.Core.Mixing.Mixer"/> restano quelli di Windows.
/// </summary>
[SupportedOSPlatform("macos")]
public sealed class MacAudioBackend : IAudioBackend
{
    private Dictionary<string, AppEntry> _apps = new(StringComparer.OrdinalIgnoreCase);

    private sealed record AppEntry(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("display")] string Display,
        [property: JsonPropertyName("path")] string Path,
        [property: JsonPropertyName("running")] bool Running);

    public void Refresh()
    {
        Native.AudioRefresh();
        try
        {
            var entries = JsonSerializer.Deserialize<List<AppEntry>>(Native.AudioAppsJson()) ?? [];
            _apps = entries
                .Where(e => !string.IsNullOrEmpty(e.Name))
                .GroupBy(e => AppConfig.NormalizeProcessName(e.Name))
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        }
        catch (JsonException)
        {
            _apps.Clear();
        }
    }

    public VolumeState? GetVolume(AudioTarget target)
    {
        switch (target.Kind)
        {
            case TargetKind.Master:
                return Device(Native.TargetOutput);
            case TargetKind.Microphone:
                return Device(Native.TargetInput);
            case TargetKind.SystemSounds:
                return Device(Native.TargetAlerts);
            default:
                foreach (var name in Matching(target))
                {
                    if (Native.AppGet(name, out var v, out var m) != 0) return new VolumeState(v, m != 0);
                }
                return null;
        }
    }

    public void SetVolume(AudioTarget target, float volume)
    {
        volume = Math.Clamp(volume, 0f, 1f);
        switch (target.Kind)
        {
            case TargetKind.Master:
                Native.AudioSetVolume(Native.TargetOutput, volume);
                break;
            case TargetKind.Microphone:
                Native.AudioSetVolume(Native.TargetInput, volume);
                break;
            case TargetKind.SystemSounds:
                Native.AudioSetVolume(Native.TargetAlerts, volume);
                break;
            default:
                // Come su Windows: con più app il volume va a tutte.
                foreach (var name in Matching(target)) Native.AppSetVolume(name, volume);
                break;
        }
    }

    public void SetMute(AudioTarget target, bool muted)
    {
        var m = muted ? 1 : 0;
        switch (target.Kind)
        {
            case TargetKind.Master:
                Native.AudioSetMute(Native.TargetOutput, m);
                break;
            case TargetKind.Microphone:
                Native.AudioSetMute(Native.TargetInput, m);
                break;
            case TargetKind.SystemSounds:
                Native.AudioSetMute(Native.TargetAlerts, m);
                break;
            default:
                foreach (var name in Matching(target)) Native.AppSetMute(name, m);
                break;
        }
    }

    public bool HasSession(string processName) => _apps.ContainsKey(processName);

    public string GetDisplayName(string processName) =>
        _apps.TryGetValue(processName, out var app) && !string.IsNullOrWhiteSpace(app.Display)
            ? app.Display
            : Prettify(processName);

    public IReadOnlyList<AudioAppInfo> GetAudioApps() =>
        _apps.Values
            .Select(a => new AudioAppInfo(AppConfig.NormalizeProcessName(a.Name), a.Display,
                string.IsNullOrEmpty(a.Path) ? null : a.Path))
            .OrderBy(a => a.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    public void Dispose()
    {
    }

    private IEnumerable<string> Matching(AudioTarget target) =>
        target.Kind == TargetKind.Applications
            ? target.ProcessNames.Where(_apps.ContainsKey)
            : [];

    private static VolumeState? Device(int target) =>
        Native.AudioGet(target, out var volume, out var muted) != 0 ? new VolumeState(volume, muted != 0) : null;

    private static string Prettify(string processName) =>
        processName.Length == 0
            ? processName
            : char.ToUpper(processName[0], CultureInfo.CurrentCulture) + processName[1..];
}
