using KLoud.Core.Audio;
using KLoud.Core.Config;
using KLoud.Core.Device;
using KLoud.Core.Mixing;
using KLoud.Core.Platform;
using KLoud.Core.Protocol;

namespace KLoud.Core.Tests;

public class MixerTests
{
    private readonly FakeAudio _audio = new();
    private readonly FakeForeground _foreground = new();
    private readonly FakeMediaKeys _media = new();
    private readonly FakeLink _link = new();
    private readonly AppConfig _config = new();

    private Mixer CreateMixer()
    {
        _config.Normalize();
        foreach (var c in _config.Channels) c.Acceleration = false;
        return new Mixer(_audio, _foreground, _media, _link, _config, "K-Loud");
    }

    [Fact]
    public void Generic_names_follow_the_configured_language()
    {
        _config.Channels[0].Target = TargetKind.Microphone;
        _config.Language = KLoud.Core.Localization.AppLanguage.Italian;
        var mixer = CreateMixer();

        mixer.Handle(new HelloMessage("1.0.0"), DateTime.UtcNow);
        Assert.Contains("N1:Microfono", _link.Sent);

        _link.Sent.Clear();
        var english = _config.Clone();
        english.Language = KLoud.Core.Localization.AppLanguage.English;
        mixer.ApplyConfig(english);
        mixer.Handle(new HelloMessage("1.0.0"), DateTime.UtcNow);
        Assert.Contains("N1:Microphone", _link.Sent);
    }

    [Fact]
    public void Hello_resends_config_names_and_volumes()
    {
        _audio.Master = new VolumeState(0.4f, false);
        var mixer = CreateMixer();

        mixer.Handle(new HelloMessage("1.0.0"), DateTime.UtcNow);

        Assert.Equal("C:15:60:10:200:0", _link.Sent[0]);
        Assert.Contains("N1:Master", _link.Sent);
        Assert.Contains("V1:40:0", _link.Sent);
        Assert.Contains("N3:Spotify", _link.Sent);
        Assert.Contains("V3:-1:0", _link.Sent); // spotify non in esecuzione
    }

    [Fact]
    public void Tick_sends_only_changes()
    {
        _audio.Master = new VolumeState(0.4f, false);
        var mixer = CreateMixer();
        mixer.Resync();
        _link.Sent.Clear();

        mixer.Tick();
        Assert.Empty(_link.Sent);

        _audio.Master = new VolumeState(0.5f, false);
        mixer.Tick();
        Assert.Equal(["V1:50:0"], _link.Sent);
    }

    [Fact]
    public void Encoder_changes_volume_and_confirms_to_device()
    {
        _audio.Master = new VolumeState(0.4f, false);
        var mixer = CreateMixer();
        mixer.Resync();
        _link.Sent.Clear();

        mixer.Handle(new EncoderMessage(0, 3), DateTime.UtcNow);

        Assert.Equal(0.46f, _audio.Master!.Value.Volume, 3);
        Assert.Equal(["V1:46:0"], _link.Sent);
    }

    [Fact]
    public void Short_press_toggles_mute_and_long_press_sends_media_key()
    {
        _audio.Master = new VolumeState(0.4f, false);
        var mixer = CreateMixer();

        mixer.Handle(new ButtonMessage(0, false), DateTime.UtcNow);
        Assert.True(_audio.Master!.Value.Muted);

        mixer.Handle(new ButtonMessage(0, true), DateTime.UtcNow);
        Assert.Equal([LongPressAction.MediaPlayPause], _media.Sent);
    }

    [Fact]
    public void Active_application_follows_foreground_app_with_audio()
    {
        _audio.Apps["chrome"] = new VolumeState(0.3f, false);
        _audio.Apps["spotify"] = new VolumeState(0.7f, false);
        var snapshots = new List<ChannelSnapshot>();
        var mixer = CreateMixer();
        mixer.ChannelChanged += snapshots.Add;

        _foreground.Current = "chrome";
        mixer.Tick();
        Assert.Equal("chrome", mixer.ActiveProcess);

        // Finestra senza audio (Esplora risorse) o K-Loud stesso: resta l'ultima app valida.
        _foreground.Current = "explorer";
        mixer.Tick();
        _foreground.Current = "k-loud";
        mixer.Tick();
        Assert.Equal("chrome", mixer.ActiveProcess);

        _foreground.Current = "spotify";
        mixer.Tick();
        Assert.Equal("spotify", mixer.ActiveProcess);
        var last = snapshots.Last(s => s.Channel == 1);
        Assert.Equal("Spotify", last.Name);
        Assert.Equal(70, last.Volume);
    }

    [Fact]
    public void Applications_group_sets_all_matching_apps()
    {
        _audio.Apps["spotify"] = new VolumeState(0.5f, false);
        _audio.Apps["vlc"] = new VolumeState(0.5f, false);
        _config.Channels[2].Applications = ["spotify", "vlc"];
        var mixer = CreateMixer();
        mixer.Tick();

        mixer.Handle(new EncoderMessage(2, -5), DateTime.UtcNow);

        Assert.Equal(0.4f, _audio.Apps["spotify"].Volume, 3);
        Assert.Equal(0.4f, _audio.Apps["vlc"].Volume, 3);
    }

    [Fact]
    public void Nothing_is_sent_while_disconnected()
    {
        _link.IsConnected = false;
        var mixer = CreateMixer();
        mixer.Tick();
        mixer.Handle(new EncoderMessage(0, 1), DateTime.UtcNow);
        Assert.Empty(_link.Sent);
    }

    private sealed class FakeAudio : IAudioBackend
    {
        public VolumeState? Master { get; set; } = new VolumeState(0.5f, false);

        public Dictionary<string, VolumeState> Apps { get; } = new(StringComparer.OrdinalIgnoreCase);

        public void Refresh()
        {
        }

        public VolumeState? GetVolume(AudioTarget target) => target.Kind switch
        {
            TargetKind.Master => Master,
            TargetKind.Applications => target.ProcessNames
                .Where(Apps.ContainsKey).Select(n => (VolumeState?)Apps[n]).FirstOrDefault(),
            _ => null,
        };

        public void SetVolume(AudioTarget target, float volume) =>
            Update(target, s => s with { Volume = volume });

        public void SetMute(AudioTarget target, bool muted) =>
            Update(target, s => s with { Muted = muted });

        public bool HasSession(string processName) => Apps.ContainsKey(processName);

        public string GetDisplayName(string processName) =>
            char.ToUpperInvariant(processName[0]) + processName[1..];

        public IReadOnlyList<AudioAppInfo> GetAudioApps() =>
            Apps.Keys.Select(k => new AudioAppInfo(k, GetDisplayName(k))).ToList();

        public void Dispose()
        {
        }

        private void Update(AudioTarget target, Func<VolumeState, VolumeState> f)
        {
            if (target.Kind == TargetKind.Master && Master is { } m) Master = f(m);
            foreach (var n in target.ProcessNames.Where(Apps.ContainsKey).ToList()) Apps[n] = f(Apps[n]);
        }
    }

    private sealed class FakeForeground : IForegroundTracker
    {
        public string? Current { get; set; }

        public string? GetForegroundProcessName() => Current;
    }

    private sealed class FakeMediaKeys : IMediaKeys
    {
        public List<LongPressAction> Sent { get; } = [];

        public void Send(LongPressAction action) => Sent.Add(action);
    }

    private sealed class FakeLink : IDeviceLink
    {
        public bool IsConnected { get; set; } = true;

        public List<string> Sent { get; } = [];

        public void Send(string line)
        {
            if (IsConnected) Sent.Add(line);
        }
    }
}
