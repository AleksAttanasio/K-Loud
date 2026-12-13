using KLoud.Core.Device;
using Xunit;

namespace KLoud.Core.Tests;

public class SerialScanTests
{
    [Fact]
    public void PauseIsCountedAndReleasedOnce()
    {
        Assert.False(SerialScan.IsPaused);
        var a = SerialScan.Pause();
        var b = SerialScan.Pause();
        a.Dispose();
        a.Dispose(); // un secondo Dispose non deve sbloccare la pausa dell'altro
        Assert.True(SerialScan.IsPaused);
        b.Dispose();
        Assert.False(SerialScan.IsPaused);
    }
}
