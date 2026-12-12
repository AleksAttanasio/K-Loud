using KLoud.Core.Audio;
using KLoud.Core.Config;
using KLoud.Core.Device;
using KLoud.Core.Localization;
using KLoud.Core.Platform;
using KLoud.Core.Protocol;

namespace KLoud.Core.Mixing;

/// <summary>Stato di un canale come mostrato sul display e nell'app.</summary>
/// <param name="Volume">0..100, null se il target non è disponibile.</param>
public sealed record ChannelSnapshot(int Channel, string Name, TargetKind Kind, int? Volume, bool Muted);

/// <summary>
/// Logica del mixer: applica gli eventi del device ai volumi di Windows e
/// tiene sincronizzati nomi e volumi mostrati dai display.
/// Non è thread-safe: viene eseguita interamente sul thread di <see cref="MixerHost"/>.
/// </summary>
public sealed class Mixer : IDisposable
{
    private readonly IAudioBackend _audio;
    private readonly IForegroundTracker _foreground;
    private readonly IMediaKeys _media;
    private readonly IDeviceLink _link;
    private readonly string _ownProcess;
    private readonly ChannelRuntime[] _channels;
    private AppConfig _config;
    private string? _activeProcess;

    private sealed class ChannelRuntime
    {
        public bool Synced;
        public string? SentName;
        public int? SentVolume;
        public bool SentMuted;
        public DateTime LastTurn = DateTime.MinValue;
        public ChannelSnapshot? Last;
    }

    public Mixer(IAudioBackend audio, IForegroundTracker foreground, IMediaKeys media, IDeviceLink link,
        AppConfig config, string ownProcessName)
    {
        _audio = audio;
        _foreground = foreground;
        _media = media;
        _link = link;
        _config = config;
        _ownProcess = AppConfig.NormalizeProcessName(ownProcessName);
        _channels = Enumerable.Range(0, AppConfig.ChannelCount).Select(_ => new ChannelRuntime()).ToArray();
    }

    public event Action<ChannelSnapshot>? ChannelChanged;

    public event Action<PowerMessage>? PowerChanged;

    public PowerMessage? Power { get; private set; }

    public string? ActiveProcess => _activeProcess;

    public void ApplyConfig(AppConfig config)
    {
        _config = config;
        if (_link.IsConnected) _link.Send(ProtocolWriter.Config(_config.Device));
        Tick();
    }

    /// <summary>Rinvia tutto lo stato al device (nuova connessione o HELLO).</summary>
    public void Resync()
    {
        foreach (var c in _channels) c.Synced = false;
        if (_link.IsConnected) _link.Send(ProtocolWriter.Config(_config.Device));
        Tick();
    }

    /// <summary>Aggiornamento periodico: sessioni audio, app attiva, volumi.</summary>
    public void Tick()
    {
        _audio.Refresh();
        UpdateActiveProcess();
        for (var i = 0; i < _channels.Length; i++) Publish(i);
    }

    public IReadOnlyList<AudioAppInfo> GetAudioApps() => _audio.GetAudioApps();

    public void Handle(DeviceMessage message, DateTime now)
    {
        switch (message)
        {
            case HelloMessage:
                Resync();
                break;
            case EncoderMessage e:
                OnEncoder(e, now);
                break;
            case ButtonMessage b:
                OnButton(b);
                break;
            case PowerMessage p:
                Power = p;
                PowerChanged?.Invoke(p);
                break;
        }
    }

    public void Dispose() => _audio.Dispose();

    private void OnEncoder(EncoderMessage e, DateTime now)
    {
        var target = Resolve(e.Channel);
        if (target == null || _audio.GetVolume(target) is not { } state) return;

        var rt = _channels[e.Channel];
        var since = now - rt.LastTurn;
        rt.LastTurn = now;

        _audio.SetVolume(target, VolumeMath.Apply(state.Volume, e.Delta, _config.Channels[e.Channel], since));
        Publish(e.Channel);
    }

    private void OnButton(ButtonMessage b)
    {
        if (b.LongPress)
        {
            _media.Send(_config.Channels[b.Channel].LongPress);
            return;
        }

        var target = Resolve(b.Channel);
        if (target == null || _audio.GetVolume(target) is not { } state) return;
        _audio.SetMute(target, !state.Muted);
        Publish(b.Channel);
    }

    private void UpdateActiveProcess()
    {
        // Si segue l'app in primo piano solo se produce audio: passando a una
        // finestra senza audio (es. Esplora risorse) resta l'ultima app valida.
        var fg = _foreground.GetForegroundProcessName();
        if (fg != null && fg != _ownProcess && _audio.HasSession(fg)) _activeProcess = fg;
    }

    private AudioTarget? Resolve(int channel)
    {
        var c = _config.Channels[channel];
        return c.Target switch
        {
            TargetKind.Master => AudioTarget.Master,
            TargetKind.Microphone => AudioTarget.Microphone,
            TargetKind.SystemSounds => AudioTarget.SystemSounds,
            TargetKind.ActiveApplication => _activeProcess is { } p ? AudioTarget.ForApps(p) : null,
            TargetKind.Applications => c.Applications.Count > 0
                ? new AudioTarget(TargetKind.Applications, c.Applications)
                : null,
            _ => null,
        };
    }

    private string NameFor(int channel)
    {
        var c = _config.Channels[channel];
        if (!string.IsNullOrWhiteSpace(c.Label)) return c.Label.Trim();

        return c.Target switch
        {
            TargetKind.Master => Text("DeviceMaster"),
            TargetKind.Microphone => Text("DeviceMicrophone"),
            TargetKind.SystemSounds => Text("DeviceSystem"),
            TargetKind.ActiveApplication => _activeProcess is { } p ? _audio.GetDisplayName(p) : Text("DeviceActiveApp"),
            TargetKind.Applications => c.Applications.Count switch
            {
                0 => "---",
                1 => _audio.GetDisplayName(c.Applications[0]),
                _ => _audio.GetDisplayName(c.Applications[0]) + " +" + (c.Applications.Count - 1),
            },
            _ => "---",
        };
    }

    /// <summary>Nome generico nella lingua della configurazione (non quella della UI: il mixer gira su un altro thread).</summary>
    private string Text(string key) => Strings.Get(_config.Language, key);

    private void Publish(int channel)
    {
        var target = Resolve(channel);
        var state = target == null ? null : _audio.GetVolume(target);
        var snapshot = new ChannelSnapshot(
            channel,
            NameFor(channel),
            _config.Channels[channel].Target,
            state is { } s ? VolumeMath.ToPercent(s.Volume) : null,
            state?.Muted ?? false);

        var rt = _channels[channel];
        if (snapshot != rt.Last)
        {
            rt.Last = snapshot;
            ChannelChanged?.Invoke(snapshot);
        }

        if (!_link.IsConnected)
        {
            rt.Synced = false;
            return;
        }

        var wireName = ProtocolWriter.SanitizeName(snapshot.Name);
        if (!rt.Synced || rt.SentName != wireName)
        {
            _link.Send(ProtocolWriter.Name(channel, snapshot.Name));
            rt.SentName = wireName;
        }
        if (!rt.Synced || rt.SentVolume != snapshot.Volume || rt.SentMuted != snapshot.Muted)
        {
            _link.Send(ProtocolWriter.Volume(channel, snapshot.Volume, snapshot.Muted));
            rt.SentVolume = snapshot.Volume;
            rt.SentMuted = snapshot.Muted;
        }
        rt.Synced = true;
    }
}
