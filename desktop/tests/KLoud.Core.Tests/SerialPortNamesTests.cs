using KLoud.Core.Device;

namespace KLoud.Core.Tests;

public class SerialPortNamesTests
{
    [Fact]
    public void Windows_SortsComPortsNumerically()
    {
        var ports = DeviceConnection.FilterPortNames(["COM10", "COM3", "COM3", "COM7"], macOS: false);
        Assert.Equal(["COM3", "COM7", "COM10"], ports);
    }

    [Fact]
    public void MacOS_KeepsOnlyCalloutPortsAndPutsKLoudFirst()
    {
        var ports = DeviceConnection.FilterPortNames(
        [
            "/dev/tty.K-Loud",
            "/dev/cu.Bluetooth-Incoming-Port",
            "/dev/cu.debug-console",
            "/dev/cu.usbserial-110",
            "/dev/cu.K-Loud",
            "/dev/tty.usbserial-110",
        ], macOS: true);

        Assert.Equal(["/dev/cu.K-Loud", "/dev/cu.usbserial-110"], ports);
    }
}
