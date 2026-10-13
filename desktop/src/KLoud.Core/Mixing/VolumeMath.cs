using KLoud.Core.Config;

namespace KLoud.Core.Mixing;

/// <summary>Calcolo del nuovo volume a partire dagli scatti dell'encoder.</summary>
public static class VolumeMath
{
    /// <summary>
    /// Moltiplicatore in base al tempo trascorso dall'evento precedente dello
    /// stesso encoder: il device aggrega gli scatti ogni ~20 ms, quindi eventi
    /// ravvicinati indicano una rotazione veloce.
    /// </summary>
    public static double AccelerationFactor(TimeSpan sinceLast) => sinceLast.TotalMilliseconds switch
    {
        < 40 => 4,
        < 80 => 2.5,
        < 150 => 1.5,
        _ => 1,
    };

    /// <param name="current">Volume attuale 0..1.</param>
    /// <returns>Nuovo volume 0..1.</returns>
    public static float Apply(float current, int delta, ChannelConfig config, TimeSpan sinceLast)
    {
        if (config.Invert) delta = -delta;
        var factor = config.Acceleration ? AccelerationFactor(sinceLast) : 1;
        var next = current + delta * config.StepPercent * factor / 100.0;
        return (float)Math.Clamp(Math.Round(next, 3), 0, 1);
    }

    public static int ToPercent(float volume) => (int)Math.Round(Math.Clamp(volume, 0f, 1f) * 100);
}
