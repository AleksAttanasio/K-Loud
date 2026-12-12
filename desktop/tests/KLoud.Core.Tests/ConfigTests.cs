using KLoud.Core.Config;
using KLoud.Core.Localization;

namespace KLoud.Core.Tests;

public sealed class ConfigTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "kloud-tests-" + Guid.NewGuid().ToString("N"));

    private string ConfigPath => Path.Combine(_dir, "config.json");

    [Fact]
    public void Missing_file_gives_defaults()
    {
        var config = ConfigStore.Load(ConfigPath);
        Assert.Equal(AppConfig.ChannelCount, config.Channels.Count);
        Assert.Equal(TargetKind.Master, config.Channels[0].Target);
        Assert.Equal(AppConfig.AutoPort, config.PortName);
        Assert.Equal(DeviceTransport.Serial, config.Transport);
    }

    [Fact]
    public void Round_trips_language_and_old_files_default_to_english()
    {
        ConfigStore.Save(new AppConfig { Language = AppLanguage.Italian }, ConfigPath);
        Assert.Contains("\"Italian\"", File.ReadAllText(ConfigPath));
        Assert.Equal(AppLanguage.Italian, ConfigStore.Load(ConfigPath).Language);

        File.WriteAllText(ConfigPath, """{ "PortName": "COM5" }""");
        Assert.Equal(AppLanguage.English, ConfigStore.Load(ConfigPath).Language);
    }

    [Fact]
    public void Old_configuration_without_transport_stays_serial()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(ConfigPath, """{ "PortName": "COM5", "LastWorkingPort": "COM5" }""");

        var config = ConfigStore.Load(ConfigPath);

        Assert.Equal(DeviceTransport.Serial, config.Transport);
        Assert.Equal("COM5", config.PortName);
        Assert.Null(config.LastBleAddress);
    }

    [Fact]
    public void Round_trips_ble_transport()
    {
        var config = new AppConfig { Transport = DeviceTransport.Ble, LastBleAddress = "24:6F:28:AB:CD:EF" };

        ConfigStore.Save(config, ConfigPath);
        var json = File.ReadAllText(ConfigPath);
        var loaded = ConfigStore.Load(ConfigPath);

        Assert.Contains("\"Ble\"", json);
        Assert.Equal(DeviceTransport.Ble, loaded.Transport);
        Assert.Equal("24:6F:28:AB:CD:EF", loaded.LastBleAddress);
    }

    [Fact]
    public void Round_trips_configuration()
    {
        var config = new AppConfig { PortName = "COM7", StartWithWindows = true };
        config.Channels[2] = new ChannelConfig
        {
            Target = TargetKind.Applications,
            Applications = ["spotify", "vlc"],
            Label = "Musica",
            StepPercent = 5,
            Invert = true,
            LongPress = LongPressAction.MediaNextTrack,
        };
        config.Device.SleepMinutes = 30;

        ConfigStore.Save(config, ConfigPath);
        var loaded = ConfigStore.Load(ConfigPath);

        Assert.Equal("COM7", loaded.PortName);
        Assert.True(loaded.StartWithWindows);
        Assert.Equal(30, loaded.Device.SleepMinutes);
        var ch = loaded.Channels[2];
        Assert.Equal(TargetKind.Applications, ch.Target);
        Assert.Equal(["spotify", "vlc"], ch.Applications);
        Assert.Equal("Musica", ch.Label);
        Assert.Equal(5, ch.StepPercent);
        Assert.True(ch.Invert);
        Assert.Equal(LongPressAction.MediaNextTrack, ch.LongPress);
    }

    [Fact]
    public void Corrupt_file_is_backed_up_and_defaults_are_used()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(ConfigPath, "{ not json");

        var config = ConfigStore.Load(ConfigPath);

        Assert.Equal(AppConfig.ChannelCount, config.Channels.Count);
        Assert.True(File.Exists(ConfigPath + ".bak"));
    }

    [Fact]
    public void Normalize_fixes_channels_and_ranges()
    {
        var config = new AppConfig
        {
            Channels = [new ChannelConfig { StepPercent = 50, Applications = ["Spotify.exe", "spotify", " "] }],
            Device = new DeviceSettings { Contrast = 0, DimSeconds = -5 },
        };

        config.Normalize();

        Assert.Equal(AppConfig.ChannelCount, config.Channels.Count);
        Assert.Equal(10, config.Channels[0].StepPercent);
        Assert.Equal(["spotify"], config.Channels[0].Applications);
        Assert.Equal(1, config.Device.Contrast);
        Assert.Equal(0, config.Device.DimSeconds);
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }
}
