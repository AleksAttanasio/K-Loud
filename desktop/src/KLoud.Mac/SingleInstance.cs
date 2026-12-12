using System.Net.Sockets;
using KLoud.Core.Config;

namespace KLoud.App;

/// <summary>
/// Istanza singola con un file di lock e un socket Unix nella cartella dei dati:
/// la seconda istanza si collega al socket per chiedere alla prima di mostrare la finestra.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private static readonly string LockPath = Path.Combine(ConfigStore.DataDirectory, "instance.lock");
    private static readonly string SocketPath = Path.Combine(ConfigStore.DataDirectory, "instance.sock");

    private readonly FileStream _lock;
    private Socket? _listener;
    private CancellationTokenSource? _cts;

    private SingleInstance(FileStream lockFile) => _lock = lockFile;

    public static SingleInstance? TryAcquire()
    {
        try
        {
            Directory.CreateDirectory(ConfigStore.DataDirectory);
            var stream = new FileStream(LockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            return new SingleInstance(stream);
        }
        catch (IOException)
        {
            return null;
        }
    }

    public static void SignalExisting()
    {
        try
        {
            using var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            socket.Connect(new UnixDomainSocketEndPoint(SocketPath));
            socket.Send("show\n"u8);
        }
        catch (SocketException)
        {
        }
    }

    /// <summary>Ascolta le richieste delle altre istanze; <paramref name="show"/> viene chiamato da un thread di background.</summary>
    public void Listen(Action show)
    {
        if (_listener != null) return;
        try
        {
            if (File.Exists(SocketPath)) File.Delete(SocketPath);
            _listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            _listener.Bind(new UnixDomainSocketEndPoint(SocketPath));
            _listener.Listen(4);
        }
        catch (Exception ex) when (ex is SocketException or IOException)
        {
            _listener?.Dispose();
            _listener = null;
            return;
        }

        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        var listener = _listener;
        _ = Task.Run(async () =>
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    using var client = await listener.AcceptAsync(ct);
                    show();
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (SocketException)
                {
                }
            }
        }, ct);
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _listener?.Dispose();
        try
        {
            if (File.Exists(SocketPath)) File.Delete(SocketPath);
        }
        catch (IOException)
        {
        }
        _lock.Dispose();
    }
}
