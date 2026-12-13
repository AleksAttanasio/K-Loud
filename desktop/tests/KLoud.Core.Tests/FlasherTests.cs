using System.Text;
using KLoud.Flasher.Core;

namespace KLoud.Core.Tests;

public class IntelHexTests
{
    [Fact]
    public void ParsesDataRecordsAndFillsGapsWithFF()
    {
        const string hex = """
            :0400000001020304F2
            :02000600AABB93
            :00000001FF
            """;
        var image = IntelHex.Parse(hex);
        Assert.Equal(new byte[] { 1, 2, 3, 4, 0xFF, 0xFF, 0xAA, 0xBB }, image);
    }

    [Fact]
    public void AppliesExtendedSegmentAddress()
    {
        // Segmento 0x0010 → base 0x100.
        const string hex = ":020000020010EC\n:0100000042BD\n:00000001FF\n";
        var image = IntelHex.Parse(hex);
        Assert.Equal(0x101, image.Length);
        Assert.Equal(0x42, image[0x100]);
    }

    [Fact]
    public void RejectsBadChecksum()
    {
        Assert.Throws<FormatException>(() => IntelHex.Parse(":0400000001020304F3\n:00000001FF\n"));
    }

    [Fact]
    public void RequiresEndOfFileRecord()
    {
        Assert.Throws<FormatException>(() => IntelHex.Parse(":0400000001020304F2\n"));
    }
}

/// <summary>Bootloader STK500 simulato (Optiboot) che risponde solo a una certa velocità.</summary>
internal sealed class FakeBootloader : ISerialLink
{
    private readonly Queue<byte> _out = new();
    private readonly List<byte> _in = [];
    private readonly bool _responds;
    private readonly byte[] _signature;
    private readonly Action? _onPage;
    private int _address;

    public FakeBootloader(bool responds, byte[]? signature = null, byte[]? flash = null, Action? onPage = null)
    {
        _responds = responds;
        _signature = signature ?? [0x1E, 0x95, 0x0F];
        Flash = flash ?? Enumerable.Repeat((byte)0xFF, 32768).ToArray();
        _onPage = onPage;
    }

    public byte[] Flash { get; }
    public bool LeftProgMode { get; private set; }
    public bool Resets { get; private set; }
    public bool CorruptReads { get; set; }

    public void Write(ReadOnlySpan<byte> data)
    {
        if (!_responds) return;
        _in.AddRange(data.ToArray());
        while (TryHandle()) { }
    }

    private bool TryHandle()
    {
        if (_in.Count == 0) return false;
        var need = _in[0] switch
        {
            0x30 or 0x50 or 0x51 or 0x75 => 2,
            0x55 => 4,
            0x74 => 5,
            0x64 => 4 + 128 + 1,
            _ => 1,
        };
        if (_in.Count < need) return false;
        var cmd = _in.Take(need).ToArray();
        _in.RemoveRange(0, need);
        Reply(cmd);
        return true;
    }

    private void Reply(byte[] cmd)
    {
        _out.Enqueue(0x14);
        switch (cmd[0])
        {
            case 0x75:
                foreach (var b in _signature) _out.Enqueue(b);
                break;
            case 0x55:
                _address = (cmd[1] | (cmd[2] << 8)) * 2;
                break;
            case 0x64:
                Array.Copy(cmd, 4, Flash, _address, 128);
                _onPage?.Invoke();
                break;
            case 0x74:
                for (var i = 0; i < 128; i++) _out.Enqueue(CorruptReads && i == 5 ? (byte)0x00 : Flash[_address + i]);
                break;
            case 0x51:
                LeftProgMode = true;
                break;
        }
        _out.Enqueue(0x10);
    }

    public int ReadByte(int timeoutMs) => _out.Count > 0 ? _out.Dequeue() : -1;

    public void DiscardInput() => _out.Clear();

    public void PulseReset() => Resets = true;

    public void Dispose() { }
}

public class Stk500ProgrammerTests
{
    private static byte[] Image(int length) => Enumerable.Range(0, length).Select(i => (byte)(i * 7)).ToArray();

    [Fact]
    public void WritesVerifiesAndLeavesProgMode()
    {
        var boot = new FakeBootloader(responds: true);
        var image = Image(300);
        var phases = new List<FlashPhase>();
        var programmer = new Stk500Programmer(_ => boot, timeoutMs: 1);

        programmer.Flash(image, new SyncProgress(p => phases.Add(p.Phase)), null, CancellationToken.None);

        Assert.True(boot.Resets);
        Assert.True(boot.LeftProgMode);
        Assert.Equal(image, boot.Flash.Take(300));
        Assert.All(boot.Flash.Skip(300).Take(84), b => Assert.Equal(0xFF, b)); // pagina finale riempita
        Assert.Equal(115200, programmer.DetectedBaud);
        Assert.Contains(FlashPhase.Verifying, phases);
        Assert.Equal(FlashPhase.Done, phases[^1]);
    }

    [Fact]
    public void FallsBackToOldBootloaderBaud()
    {
        var boot = new FakeBootloader(responds: true);
        var programmer = new Stk500Programmer(baud => baud == 57600 ? boot : new FakeBootloader(responds: false), syncAttempts: 2, timeoutMs: 1);

        programmer.Flash(Image(128), null, null, CancellationToken.None);

        Assert.Equal(57600, programmer.DetectedBaud);
        Assert.True(boot.LeftProgMode);
    }

    [Fact]
    public void NoResponseAtAnyBaud()
    {
        var programmer = new Stk500Programmer(_ => new FakeBootloader(responds: false), syncAttempts: 2, timeoutMs: 1);
        var ex = Assert.Throws<FlashException>(() => programmer.Flash(Image(128), null, null, CancellationToken.None));
        Assert.Equal(FlashErrorKind.NoResponse, ex.Kind);
    }

    [Fact]
    public void RejectsWrongSignature()
    {
        var boot = new FakeBootloader(responds: true, signature: [0x1E, 0x98, 0x01]); // ATmega2560
        var programmer = new Stk500Programmer(_ => boot, timeoutMs: 1);
        var ex = Assert.Throws<FlashException>(() => programmer.Flash(Image(128), null, null, CancellationToken.None));
        Assert.Equal(FlashErrorKind.WrongChip, ex.Kind);
    }

    [Fact]
    public void DetectsVerifyMismatch()
    {
        var boot = new FakeBootloader(responds: true) { CorruptReads = true };
        var programmer = new Stk500Programmer(_ => boot, timeoutMs: 1);
        var ex = Assert.Throws<FlashException>(() => programmer.Flash(Image(128), null, null, CancellationToken.None));
        Assert.Equal(FlashErrorKind.VerifyFailed, ex.Kind);
    }

    [Fact]
    public void CanBeCancelledMidway()
    {
        using var cts = new CancellationTokenSource();
        var pages = 0;
        var boot = new FakeBootloader(responds: true, onPage: () => { if (++pages == 2) cts.Cancel(); });
        var programmer = new Stk500Programmer(_ => boot, timeoutMs: 1);

        Assert.ThrowsAny<OperationCanceledException>(() => programmer.Flash(Image(1024), null, null, cts.Token));
        Assert.False(boot.LeftProgMode);
        Assert.Equal(2, pages);
    }
}

/// <summary>IProgress sincrono (Progress&lt;T&gt; passa dal SynchronizationContext).</summary>
internal sealed class SyncProgress(Action<FlashProgress> action) : IProgress<FlashProgress>
{
    public void Report(FlashProgress value) => action(value);
}

public class EsptoolRunnerTests
{
    [Theory]
    [InlineData("Writing at 0x00010000... (45 %)", 0.45)]
    [InlineData("Writing at 0x0003a1c4 [=========>      ]  62.5% 196608/314560 bytes...", 0.625)]
    [InlineData("Writing at 0x00000000 [                ]   0.0% 0/314560 bytes...", 0.0)]
    public void ParsesProgress(string line, double expected)
    {
        Assert.Equal(expected, EsptoolRunner.ParseProgress(line)!.Value, 3);
    }

    [Theory]
    [InlineData("Connecting....")]
    [InlineData("Chip is ESP32-C3 (QFN32) (revision v0.4)")]
    [InlineData("Wrote 314560 bytes (180000 compressed) at 0x00000000 in 4.1 seconds (100 %)")]
    public void IgnoresOtherLines(string line) => Assert.Null(EsptoolRunner.ParseProgress(line));

    [Fact]
    public void BuildsWriteFlashCommand()
    {
        var args = EsptoolRunner.BuildArguments("COM5", "fw.bin");
        Assert.Equal(["--chip", "esp32c3", "--port", "COM5"], args.Take(4));
        Assert.Equal(["write-flash", "0x0", "fw.bin"], args.TakeLast(3));
    }
}

public class PortWatcherTests
{
    [Fact]
    public void AddedIgnoresExistingPortsCaseInsensitively()
    {
        Assert.Equal(["COM7"], PortWatcher.Added(["COM3", "com4"], ["COM3", "COM4", "COM7"]));
    }

    [Fact]
    public async Task FindsNewPortAfterPlugIn()
    {
        var calls = 0;
        var watcher = new PortWatcher(() => ++calls < 3 ? ["COM3"] : ["COM3", "COM9"], TimeSpan.FromMilliseconds(1));
        var port = await watcher.WaitForNewPortAsync(["COM3"], TimeSpan.FromSeconds(5), CancellationToken.None, TimeSpan.Zero);
        Assert.Equal("COM9", port);
    }

    [Fact]
    public async Task PrefersUsbNamesOverOtherNewPorts()
    {
        var watcher = new PortWatcher(() => ["/dev/cu.SomeHeadphones", "/dev/cu.usbserial-110"], TimeSpan.FromMilliseconds(1));
        var port = await watcher.WaitForNewPortAsync([], TimeSpan.FromSeconds(5), CancellationToken.None, TimeSpan.Zero);
        Assert.Equal("/dev/cu.usbserial-110", port);
    }

    [Fact]
    public async Task TimesOutWithoutNewPort()
    {
        var watcher = new PortWatcher(() => ["COM3"], TimeSpan.FromMilliseconds(1));
        Assert.Null(await watcher.WaitForNewPortAsync(["COM3"], TimeSpan.FromMilliseconds(30), CancellationToken.None));
    }

    [Fact]
    public async Task DetectsRemoval()
    {
        var calls = 0;
        var watcher = new PortWatcher(() => ++calls < 3 ? ["COM3", "COM9"] : ["COM3"], TimeSpan.FromMilliseconds(1));
        Assert.Equal("COM9", await watcher.WaitForRemovalAsync(["COM3", "COM9"], CancellationToken.None));
    }

    [Fact]
    public async Task WaitIsCancellable()
    {
        using var cts = new CancellationTokenSource(20);
        var watcher = new PortWatcher(() => ["COM3"], TimeSpan.FromMilliseconds(1));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => watcher.WaitForRemovalAsync(["COM3"], cts.Token));
    }
}

public class SelfTestParserTests
{
    private static readonly string[] NanoOk =
    [
        "T:FW:1.1.0:nano:it", "T:MUX:OK", "T:OLED1:OK", "T:OLED2:OK", "T:OLED3:OK", "T:OLED4:OK",
        "T:BT:1:0", "T:PWR:3912:0",
    ];

    [Fact]
    public void AllComponentsOkOnNano()
    {
        var checks = SelfTestParser.Parse(NanoOk, Board.Nano, "1.1.0", FirmwareLanguage.Italian);
        Assert.DoesNotContain(checks, c => c.Status == SelfTestStatus.Fail);
        Assert.Equal(4, checks.Count(c => c.Id == "OLED" && c.Status == SelfTestStatus.Pass));
        var pwr = Assert.Single(checks, c => c.Id == "PWR");
        Assert.Equal(3912, pwr.Millivolts);
        Assert.Equal(SelfTestStatus.Info, pwr.Status);
        Assert.DoesNotContain(checks, c => c.Id is "MCP" or "BLE");
    }

    [Fact]
    public void FailedDisplayAndMissingBattery()
    {
        string[] lines = [.. NanoOk.Select(l => l == "T:OLED3:OK" ? "T:OLED3:FAIL" : l == "T:PWR:3912:0" ? "T:PWR:120:0" : l)];
        var checks = SelfTestParser.Parse(lines, Board.Nano, "1.1.0", FirmwareLanguage.Italian);
        var failed = Assert.Single(checks, c => c.Status == SelfTestStatus.Fail);
        Assert.Equal(("OLED", 3), (failed.Id, failed.Channel));
        Assert.Equal(SelfTestStatus.Warning, checks.Single(c => c.Id == "PWR").Status);
    }

    [Fact]
    public void WrongLanguageOrVersionFailsFirmwareCheck()
    {
        var checks = SelfTestParser.Parse(NanoOk, Board.Nano, "1.1.0", FirmwareLanguage.English);
        var fw = checks.Single(c => c.Id == "FW");
        Assert.Equal(SelfTestStatus.Fail, fw.Status);
        Assert.Equal("1.1.0:nano:en", fw.Expected);
        Assert.Equal("1.1.0:nano:it", fw.Actual);
    }

    [Fact]
    public void C3ChecksExpanderAndBleAndMissingLinesFail()
    {
        string[] lines = ["T:FW:1.1.0-c3:c3:en", "T:MUX:OK", "T:OLED1:OK", "T:OLED2:OK", "T:OLED3:OK", "T:OLED4:OK", "T:BLE:OK"];
        var checks = SelfTestParser.Parse(lines, Board.Esp32C3, "1.1.0-c3", FirmwareLanguage.English);
        Assert.Equal(SelfTestStatus.Pass, checks.Single(c => c.Id == "BLE").Status);
        Assert.Equal(SelfTestStatus.Fail, checks.Single(c => c.Id == "MCP").Status); // riga mancante
        Assert.DoesNotContain(checks, c => c.Id == "BT");
    }

    [Theory]
    [InlineData("E2:3", 2, InputKind.Clockwise)]
    [InlineData("E4:-1", 4, InputKind.CounterClockwise)]
    [InlineData("B1:S", 1, InputKind.ShortPress)]
    [InlineData("B3:L", 3, InputKind.LongPress)]
    public void ParsesEvents(string line, int channel, InputKind kind)
    {
        Assert.True(SelfTestParser.TryParseEvent(line, out var ev));
        Assert.Equal(new InputEvent(channel, kind), ev);
    }

    [Theory]
    [InlineData("E5:1")]
    [InlineData("E1:0")]
    [InlineData("B1:X")]
    [InlineData("T:END")]
    [InlineData("PONG")]
    public void RejectsOtherLines(string line) => Assert.False(SelfTestParser.TryParseEvent(line, out _));
}

/// <summary>Firmware simulato sulla seriale USB: risponde a TEST con il resoconto.</summary>
internal sealed class FakeSelfTestFirmware(string[] report, string[]? events = null, int ignoreFirst = 0) : ISerialLink
{
    private readonly Queue<byte> _out = new();
    private readonly StringBuilder _line = new();
    private int _ignored;

    public List<string> Received { get; } = [];
    public bool Disposed { get; private set; }

    public void Write(ReadOnlySpan<byte> data)
    {
        foreach (var b in data)
        {
            if (b != '\n') { _line.Append((char)b); continue; }
            var cmd = _line.ToString();
            _line.Clear();
            Received.Add(cmd);
            if (cmd != "TEST") continue;
            if (_ignored++ < ignoreFirst) continue; // la scheda sta ancora avviandosi
            foreach (var l in report.Append("T:END").Concat(events ?? []))
                foreach (var c in Encoding.ASCII.GetBytes(l + "\r\n")) _out.Enqueue(c);
        }
    }

    public int ReadByte(int timeoutMs)
    {
        if (_out.Count > 0) return _out.Dequeue();
        Thread.Sleep(Math.Min(timeoutMs, 5));
        return -1;
    }

    public void DiscardInput() => _out.Clear();

    public void PulseReset() { }

    public void Dispose() => Disposed = true;
}

public class SelfTestSessionTests
{
    [Fact]
    public void CollectsReportAfterRetriesAndForwardsEvents()
    {
        var fw = new FakeSelfTestFirmware(["T:FW:1.1.0:nano:en", "T:MUX:OK"], ["E1:2", "B1:S", "garbage"], ignoreFirst: 1);
        var events = new List<InputEvent>();
        using (var session = new SelfTestSession(fw))
        {
            var lines = session.RunReport(TimeSpan.Zero, TimeSpan.FromSeconds(5), CancellationToken.None);
            Assert.Equal(["T:FW:1.1.0:nano:en", "T:MUX:OK"], lines);

            using var got = new CountdownEvent(2);
            session.InputReceived += ev => { lock (events) events.Add(ev); got.Signal(); };
            session.StartEvents();
            Assert.True(got.Wait(TimeSpan.FromSeconds(5)));
        }

        Assert.Equal([new InputEvent(1, InputKind.Clockwise), new InputEvent(1, InputKind.ShortPress)], events);
        Assert.Equal("TEST:END", fw.Received[^1]);
        Assert.True(fw.Disposed);
    }

    [Fact]
    public void TimesOutWhenFirmwareIsSilent()
    {
        var fw = new FakeSelfTestFirmware([], ignoreFirst: int.MaxValue);
        using var session = new SelfTestSession(fw);
        Assert.Throws<TimeoutException>(() => session.RunReport(TimeSpan.Zero, TimeSpan.FromMilliseconds(300), CancellationToken.None));
    }

    [Fact]
    public void ReportCanBeCancelled()
    {
        using var cts = new CancellationTokenSource(100);
        var fw = new FakeSelfTestFirmware([], ignoreFirst: int.MaxValue);
        using var session = new SelfTestSession(fw);
        Assert.ThrowsAny<OperationCanceledException>(() => session.RunReport(TimeSpan.Zero, TimeSpan.FromSeconds(10), cts.Token));
    }
}

public class FirmwareCatalogTests
{
    [Fact]
    public void LoadsFilesFromManifest()
    {
        var files = new Dictionary<string, byte[]>
        {
            ["firmware.json"] = Encoding.UTF8.GetBytes("""
                { "versions": { "nano": "1.1.0", "c3": "1.1.0-c3" },
                  "files": { "nano-en": "nano-en.hex", "c3-it": "c3-it.bin" } }
                """),
            ["nano-en.hex"] = [1, 2],
            ["c3-it.bin"] = [3],
        };
        var catalog = FirmwareCatalog.FromReader(n => files.GetValueOrDefault(n))!;

        var nano = catalog.Get(Board.Nano, FirmwareLanguage.English)!;
        Assert.Equal("1.1.0", nano.Version);
        Assert.Equal(new byte[] { 1, 2 }, nano.Data);
        Assert.Equal("1.1.0-c3", catalog.Get(Board.Esp32C3, FirmwareLanguage.Italian)!.Version);
        Assert.Null(catalog.Get(Board.Nano, FirmwareLanguage.Italian));
    }

    [Fact]
    public void NoManifestMeansNoCatalog() => Assert.Null(FirmwareCatalog.FromReader(_ => null));
}
