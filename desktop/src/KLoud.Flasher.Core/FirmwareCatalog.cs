using System.Reflection;
using System.Text.Json;

namespace KLoud.Flasher.Core;

/// <summary>Firmware pronto da scrivere: contenuto binario (o .hex per il Nano) e versione.</summary>
public sealed record FirmwareImage(Board Board, FirmwareLanguage Language, string Version, string FileName, byte[] Data);

/// <summary>
/// Firmware inclusi nell'installer. In CI <c>firmware/build-firmware.sh</c> compila i 4 file
/// (nano/c3 × en/it) e scrive <c>firmware.json</c>; il progetto KLoud.Flasher li incorpora come
/// risorse "Firmware/&lt;nome&gt;". Per lo sviluppo si possono mettere in una cartella Firmware
/// accanto all'eseguibile.
/// </summary>
public sealed class FirmwareCatalog
{
    public const string ManifestName = "firmware.json";

    private readonly Func<string, byte[]?> _read;
    private readonly Manifest _manifest;

    private FirmwareCatalog(Manifest manifest, Func<string, byte[]?> read)
    {
        _manifest = manifest;
        _read = read;
    }

    public sealed class Manifest
    {
        /// <summary>Versione per scheda: "nano" → "1.1.0", "c3" → "1.1.0-c3" (FW_VERSION).</summary>
        public Dictionary<string, string> Versions { get; set; } = [];

        /// <summary>File per "nano-en", "nano-it", "c3-en", "c3-it".</summary>
        public Dictionary<string, string> Files { get; set; } = [];
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Null se non ci sono firmware incorporati (build di sviluppo senza firmware).</summary>
    public static FirmwareCatalog? Load(Assembly assembly)
    {
        byte[]? ReadResource(string name)
        {
            using var s = assembly.GetManifestResourceStream("Firmware/" + name);
            if (s == null) return null;
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            return ms.ToArray();
        }

        return FromReader(ReadResource) ?? FromDirectory(Path.Combine(AppContext.BaseDirectory, "Firmware"));
    }

    public static FirmwareCatalog? FromDirectory(string dir) =>
        Directory.Exists(dir)
            ? FromReader(name =>
            {
                var path = Path.Combine(dir, Path.GetFileName(name));
                return File.Exists(path) ? File.ReadAllBytes(path) : null;
            })
            : null;

    public static FirmwareCatalog? FromReader(Func<string, byte[]?> read)
    {
        var json = read(ManifestName);
        if (json == null) return null;
        // build-firmware.ps1 (Windows PowerShell 5.1) scrive UTF-8 con BOM.
        var span = json.AsSpan();
        if (span.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF])) span = span[3..];
        var manifest = JsonSerializer.Deserialize<Manifest>(span, JsonOptions);
        return manifest == null ? null : new FirmwareCatalog(manifest, read);
    }

    public string? VersionOf(Board board) => _manifest.Versions.GetValueOrDefault(board.Id());

    public FirmwareImage? Get(Board board, FirmwareLanguage language)
    {
        var key = $"{board.Id()}-{language.Id()}";
        if (!_manifest.Files.TryGetValue(key, out var file)) return null;
        var data = _read(file);
        var version = VersionOf(board);
        return data == null || version == null ? null : new FirmwareImage(board, language, version, file, data);
    }
}
