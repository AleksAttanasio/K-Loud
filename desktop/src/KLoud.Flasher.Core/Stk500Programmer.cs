namespace KLoud.Flasher.Core;

/// <summary>
/// Programmazione dell'Arduino Nano tramite il bootloader, protocollo STK500v1
/// (il sottoinsieme che usa avrdude con <c>-c arduino</c>). Funziona con Optiboot
/// (115200 baud, Nano recenti) e con il vecchio ATmegaBOOT (57600 baud, molti cloni CH340).
/// </summary>
public sealed class Stk500Programmer
{
    public const int PageSize = 128;

    /// <summary>Velocità provate in ordine: Optiboot, poi il vecchio bootloader.</summary>
    public static readonly int[] BaudRates = [115200, 57600];

    // Firme accettate: ATmega328P e ATmega328PB.
    private static readonly byte[][] Signatures = [[0x1E, 0x95, 0x0F], [0x1E, 0x95, 0x16]];

    private const byte CrcEop = 0x20;
    private const byte StkOk = 0x10;
    private const byte StkInSync = 0x14;
    private const byte CmdGetSync = 0x30;
    private const byte CmdEnterProgMode = 0x50;
    private const byte CmdLeaveProgMode = 0x51;
    private const byte CmdLoadAddress = 0x55;
    private const byte CmdProgPage = 0x64;
    private const byte CmdReadPage = 0x74;
    private const byte CmdReadSign = 0x75;

    private readonly Func<int, ISerialLink> _open;
    private readonly int _syncAttempts;
    private readonly int _timeoutMs;

    private readonly int _resets;

    /// <param name="open">Apre la porta alla velocità indicata.</param>
    /// <param name="syncAttempts">Tentativi di GET_SYNC dopo ogni reset.</param>
    /// <param name="resets">Reset della scheda per ogni velocità.</param>
    public Stk500Programmer(Func<int, ISerialLink> open, int syncAttempts = 4, int timeoutMs = 300, int resets = 3)
    {
        _open = open;
        _syncAttempts = syncAttempts;
        _timeoutMs = timeoutMs;
        _resets = resets;
    }

    public static Stk500Programmer ForPort(string portName) => new(baud => SerialLink.Open(portName, baud));

    /// <summary>Velocità a cui ha risposto il bootloader nell'ultima programmazione.</summary>
    public int? DetectedBaud { get; private set; }

    public Task FlashAsync(byte[] image, IProgress<FlashProgress>? progress, Action<string>? log, CancellationToken ct) =>
        Task.Run(() => Flash(image, progress, log, ct), ct);

    public void Flash(byte[] image, IProgress<FlashProgress>? progress, Action<string>? log, CancellationToken ct)
    {
        if (image.Length == 0 || image.Length > IntelHex.MaxSize - 2048)
            throw new ArgumentException("Immagine vuota o più grande dello spazio applicazione.", nameof(image));

        progress?.Report(new FlashProgress(FlashPhase.Connecting, 0));
        foreach (var baud in BaudRates)
        {
            ct.ThrowIfCancellationRequested();
            log?.Invoke($"STK500: tentativo a {baud} baud");
            var link = _open(baud);
            try
            {
                if (!TrySync(link, ct))
                {
                    log?.Invoke($"STK500: nessuna risposta a {baud} baud");
                    continue;
                }
                DetectedBaud = baud;
                log?.Invoke($"STK500: bootloader in sync a {baud} baud");
                Program(link, image, progress, log, ct);
                return;
            }
            finally
            {
                link.Dispose();
            }
        }

        throw new FlashException(FlashErrorKind.NoResponse, "Il bootloader non risponde.");
    }

    private bool TrySync(ISerialLink link, CancellationToken ct)
    {
        // Un byte arrivato mentre il bootloader si avvia può essere letto storpiato: Optiboot allora
        // esce subito (watchdog) e parte il vecchio firmware. Per questo si riprova da un nuovo reset.
        for (var r = 0; r < _resets; r++)
        {
            link.PulseReset();
            if (TrySyncAfterReset(link, ct)) return true;
        }
        return false;
    }

    private bool TrySyncAfterReset(ISerialLink link, CancellationToken ct)
    {
        for (var i = 0; i < _syncAttempts; i++)
        {
            ct.ThrowIfCancellationRequested();
            link.Write([CmdGetSync, CrcEop]);
            if (link.ReadByte(_timeoutMs) == StkInSync && link.ReadByte(_timeoutMs) == StkOk)
            {
                // Optiboot può aver accumulato risposte ai tentativi precedenti.
                Thread.Sleep(20);
                link.DiscardInput();
                link.Write([CmdGetSync, CrcEop]);
                if (link.ReadByte(_timeoutMs) == StkInSync && link.ReadByte(_timeoutMs) == StkOk) return true;
            }
            link.DiscardInput();
        }
        return false;
    }

    private void Program(ISerialLink link, byte[] image, IProgress<FlashProgress>? progress, Action<string>? log, CancellationToken ct)
    {
        var sig = Command(link, [CmdReadSign, CrcEop], 3);
        log?.Invoke($"STK500: firma {sig[0]:X2} {sig[1]:X2} {sig[2]:X2}");
        if (!Signatures.Any(s => s.AsSpan().SequenceEqual(sig)))
            throw new FlashException(FlashErrorKind.WrongChip, $"Firma {sig[0]:X2}{sig[1]:X2}{sig[2]:X2}: non è un ATmega328P.");

        Command(link, [CmdEnterProgMode, CrcEop], 0);

        var pages = (image.Length + PageSize - 1) / PageSize;
        var padded = new byte[pages * PageSize];
        Array.Fill(padded, (byte)0xFF);
        image.CopyTo(padded, 0);

        for (var p = 0; p < pages; p++)
        {
            ct.ThrowIfCancellationRequested();
            LoadAddress(link, p * PageSize);
            var cmd = new byte[5 + PageSize];
            cmd[0] = CmdProgPage;
            cmd[1] = 0;
            cmd[2] = PageSize;
            cmd[3] = (byte)'F';
            Array.Copy(padded, p * PageSize, cmd, 4, PageSize);
            cmd[^1] = CrcEop;
            Command(link, cmd, 0);
            progress?.Report(new FlashProgress(FlashPhase.Writing, (p + 1) / (double)pages));
        }

        for (var p = 0; p < pages; p++)
        {
            ct.ThrowIfCancellationRequested();
            LoadAddress(link, p * PageSize);
            var data = Command(link, [CmdReadPage, 0, PageSize, (byte)'F', CrcEop], PageSize);
            if (!data.AsSpan().SequenceEqual(padded.AsSpan(p * PageSize, PageSize)))
                throw new FlashException(FlashErrorKind.VerifyFailed, $"Verifica fallita alla pagina 0x{p * PageSize:X4}.");
            progress?.Report(new FlashProgress(FlashPhase.Verifying, (p + 1) / (double)pages));
        }

        // Uscendo dalla programmazione il bootloader avvia il nuovo firmware.
        Command(link, [CmdLeaveProgMode, CrcEop], 0);
        log?.Invoke($"STK500: scritte e verificate {pages} pagine ({image.Length} byte)");
        progress?.Report(new FlashProgress(FlashPhase.Done, 1));
    }

    private void LoadAddress(ISerialLink link, int byteAddress)
    {
        var word = byteAddress / 2; // la flash AVR è indirizzata a parole da 16 bit
        Command(link, [CmdLoadAddress, (byte)(word & 0xFF), (byte)(word >> 8), CrcEop], 0);
    }

    /// <summary>Invia un comando e restituisce i byte di risposta fra INSYNC e OK.</summary>
    private byte[] Command(ISerialLink link, byte[] command, int replyLength)
    {
        link.Write(command);
        if (link.ReadByte(_timeoutMs * 3) != StkInSync)
            throw new FlashException(FlashErrorKind.Protocol, $"Nessuna risposta al comando 0x{command[0]:X2}.");
        var reply = new byte[replyLength];
        for (var i = 0; i < replyLength; i++)
        {
            var b = link.ReadByte(_timeoutMs * 3);
            if (b < 0) throw new FlashException(FlashErrorKind.Protocol, $"Risposta incompleta al comando 0x{command[0]:X2}.");
            reply[i] = (byte)b;
        }
        if (link.ReadByte(_timeoutMs * 3) != StkOk)
            throw new FlashException(FlashErrorKind.Protocol, $"Comando 0x{command[0]:X2} non confermato.");
        return reply;
    }
}
