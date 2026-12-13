using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace KLoud.Flasher.Core;

/// <summary>
/// Programmazione dell'ESP32-C3 con esptool (binario standalone di Espressif incluso
/// nell'installer). Si scrive l'immagine unica <c>merged.bin</c> (bootloader, partizioni
/// e applicazione) all'indirizzo 0.
/// </summary>
public sealed partial class EsptoolRunner(string executable)
{
    public const string Version = "5.7.0";

    public string Executable { get; } = executable;

    public static IReadOnlyList<string> BuildArguments(string port, string binPath) =>
    [
        "--chip", "esp32c3",
        "--port", port,
        "--baud", "460800",
        "--before", "default-reset",
        "--after", "hard-reset",
        "write-flash", "0x0", binPath,
    ];

    /// <summary>Percentuale nelle righe di avanzamento di esptool ("Writing at 0x… (45 %)" o "… 45.3%").</summary>
    public static double? ParseProgress(string line)
    {
        if (!line.Contains("Writing at", StringComparison.OrdinalIgnoreCase)) return null;
        var m = PercentRegex().Match(line);
        if (!m.Success) return null;
        return double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pct)
            ? Math.Clamp(pct / 100.0, 0, 1)
            : null;
    }

    public async Task FlashAsync(string port, byte[] image, IProgress<FlashProgress>? progress, Action<string>? log, CancellationToken ct)
    {
        var bin = Path.Combine(Path.GetTempPath(), $"k-loud-{Guid.NewGuid():N}.bin");
        await File.WriteAllBytesAsync(bin, image, ct).ConfigureAwait(false);
        try
        {
            await RunAsync(port, bin, progress, log, ct).ConfigureAwait(false);
        }
        finally
        {
            try { File.Delete(bin); } catch (IOException) { }
        }
    }

    private async Task RunAsync(string port, string bin, IProgress<FlashProgress>? progress, Action<string>? log, CancellationToken ct)
    {
        var psi = new ProcessStartInfo(Executable)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in BuildArguments(port, bin)) psi.ArgumentList.Add(a);
        // Uscita senza colori né barre animate: righe semplici da leggere.
        psi.Environment["NO_COLOR"] = "1";
        psi.Environment["PYTHONUNBUFFERED"] = "1";
        psi.Environment["PYTHONIOENCODING"] = "utf-8";

        log?.Invoke($"esptool {string.Join(' ', psi.ArgumentList)}");
        progress?.Report(new FlashProgress(FlashPhase.Connecting, 0));

        using var process = new Process { StartInfo = psi };
        try
        {
            process.Start();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException)
        {
            throw new FlashException(FlashErrorKind.ToolMissing, $"esptool non avviabile: {ex.Message}", ex);
        }

        var tail = new Queue<string>();
        void OnLine(string line)
        {
            line = line.Trim();
            if (line.Length == 0) return;
            lock (tail)
            {
                tail.Enqueue(line);
                if (tail.Count > 30) tail.Dequeue();
            }
            var pct = ParseProgress(line);
            if (pct is { } p) progress?.Report(new FlashProgress(FlashPhase.Writing, p));
            else
            {
                log?.Invoke(line);
                if (line.StartsWith("Erasing", StringComparison.OrdinalIgnoreCase)) progress?.Report(new FlashProgress(FlashPhase.Erasing, 0));
                if (line.StartsWith("Hash of data verified", StringComparison.OrdinalIgnoreCase)) progress?.Report(new FlashProgress(FlashPhase.Verifying, 1));
            }
        }

        var readers = Task.WhenAll(
            PumpAsync(process.StandardOutput, OnLine),
            PumpAsync(process.StandardError, OnLine));

        try
        {
            await process.WaitForExitAsync(ct).ConfigureAwait(false);
            await readers.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            throw;
        }

        if (process.ExitCode != 0)
        {
            string last;
            lock (tail) last = tail.LastOrDefault(l => l.Contains("error", StringComparison.OrdinalIgnoreCase)) ?? tail.LastOrDefault() ?? "";
            throw new FlashException(FlashErrorKind.ToolFailed, $"esptool è terminato con codice {process.ExitCode}. {last}");
        }
        progress?.Report(new FlashProgress(FlashPhase.Done, 1));
    }

    // Le barre di avanzamento usano \r: si divide sia su \r sia su \n.
    private static async Task PumpAsync(StreamReader reader, Action<string> onLine)
    {
        var buffer = new char[1024];
        var sb = new StringBuilder();
        int n;
        while ((n = await reader.ReadAsync(buffer).ConfigureAwait(false)) > 0)
        {
            for (var i = 0; i < n; i++)
            {
                var c = buffer[i];
                if (c is '\r' or '\n')
                {
                    if (sb.Length > 0) onLine(sb.ToString());
                    sb.Clear();
                }
                else sb.Append(c);
            }
        }
        if (sb.Length > 0) onLine(sb.ToString());
    }

    /// <summary>
    /// Cerca esptool: nel bundle macOS (Contents/Resources/esptool), accanto all'eseguibile,
    /// incorporato come risorsa (Windows, estratto in %LOCALAPPDATA%\K-Loud) o nella cartella
    /// Tools del progetto per le build di sviluppo. Null se non c'è.
    /// </summary>
    public static string? Locate(Assembly resources)
    {
        var name = OperatingSystem.IsWindows() ? "esptool.exe" : "esptool";
        var baseDir = AppContext.BaseDirectory;
        string[] candidates =
        [
            Path.Combine(baseDir, "..", "Resources", "esptool", name),
            Path.Combine(baseDir, "esptool", name),
            Path.Combine(baseDir, name),
        ];
        foreach (var c in candidates)
            if (File.Exists(c)) return Path.GetFullPath(c);

        var extracted = ExtractEmbedded(resources, name);
        if (extracted != null) return extracted;

        // Build di sviluppo: desktop/src/KLoud.Flasher/Tools/<os>/esptool(.exe).
        var dir = new DirectoryInfo(baseDir);
        for (var i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
        {
            var tools = Path.Combine(dir.FullName, "Tools");
            if (!Directory.Exists(tools)) continue;
            var found = Directory.EnumerateFiles(tools, name, SearchOption.AllDirectories).FirstOrDefault();
            if (found != null) return found;
        }
        return null;
    }

    private static string? ExtractEmbedded(Assembly resources, string name)
    {
        using var stream = resources.GetManifestResourceStream("Tools/" + name);
        if (stream == null) return null;
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "K-Loud", $"esptool-{Version}");
        var path = Path.Combine(dir, name);
        if (File.Exists(path) && new FileInfo(path).Length == stream.Length) return path;
        Directory.CreateDirectory(dir);
        var tmp = path + ".tmp";
        using (var file = File.Create(tmp)) stream.CopyTo(file);
        File.Move(tmp, path, overwrite: true);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        return path;
    }

    [GeneratedRegex(@"(\d{1,3}(?:\.\d+)?)\s?%")]
    private static partial Regex PercentRegex();
}
