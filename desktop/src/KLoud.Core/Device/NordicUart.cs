using System.Globalization;
using System.Text;

namespace KLoud.Core.Device;

/// <summary>
/// Costanti e framing del servizio Nordic UART esposto dalla variante ESP32-C3
/// (vedi docs/technical/protocol.it.md, "Trasporto BLE"). Nessuna dipendenza dalle API Bluetooth:
/// è la parte testabile senza hardware.
/// </summary>
public static class NordicUart
{
    public static readonly Guid ServiceUuid = new("6E400001-B5A3-F393-E0A9-E50E24DCCA9E");

    /// <summary>PC → device (Write / Write Without Response).</summary>
    public static readonly Guid RxUuid = new("6E400002-B5A3-F393-E0A9-E50E24DCCA9E");

    /// <summary>Device → PC (Notify).</summary>
    public static readonly Guid TxUuid = new("6E400003-B5A3-F393-E0A9-E50E24DCCA9E");

    /// <summary>Nome in advertising.</summary>
    public const string DeviceName = "K-Loud";

    /// <summary>Payload massimo di una scrittura con l'MTU di default (23 − 3 byte di header ATT).</summary>
    public const int ChunkSize = 20;

    /// <summary>true se l'advertising appartiene a un K-Loud (servizio NUS o nome).</summary>
    public static bool IsKLoud(IEnumerable<Guid>? serviceUuids, string? localName) =>
        (serviceUuids?.Contains(ServiceUuid) ?? false)
        || string.Equals(localName?.Trim(), DeviceName, StringComparison.Ordinal);

    /// <summary>Riga + "\n" in ASCII, spezzata in blocchi da al massimo <paramref name="chunkSize"/> byte.</summary>
    public static IReadOnlyList<byte[]> Split(string line, int chunkSize = ChunkSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(chunkSize, 1);
        var bytes = Encoding.ASCII.GetBytes(line + "\n");
        var chunks = new List<byte[]>((bytes.Length + chunkSize - 1) / chunkSize);
        for (var off = 0; off < bytes.Length; off += chunkSize)
        {
            chunks.Add(bytes.AsSpan(off, Math.Min(chunkSize, bytes.Length - off)).ToArray());
        }
        return chunks;
    }

    /// <summary>0x246F28ABCDEF → "24:6F:28:AB:CD:EF".</summary>
    public static string FormatAddress(ulong address)
    {
        var hex = address.ToString("X12", CultureInfo.InvariantCulture);
        return string.Join(':', Enumerable.Range(0, 6).Select(i => hex.Substring(i * 2, 2)));
    }

    /// <summary>Accetta "24:6F:28:AB:CD:EF", "24-6F-..." o "246F28ABCDEF".</summary>
    public static bool TryParseAddress(string? text, out ulong address)
    {
        address = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var hex = text.Trim().Replace(":", "").Replace("-", "");
        return hex.Length == 12
               && ulong.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out address)
               && address != 0;
    }
}

/// <summary>
/// Ricompone le righe dai frammenti delle notifiche BLE: accumula i byte fino a
/// "\n" e ignora "\r", come la lettura a righe della porta seriale.
/// </summary>
public sealed class LineAssembler
{
    /// <summary>Oltre questa lunghezza la riga è sicuramente corrotta e viene scartata.</summary>
    public const int MaxLineLength = 256;

    private readonly StringBuilder _line = new();
    private bool _overflow;

    /// <summary>Aggiunge un frammento e restituisce le righe complete (senza terminatore).</summary>
    public IReadOnlyList<string> Append(ReadOnlySpan<byte> fragment)
    {
        List<string>? lines = null;
        foreach (var b in fragment)
        {
            switch (b)
            {
                case (byte)'\r':
                    break;
                case (byte)'\n':
                    if (!_overflow && _line.Length > 0) (lines ??= []).Add(_line.ToString());
                    _line.Clear();
                    _overflow = false;
                    break;
                default:
                    if (_line.Length < MaxLineLength) _line.Append(b < 0x80 ? (char)b : '?');
                    else _overflow = true;
                    break;
            }
        }
        return lines ?? [];
    }

    /// <summary>Scarta la riga parziale (nuova connessione).</summary>
    public void Reset()
    {
        _line.Clear();
        _overflow = false;
    }
}
