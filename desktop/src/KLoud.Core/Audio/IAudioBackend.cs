using KLoud.Core.Config;

namespace KLoud.Core.Audio;

/// <summary>Target audio già risolto (l'app attiva diventa un'applicazione specifica).</summary>
public sealed record AudioTarget(TargetKind Kind, IReadOnlyList<string> ProcessNames)
{
    public static AudioTarget Master { get; } = new(TargetKind.Master, []);
    public static AudioTarget Microphone { get; } = new(TargetKind.Microphone, []);
    public static AudioTarget SystemSounds { get; } = new(TargetKind.SystemSounds, []);

    public static AudioTarget ForApps(params string[] processNames) =>
        new(TargetKind.Applications, processNames);
}

/// <param name="Volume">0..1</param>
public readonly record struct VolumeState(float Volume, bool Muted);

/// <param name="ExecutablePath">Percorso dell'eseguibile (per l'icona); null se non leggibile.</param>
public sealed record AudioAppInfo(string ProcessName, string DisplayName, string? ExecutablePath = null);

/// <summary>
/// Accesso al mixer di Windows. Le implementazioni non sono thread-safe:
/// vanno usate sempre dallo stesso thread (vedi MixerHost).
/// </summary>
public interface IAudioBackend : IDisposable
{
    /// <summary>Rilegge dispositivi e sessioni audio.</summary>
    void Refresh();

    /// <summary>null se il target non è disponibile (es. app non in esecuzione).</summary>
    VolumeState? GetVolume(AudioTarget target);

    void SetVolume(AudioTarget target, float volume);

    void SetMute(AudioTarget target, bool muted);

    bool HasSession(string processName);

    string GetDisplayName(string processName);

    /// <summary>Applicazioni che hanno attualmente una sessione audio.</summary>
    IReadOnlyList<AudioAppInfo> GetAudioApps();
}
