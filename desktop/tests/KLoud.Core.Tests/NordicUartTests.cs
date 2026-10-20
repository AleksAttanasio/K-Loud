using System.Text;
using KLoud.Core.Device;
using KLoud.Core.Protocol;

namespace KLoud.Core.Tests;

public class NordicUartTests
{
    private static byte[] Ascii(string s) => Encoding.ASCII.GetBytes(s);

    [Fact]
    public void Short_line_is_a_single_chunk_with_newline()
    {
        var chunks = NordicUart.Split("PING");
        Assert.Single(chunks);
        Assert.Equal(Ascii("PING\n"), chunks[0]);
    }

    [Fact]
    public void Long_line_is_split_in_20_byte_chunks()
    {
        var line = "C:15:60:10:200:0" + "N1:Nome lungo 16"; // 32 caratteri + "\n"
        var chunks = NordicUart.Split(line);

        Assert.Equal(2, chunks.Count);
        Assert.Equal(20, chunks[0].Length);
        Assert.Equal(13, chunks[1].Length);
        Assert.Equal(Ascii(line + "\n"), chunks.SelectMany(c => c).ToArray());
    }

    [Fact]
    public void Line_of_exactly_19_characters_fills_one_chunk()
    {
        var chunks = NordicUart.Split(new string('A', 19));
        Assert.Single(chunks);
        Assert.Equal(20, chunks[0].Length);
        Assert.Equal((byte)'\n', chunks[0][^1]);
    }

    [Fact]
    public void Every_chunk_respects_the_limit()
    {
        var chunks = NordicUart.Split(new string('x', 95));
        Assert.All(chunks, c => Assert.InRange(c.Length, 1, NordicUart.ChunkSize));
        Assert.Equal(96, chunks.Sum(c => c.Length));
    }

    [Fact]
    public void Assembler_joins_fragments_until_newline()
    {
        var a = new LineAssembler();
        Assert.Empty(a.Append(Ascii("HELLO K-Lo")));
        Assert.Empty(a.Append(Ascii("ud 1.0")));
        Assert.Equal(new[] { "HELLO K-Loud 1.0.0" }, a.Append(Ascii(".0\n")));
    }

    [Fact]
    public void Assembler_returns_multiple_lines_from_one_fragment()
    {
        var a = new LineAssembler();
        Assert.Equal(new[] { "PONG", "E1:2" }, a.Append(Ascii("PONG\nE1:2\nB2")));
        Assert.Equal(new[] { "B2:S" }, a.Append(Ascii(":S\n")));
    }

    [Fact]
    public void Assembler_ignores_carriage_return_and_empty_lines()
    {
        var a = new LineAssembler();
        Assert.Equal(new[] { "PONG" }, a.Append(Ascii("\r\n\nPO\rNG\r\n")));
    }

    [Fact]
    public void Assembler_drops_overlong_lines_and_recovers()
    {
        var a = new LineAssembler();
        Assert.Empty(a.Append(Ascii(new string('x', LineAssembler.MaxLineLength + 10))));
        Assert.Equal(new[] { "PONG" }, a.Append(Ascii("yyy\nPONG\n")));
    }

    [Fact]
    public void Assembler_reset_discards_partial_line()
    {
        var a = new LineAssembler();
        a.Append(Ascii("E1:"));
        a.Reset();
        Assert.Equal(new[] { "PONG" }, a.Append(Ascii("PONG\n")));
    }

    [Fact]
    public void Device_notifications_round_trip_through_parser()
    {
        // Come le invia il firmware: righe spezzate a 20 byte.
        var a = new LineAssembler();
        var messages = new List<DeviceMessage>();
        foreach (var line in new[] { "HELLO K-Loud 1.0.0", "P:3912:0:71", "E2:-3" })
        {
            foreach (var chunk in NordicUart.Split(line))
            {
                messages.AddRange(a.Append(chunk).Select(ProtocolParser.Parse).OfType<DeviceMessage>());
            }
        }

        Assert.Equal(3, messages.Count);
        Assert.IsType<HelloMessage>(messages[0]);
        Assert.Equal(new PowerMessage(3912, false, 71), messages[1]);
        Assert.Equal(new EncoderMessage(1, -3), messages[2]);
    }

    [Theory]
    [InlineData("24:6F:28:AB:CD:EF", 0x246F28ABCDEFUL)]
    [InlineData("24-6f-28-ab-cd-ef", 0x246F28ABCDEFUL)]
    [InlineData(" 246F28ABCDEF ", 0x246F28ABCDEFUL)]
    public void Parses_bluetooth_addresses(string text, ulong expected)
    {
        Assert.True(NordicUart.TryParseAddress(text, out var address));
        Assert.Equal(expected, address);
        Assert.Equal("24:6F:28:AB:CD:EF", NordicUart.FormatAddress(address));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("COM7")]
    [InlineData("24:6F:28:AB:CD")]
    [InlineData("00:00:00:00:00:00")]
    public void Rejects_invalid_addresses(string? text) => Assert.False(NordicUart.TryParseAddress(text, out _));

    [Fact]
    public void Formats_small_addresses_with_leading_zeros() =>
        Assert.Equal("00:00:00:00:01:0A", NordicUart.FormatAddress(0x10A));

    [Fact]
    public void Recognizes_kloud_by_service_or_name()
    {
        Assert.True(NordicUart.IsKLoud([NordicUart.ServiceUuid], null));
        Assert.True(NordicUart.IsKLoud([], "K-Loud"));
        Assert.False(NordicUart.IsKLoud([Guid.NewGuid()], "Altro"));
        Assert.False(NordicUart.IsKLoud(null, null));
    }
}
