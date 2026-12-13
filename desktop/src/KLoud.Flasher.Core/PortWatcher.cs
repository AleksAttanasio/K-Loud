using System.IO.Ports;
using KLoud.Core.Device;

namespace KLoud.Flasher.Core;

/// <summary>
/// Trova la porta della scheda confrontando l'elenco delle porte prima e dopo il
/// collegamento: le porte Bluetooth e di sistema restano uguali e vengono ignorate.
/// </summary>
public sealed class PortWatcher
{
    private readonly Func<IReadOnlyList<string>> _list;
    private readonly TimeSpan _pollInterval;

    public PortWatcher(Func<IReadOnlyList<string>>? list = null, TimeSpan? pollInterval = null)
    {
        _list = list ?? SystemPorts;
        _pollInterval = pollInterval ?? TimeSpan.FromMilliseconds(500);
    }

    /// <summary>Porte seriali del sistema; su macOS solo le /dev/cu.* (stesso filtro dell'app).</summary>
    public static IReadOnlyList<string> SystemPorts()
    {
        try
        {
            return DeviceConnection.FilterPortNames(SerialPort.GetPortNames(), OperatingSystem.IsMacOS());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            return [];
        }
    }

    public IReadOnlyList<string> Snapshot() => _list();

    public static IReadOnlyList<string> Added(IEnumerable<string> before, IEnumerable<string> after)
    {
        var set = new HashSet<string>(before, StringComparer.OrdinalIgnoreCase);
        return after.Where(p => !set.Contains(p)).ToList();
    }

    /// <summary>Aspetta che sparisca una delle porte di <paramref name="baseline"/> e la restituisce.</summary>
    public async Task<string> WaitForRemovalAsync(IReadOnlyList<string> baseline, CancellationToken ct)
    {
        while (true)
        {
            await Task.Delay(_pollInterval, ct).ConfigureAwait(false);
            var gone = Added(Snapshot(), baseline);
            if (gone.Count > 0) return gone[0];
        }
    }

    /// <summary>
    /// Aspetta una porta nuova rispetto a <paramref name="baseline"/>. Dopo la comparsa
    /// attende <paramref name="settle"/> perché il driver sia pronto. Null allo scadere del tempo.
    /// </summary>
    public async Task<string?> WaitForNewPortAsync(IReadOnlyList<string> baseline, TimeSpan timeout, CancellationToken ct, TimeSpan? settle = null)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            await Task.Delay(_pollInterval, ct).ConfigureAwait(false);
            var added = Added(baseline, Snapshot());
            if (added.Count == 0) continue;

            await Task.Delay(settle ?? TimeSpan.FromSeconds(1), ct).ConfigureAwait(false);
            // Il driver può aver creato più nomi per la stessa scheda (es. cu.wchusbserial e cu.usbserial):
            // si sceglie quello ancora presente, preferendo i nomi USB.
            var now = Added(baseline, Snapshot());
            if (now.Count == 0) continue;
            return now.OrderBy(p => LooksLikeUsb(p) ? 0 : 1).First();
        }
        return null;
    }

    private static bool LooksLikeUsb(string name) =>
        name.StartsWith("COM", StringComparison.OrdinalIgnoreCase)
        || name.Contains("usbserial", StringComparison.OrdinalIgnoreCase)
        || name.Contains("usbmodem", StringComparison.OrdinalIgnoreCase);
}
