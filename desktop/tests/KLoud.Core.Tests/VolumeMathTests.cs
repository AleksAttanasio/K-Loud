using KLoud.Core.Config;
using KLoud.Core.Mixing;

namespace KLoud.Core.Tests;

public class VolumeMathTests
{
    private static readonly TimeSpan Slow = TimeSpan.FromSeconds(1);

    [Fact]
    public void Applies_step_per_detent()
    {
        var cfg = new ChannelConfig { StepPercent = 2, Acceleration = false };
        Assert.Equal(0.56f, VolumeMath.Apply(0.50f, 3, cfg, Slow), 3);
        Assert.Equal(0.46f, VolumeMath.Apply(0.50f, -2, cfg, Slow), 3);
    }

    [Fact]
    public void Clamps_between_zero_and_one()
    {
        var cfg = new ChannelConfig { StepPercent = 10, Acceleration = false };
        Assert.Equal(1f, VolumeMath.Apply(0.95f, 5, cfg, Slow));
        Assert.Equal(0f, VolumeMath.Apply(0.05f, -5, cfg, Slow));
    }

    [Fact]
    public void Inverts_direction()
    {
        var cfg = new ChannelConfig { StepPercent = 5, Acceleration = false, Invert = true };
        Assert.Equal(0.45f, VolumeMath.Apply(0.5f, 1, cfg, Slow), 3);
    }

    [Fact]
    public void Accelerates_only_fast_rotation()
    {
        var cfg = new ChannelConfig { StepPercent = 2, Acceleration = true };
        Assert.Equal(0.52f, VolumeMath.Apply(0.5f, 1, cfg, Slow), 3);
        Assert.Equal(0.58f, VolumeMath.Apply(0.5f, 1, cfg, TimeSpan.FromMilliseconds(20)), 3);
    }

    [Theory]
    [InlineData(10, 4)]
    [InlineData(60, 2.5)]
    [InlineData(100, 1.5)]
    [InlineData(500, 1)]
    public void Acceleration_factor_depends_on_interval(int ms, double expected) =>
        Assert.Equal(expected, VolumeMath.AccelerationFactor(TimeSpan.FromMilliseconds(ms)));

    [Fact]
    public void Converts_to_percent() => Assert.Equal(38, VolumeMath.ToPercent(0.384f));
}
