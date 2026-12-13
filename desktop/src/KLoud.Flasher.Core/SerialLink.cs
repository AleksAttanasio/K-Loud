using System.IO.Ports;
using System.Text;

namespace KLoud.Flasher.Core;

/// <summary>Collegamento seriale minimo: permette di provare STK500 e autotest senza hardware.</summary>
public interface ISerialLink : IDisposable
{
    void Write(ReadOnlySpan<byte> data);

    /// <summary>Legge un byte; -1 se non arriva nulla entro <paramref name="timeoutMs"/>.</summary>
    int ReadByte(int timeoutMs);

    void DiscardInput();

    /// <summary>Reset automatico dell'Arduino: impulso su DTR/RTS (condensatore verso RESET).</summary>
    void PulseReset();
}

public static class SerialLinkExtensions
{
    public static void WriteLine(this ISerialLink link, string line) => link.Write(Encoding.ASCII.GetBytes(line + "\n"));

    /// <summary>Legge una riga (senza \r\n); null se scade il tempo o la riga è troppo lunga.</summary>
    public static string? ReadLine(this ISerialLink link, int timeoutMs, CancellationToken ct)
    {
        var sb = new StringBuilder();
        var deadline = Environment.TickCount64 + timeoutMs;
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            var left = (int)(deadline - Environment.TickCount64);
            if (left <= 0) return null;
            var b = link.ReadByte(Math.Min(left, 100));
            if (b < 0) continue;
            if (b == '\n') return sb.ToString();
            if (b == '\r') continue;
            if (sb.Length > 256) sb.Clear();
            sb.Append((char)b);
        }
    }
}

/// <summary><see cref="ISerialLink"/> su <see cref="SerialPort"/>.</summary>
public sealed class SerialLink : ISerialLink
{
    private readonly SerialPort _port;

    private SerialLink(SerialPort port) => _port = port;

    public string PortName => _port.PortName;

    public static SerialLink Open(string portName, int baud, bool assertDtr = true)
    {
        var port = new SerialPort(portName, baud, Parity.None, 8, StopBits.One)
        {
            Handshake = Handshake.None,
            DtrEnable = assertDtr,
            RtsEnable = assertDtr,
            ReadTimeout = 100,
            WriteTimeout = 2000,
        };
        try
        {
            port.Open();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            port.Dispose();
            throw new FlashException(FlashErrorKind.PortUnavailable, $"{portName}: {ex.Message}", ex);
        }
        return new SerialLink(port);
    }

    public void Write(ReadOnlySpan<byte> data)
    {
        try
        {
            _port.BaseStream.Write(data);
            _port.BaseStream.Flush();
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or InvalidOperationException or UnauthorizedAccessException)
        {
            throw new FlashException(FlashErrorKind.PortUnavailable, $"{_port.PortName}: {ex.Message}", ex);
        }
    }

    public int ReadByte(int timeoutMs)
    {
        try
        {
            _port.ReadTimeout = Math.Max(1, timeoutMs);
            return _port.ReadByte();
        }
        catch (TimeoutException)
        {
            return -1;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException)
        {
            throw new FlashException(FlashErrorKind.PortUnavailable, $"{_port.PortName}: {ex.Message}", ex);
        }
    }

    public void DiscardInput()
    {
        try
        {
            _port.DiscardInBuffer();
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException)
        {
        }
    }

    public void PulseReset()
    {
        // Come avrdude (programmatore "arduino"): linee rilasciate, pausa, poi riasserite.
        // Il fronte passa dal condensatore da 100 nF al pin RESET.
        _port.DtrEnable = false;
        _port.RtsEnable = false;
        Thread.Sleep(250);
        _port.DtrEnable = true;
        _port.RtsEnable = true;
        // Il bootloader è pronto dopo ~100 ms (avvio del quarzo + inizializzazione): se il primo
        // GET_SYNC arriva prima, Optiboot lo legge storpiato ed esce. 200 ms stanno ben dentro
        // la sua finestra di ~1 s.
        Thread.Sleep(200);
        DiscardInput();
    }

    public void Dispose()
    {
        try
        {
            if (_port.IsOpen) _port.Close();
        }
        catch (IOException)
        {
        }
        _port.Dispose();
    }
}
