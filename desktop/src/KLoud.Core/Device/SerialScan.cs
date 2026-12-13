namespace KLoud.Core.Device;

/// <summary>
/// Sospensione della ricerca del device sulle porte seriali. La usa l'installer del
/// firmware dentro l'app: mentre la scheda è collegata via USB la scansione non deve
/// aprirne la porta (occuperebbe la porta durante la scrittura).
/// </summary>
public static class SerialScan
{
    private static int _pauses;

    public static bool IsPaused => Volatile.Read(ref _pauses) > 0;

    /// <summary>Sospende la scansione finché l'oggetto restituito non viene rilasciato.</summary>
    public static IDisposable Pause()
    {
        Interlocked.Increment(ref _pauses);
        return new Token();
    }

    private sealed class Token : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0) Interlocked.Decrement(ref _pauses);
        }
    }
}
