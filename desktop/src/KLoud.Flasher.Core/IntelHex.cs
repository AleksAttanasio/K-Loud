using System.Globalization;

namespace KLoud.Flasher.Core;

/// <summary>
/// Parser del formato Intel HEX prodotto da arduino-cli (<c>K-Loud.ino.hex</c>).
/// Restituisce l'immagine della flash dall'indirizzo 0, con 0xFF nei buchi.
/// </summary>
public static class IntelHex
{
    /// <summary>Limite di sicurezza: la flash dell'ATmega328P è di 32 KB.</summary>
    public const int MaxSize = 32 * 1024;

    public static byte[] Parse(string text)
    {
        var image = new byte[MaxSize];
        Array.Fill(image, (byte)0xFF);
        var length = 0;
        var baseAddress = 0;
        var sawEof = false;
        var lineNo = 0;

        foreach (var raw in text.Split('\n'))
        {
            lineNo++;
            var line = raw.Trim();
            if (line.Length == 0) continue;
            if (sawEof) break;
            if (line[0] != ':' || line.Length < 11 || (line.Length - 1) % 2 != 0)
                throw new FormatException($"Riga {lineNo}: record non valido.");

            var bytes = new byte[(line.Length - 1) / 2];
            for (var i = 0; i < bytes.Length; i++)
            {
                if (!byte.TryParse(line.AsSpan(1 + i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out bytes[i]))
                    throw new FormatException($"Riga {lineNo}: carattere esadecimale non valido.");
            }

            var count = bytes[0];
            if (bytes.Length != count + 5) throw new FormatException($"Riga {lineNo}: lunghezza errata.");
            byte sum = 0;
            foreach (var b in bytes) sum += b;
            if (sum != 0) throw new FormatException($"Riga {lineNo}: checksum errato.");

            var address = (bytes[1] << 8) | bytes[2];
            var type = bytes[3];
            switch (type)
            {
                case 0x00: // dati
                    var start = baseAddress + address;
                    if (start + count > MaxSize) throw new FormatException($"Riga {lineNo}: indirizzo oltre i 32 KB.");
                    Array.Copy(bytes, 4, image, start, count);
                    length = Math.Max(length, start + count);
                    break;
                case 0x01: // fine file
                    sawEof = true;
                    break;
                case 0x02: // indirizzo di segmento esteso
                    baseAddress = ((bytes[4] << 8) | bytes[5]) << 4;
                    break;
                case 0x04: // indirizzo lineare esteso
                    baseAddress = ((bytes[4] << 8) | bytes[5]) << 16;
                    break;
                case 0x03: // indirizzo di partenza: irrilevante per l'AVR
                case 0x05:
                    break;
                default:
                    throw new FormatException($"Riga {lineNo}: tipo di record {type:X2} non supportato.");
            }
        }

        if (!sawEof) throw new FormatException("Record di fine file mancante.");
        if (length == 0) throw new FormatException("Il file non contiene dati.");
        return image.AsSpan(0, length).ToArray();
    }
}
