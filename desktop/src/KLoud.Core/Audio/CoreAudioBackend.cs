using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using KLoud.Core.Config;
using KLoud.Core.Platform;
using NAudio.CoreAudioApi;

namespace KLoud.Core.Audio;

/// <summary>
/// Backend basato sulle Core Audio API di Windows (via NAudio): volume master,
/// microfono e volume delle singole sessioni audio delle applicazioni.
/// Va creato e usato su un thread MTA (vedi MixerHost).
/// </summary>
public sealed class CoreAudioBackend : IAudioBackend
{
    private readonly MMDeviceEnumerator _enumerator = new();
    private readonly Dictionary<uint, string> _processNames = [];
    private readonly Dictionary<string, string> _displayNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _imagePaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<MMDevice> _devices = [];
    private readonly List<Session> _sessions = [];
    private MMDevice? _render;
    private MMDevice? _capture;

    private sealed record Session(AudioSessionControl Control, uint ProcessId, string ProcessName, bool IsSystem);

    public void Refresh()
    {
        ReleaseSnapshot();

        _render = TryGetDefault(DataFlow.Render);
        _capture = TryGetDefault(DataFlow.Capture);

        var livePids = new HashSet<uint>();
        try
        {
            // Sessioni di tutti i dispositivi di uscita attivi: un'app può
            // suonare su un dispositivo diverso da quello predefinito.
            foreach (var device in _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                _devices.Add(device);
                var manager = device.AudioSessionManager;
                manager.RefreshSessions();
                var sessions = manager.Sessions;
                for (var i = 0; i < sessions.Count; i++)
                {
                    var control = sessions[i];
                    if (control.State == NAudio.CoreAudioApi.Interfaces.AudioSessionState.AudioSessionStateExpired)
                    {
                        control.Dispose();
                        continue;
                    }
                    var pid = control.GetProcessID;
                    var isSystem = control.IsSystemSoundsSession;
                    var name = isSystem ? string.Empty : GetProcessName(pid);
                    livePids.Add(pid);
                    _sessions.Add(new Session(control, pid, name, isSystem));
                }
            }
        }
        catch (COMException ex)
        {
            Debug.WriteLine($"K-Loud: session enumeration failed: {ex.Message}");
        }

        // Dimentica i PID terminati (possono essere riutilizzati da altri processi).
        foreach (var pid in _processNames.Keys.Where(p => !livePids.Contains(p)).ToList())
        {
            _processNames.Remove(pid);
        }
    }

    public VolumeState? GetVolume(AudioTarget target)
    {
        try
        {
            switch (target.Kind)
            {
                case TargetKind.Master:
                    return Endpoint(_render);
                case TargetKind.Microphone:
                    return Endpoint(_capture);
                default:
                    var s = Matching(target).FirstOrDefault();
                    if (s == null) return null;
                    var v = s.Control.SimpleAudioVolume;
                    return new VolumeState(v.Volume, v.Mute);
            }
        }
        catch (COMException)
        {
            return null;
        }
    }

    public void SetVolume(AudioTarget target, float volume)
    {
        volume = Math.Clamp(volume, 0f, 1f);
        Apply(target,
            ep => ep.MasterVolumeLevelScalar = volume,
            sv => sv.Volume = volume);
    }

    public void SetMute(AudioTarget target, bool muted) =>
        Apply(target, ep => ep.Mute = muted, sv => sv.Mute = muted);

    public bool HasSession(string processName) =>
        _sessions.Any(s => !s.IsSystem && string.Equals(s.ProcessName, processName, StringComparison.OrdinalIgnoreCase));

    public string GetDisplayName(string processName)
    {
        if (_displayNames.TryGetValue(processName, out var cached)) return cached;

        string? description = null;
        var session = _sessions.FirstOrDefault(s =>
            string.Equals(s.ProcessName, processName, StringComparison.OrdinalIgnoreCase));
        if (session != null)
        {
            try
            {
                using var p = Process.GetProcessById((int)session.ProcessId);
                description = p.MainModule?.FileVersionInfo.FileDescription;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // Processo terminato o elevato: si usa il nome del processo.
            }
        }

        var display = string.IsNullOrWhiteSpace(description) ? Prettify(processName) : description.Trim();
        // Memorizza solo se ricavato dal processo: altrimenti riprova al prossimo avvio dell'app.
        if (session != null) _displayNames[processName] = display;
        return display;
    }

    public IReadOnlyList<AudioAppInfo> GetAudioApps() =>
        _sessions
            .Where(s => !s.IsSystem && s.ProcessName.Length > 0)
            .Select(s => s.ProcessName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(n => new AudioAppInfo(n, GetDisplayName(n), GetImagePath(n)))
            .OrderBy(a => a.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    public void Dispose()
    {
        ReleaseSnapshot();
        _enumerator.Dispose();
    }

    private void Apply(AudioTarget target, Action<AudioEndpointVolume> endpoint, Action<SimpleAudioVolume> session)
    {
        try
        {
            switch (target.Kind)
            {
                case TargetKind.Master:
                    if (_render != null) endpoint(_render.AudioEndpointVolume);
                    break;
                case TargetKind.Microphone:
                    if (_capture != null) endpoint(_capture.AudioEndpointVolume);
                    break;
                default:
                    // Un'app (es. browser) può avere più sessioni: si applica a tutte.
                    foreach (var s in Matching(target)) session(s.Control.SimpleAudioVolume);
                    break;
            }
        }
        catch (COMException ex)
        {
            Debug.WriteLine($"K-Loud: volume change failed: {ex.Message}");
        }
    }

    private IEnumerable<Session> Matching(AudioTarget target) => target.Kind switch
    {
        TargetKind.SystemSounds => _sessions.Where(s => s.IsSystem),
        TargetKind.Applications => _sessions.Where(s => !s.IsSystem &&
            target.ProcessNames.Contains(s.ProcessName, StringComparer.OrdinalIgnoreCase)),
        _ => [],
    };

    private static VolumeState? Endpoint(MMDevice? device) =>
        device == null
            ? null
            : new VolumeState(device.AudioEndpointVolume.MasterVolumeLevelScalar, device.AudioEndpointVolume.Mute);

    private MMDevice? TryGetDefault(DataFlow flow)
    {
        try
        {
            return _enumerator.HasDefaultAudioEndpoint(flow, Role.Multimedia)
                ? _enumerator.GetDefaultAudioEndpoint(flow, Role.Multimedia)
                : null;
        }
        catch (COMException)
        {
            return null;
        }
    }

    private string GetProcessName(uint pid)
    {
        if (_processNames.TryGetValue(pid, out var name)) return name;
        try
        {
            using var p = Process.GetProcessById((int)pid);
            name = AppConfig.NormalizeProcessName(p.ProcessName);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            name = string.Empty;
        }
        _processNames[pid] = name;
        return name;
    }

    private string? GetImagePath(string processName)
    {
        if (_imagePaths.TryGetValue(processName, out var cached)) return cached;
        var session = _sessions.FirstOrDefault(s =>
            string.Equals(s.ProcessName, processName, StringComparison.OrdinalIgnoreCase));
        var path = session == null ? null : NativeMethods.GetProcessImagePath(session.ProcessId);
        if (path != null) _imagePaths[processName] = path;
        return path;
    }

    private static string Prettify(string processName) =>
        processName.Length == 0
            ? processName
            : char.ToUpper(processName[0], CultureInfo.CurrentCulture) + processName[1..];

    private void ReleaseSnapshot()
    {
        foreach (var s in _sessions) s.Control.Dispose();
        _sessions.Clear();
        foreach (var d in _devices) d.Dispose();
        _devices.Clear();
        _render?.Dispose();
        _capture?.Dispose();
        _render = _capture = null;
    }
}
