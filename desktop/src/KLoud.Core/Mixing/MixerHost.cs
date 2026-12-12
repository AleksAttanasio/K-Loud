using System.Collections.Concurrent;
using System.Diagnostics;

namespace KLoud.Core.Mixing;

/// <summary>
/// Esegue il <see cref="Mixer"/> su un thread MTA dedicato: gli oggetti COM di
/// Core Audio vengono creati e usati sempre dallo stesso thread, e tutti gli
/// eventi (device, UI, timer) sono serializzati senza lock.
/// </summary>
public sealed class MixerHost : IDisposable
{
    public static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(250);

    private readonly BlockingCollection<Action<Mixer>> _queue = new();
    private readonly Func<Mixer> _factory;
    private Thread? _thread;

    public MixerHost(Func<Mixer> factory) => _factory = factory;

    /// <summary>Chiamato sul thread del mixer appena creato (per agganciare gli eventi).</summary>
    public event Action<Mixer>? Created;

    public void Start()
    {
        if (_thread != null) return;
        _thread = new Thread(Run) { IsBackground = true, Name = "K-Loud mixer" };
        if (OperatingSystem.IsWindows()) _thread.SetApartmentState(ApartmentState.MTA);
        _thread.Start();
    }

    public void Post(Action<Mixer> action)
    {
        try
        {
            _queue.Add(action);
        }
        catch (InvalidOperationException)
        {
            // Host in chiusura.
        }
    }

    public Task<T> InvokeAsync<T>(Func<Mixer, T> func)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Post(m =>
        {
            try
            {
                tcs.SetResult(func(m));
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        return tcs.Task;
    }

    public void Dispose()
    {
        _queue.CompleteAdding();
        _thread?.Join(TimeSpan.FromSeconds(3));
        _queue.Dispose();
    }

    private void Run()
    {
        using var mixer = _factory();
        Created?.Invoke(mixer);

        var clock = Stopwatch.StartNew();
        var nextTick = TimeSpan.Zero;
        while (!_queue.IsCompleted)
        {
            var wait = nextTick - clock.Elapsed;
            if (wait < TimeSpan.Zero) wait = TimeSpan.Zero;

            if (_queue.TryTake(out var action, wait)) Safe(() => action(mixer));

            if (clock.Elapsed >= nextTick)
            {
                Safe(mixer.Tick);
                nextTick = clock.Elapsed + TickInterval;
            }
        }
    }

    private static void Safe(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            // Un errore audio transitorio non deve fermare il mixer.
            Debug.WriteLine($"K-Loud mixer error: {ex}");
        }
    }
}
