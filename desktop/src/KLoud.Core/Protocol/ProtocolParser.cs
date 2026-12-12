using System.Globalization;

namespace KLoud.Core.Protocol;

/// <summary>Parser delle righe inviate dal device (vedi docs/technical/protocol.it.md).</summary>
public static class ProtocolParser
{
    public const int ChannelCount = 4;

    public static DeviceMessage? Parse(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        line = line.Trim();

        if (line == "PONG") return new PongMessage();

        if (line.StartsWith("HELLO ", StringComparison.Ordinal))
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 3 && parts[1] == "K-Loud" ? new HelloMessage(parts[2]) : null;
        }

        var fields = line.Split(':');
        switch (fields[0])
        {
            case "P" when fields.Length == 4
                          && TryInt(fields[1], out var mv)
                          && TryInt(fields[2], out var usb)
                          && TryInt(fields[3], out var pct):
                return new PowerMessage(mv, usb != 0, Math.Clamp(pct, 0, 100));
        }

        if (fields.Length == 2 && fields[0].Length == 2 && TryChannel(fields[0][1], out var ch))
        {
            switch (fields[0][0])
            {
                case 'E' when TryInt(fields[1], out var delta) && delta != 0:
                    return new EncoderMessage(ch, delta);
                case 'B' when fields[1] is "S" or "L":
                    return new ButtonMessage(ch, fields[1] == "L");
            }
        }

        return null;
    }

    private static bool TryChannel(char c, out int channel)
    {
        channel = c - '1';
        return channel is >= 0 and < ChannelCount;
    }

    private static bool TryInt(string s, out int value) =>
        int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
}
