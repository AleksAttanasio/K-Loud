using KLoud.Core.Config;
using KLoud.Core.Protocol;

namespace KLoud.Core.Tests;

public class ProtocolTests
{
    [Theory]
    [InlineData("E1:3", 0, 3)]
    [InlineData("E4:-2", 3, -2)]
    [InlineData("E2:+5\r", 1, 5)]
    public void Parses_encoder_messages(string line, int channel, int delta)
    {
        var msg = Assert.IsType<EncoderMessage>(ProtocolParser.Parse(line));
        Assert.Equal(channel, msg.Channel);
        Assert.Equal(delta, msg.Delta);
    }

    [Theory]
    [InlineData("B1:S", 0, false)]
    [InlineData("B3:L", 2, true)]
    public void Parses_button_messages(string line, int channel, bool longPress)
    {
        var msg = Assert.IsType<ButtonMessage>(ProtocolParser.Parse(line));
        Assert.Equal(channel, msg.Channel);
        Assert.Equal(longPress, msg.LongPress);
    }

    [Fact]
    public void Parses_power_hello_and_pong()
    {
        Assert.Equal(new PowerMessage(3912, false, 71), ProtocolParser.Parse("P:3912:0:71"));
        Assert.Equal(new HelloMessage("1.0.0"), ProtocolParser.Parse("HELLO K-Loud 1.0.0"));
        Assert.IsType<PongMessage>(ProtocolParser.Parse("PONG"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("E5:1")]
    [InlineData("E0:1")]
    [InlineData("E1:0")]
    [InlineData("E1:abc")]
    [InlineData("B1:X")]
    [InlineData("P:1:2")]
    [InlineData("HELLO Other 1.0")]
    [InlineData("garbage")]
    public void Ignores_invalid_lines(string line) => Assert.Null(ProtocolParser.Parse(line));

    [Fact]
    public void Writes_commands_with_one_based_channels()
    {
        Assert.Equal("N1:Spotify", ProtocolWriter.Name(0, "Spotify"));
        Assert.Equal("V4:65:1", ProtocolWriter.Volume(3, 65, true));
        Assert.Equal("V2:-1:0", ProtocolWriter.Volume(1, null, false));
        Assert.Equal("V1:100:0", ProtocolWriter.Volume(0, 140, false));
        Assert.Equal("PING", ProtocolWriter.Ping());
    }

    [Fact]
    public void Writes_device_config()
    {
        var s = new DeviceSettings { DimSeconds = 5, OffSeconds = 30, SleepMinutes = 0, Contrast = 300, EnergySaverOnUsb = true };
        Assert.Equal("C:5:30:0:255:1", ProtocolWriter.Config(s));
    }

    [Theory]
    [InlineData("Così è", "Cosi e")]
    [InlineData("Microsoft Edge WebView2 Runtime", "Microsoft Edge W")]
    [InlineData("音楽", "---")]
    [InlineData("  ", "---")]
    [InlineData(null, "---")]
    public void Sanitizes_names_for_the_display(string? input, string expected) =>
        Assert.Equal(expected, ProtocolWriter.SanitizeName(input));
}
