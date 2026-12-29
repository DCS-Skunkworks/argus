using Microsoft.Extensions.Logging.Abstractions;
using Services.Hardware;
using Services.Hardware.Devices;
using Services.Hardware.Devices.Virpil;

namespace ArgusTests.Hardware;

[SkipInCi]
public class HidServiceIntegrationTests
{
    [Fact]
    public void Test_SetLed()
    {
        var service = new HidService(NullLoggerFactory.Instance);

        service.OnHidDeviceConnected += ServiceOnOnHidDeviceConnected;
        service.OnHidDeviceDisconnected += ServiceOnOnHidDeviceDisconnected;

        service.Monitor();

        var devices = service.Devices(IVirpilDevice.Vid, 0x0259);

        var d = devices.SingleOrDefault();

        Assert.SkipWhen(d is null, "Virpil Control Panel 1 not connected");

        var (result, device) = service.DeviceFactory.ConnectToVirpilDevice(d);

        Assert.Equal(IHidDeviceFactory.ConnectToVirpilDeviceStatus.Success, result);

        device!.SetLed(BoardType.OnBoard, 1, LedPower.Full, LedPower.Zero, LedPower.Zero);

        device!.SetLed(BoardType.OnBoard, 2, LedPower.Zero, LedPower.Full, LedPower.Zero);
    }

    [Fact]
    public void Test_SetLed_Failed_ClosedConnection()
    {
        var service = new HidService(NullLoggerFactory.Instance);

        service.OnHidDeviceConnected += ServiceOnOnHidDeviceConnected;
        service.OnHidDeviceDisconnected += ServiceOnOnHidDeviceDisconnected;

        service.Monitor();

        var devices = service.Devices(IVirpilDevice.Vid, IVirpilDevice.ControlPanel1Pids.Single());

        var d = devices.SingleOrDefault();

        Assert.SkipWhen(d is null, "Virpil Control Panel 1 not connected");

        var (result, device) = service.DeviceFactory.ConnectToVirpilDevice(d);

        Assert.Equal(IHidDeviceFactory.ConnectToVirpilDeviceStatus.Success, result);

        device!.CloseConnection();

        Assert.Throws<ObjectDisposedException>(() =>
            device.SetLed(BoardType.OnBoard, 1, LedPower.Full, LedPower.Zero, LedPower.Zero)
        );
    }

    [Fact]
    public void Test_SetLed_Failed_DisposedConnection()
    {
        var service = new HidService(NullLoggerFactory.Instance);

        service.OnHidDeviceConnected += ServiceOnOnHidDeviceConnected;
        service.OnHidDeviceDisconnected += ServiceOnOnHidDeviceDisconnected;

        service.Monitor();

        var devices = service.Devices(IVirpilDevice.Vid, IVirpilDevice.ControlPanel1Pids.Single());

        var d = devices.SingleOrDefault();

        Assert.SkipWhen(d is null, "Virpil Control Panel 1 not connected");

        var (result, device) = service.DeviceFactory.ConnectToVirpilDevice(d);

        Assert.Equal(IHidDeviceFactory.ConnectToVirpilDeviceStatus.Success, result);

        device!.Dispose();

        Assert.Throws<ObjectDisposedException>(() =>
            device.SetLed(BoardType.OnBoard, 1, LedPower.Full, LedPower.Zero, LedPower.Zero)
        );
    }

    [Fact]
    public void Test_SetDefault()
    {
        var service = new HidService(NullLoggerFactory.Instance);

        service.OnHidDeviceConnected += ServiceOnOnHidDeviceConnected;
        service.OnHidDeviceDisconnected += ServiceOnOnHidDeviceDisconnected;

        service.Monitor();

        var devices = service.Devices(IVirpilDevice.Vid, 0x0259);

        var d = devices.SingleOrDefault();

        Assert.SkipWhen(d is null, "Virpil Control Panel 1 not connected");

        var (result, device) = service.DeviceFactory.ConnectToVirpilDevice(d);

        Assert.Equal(IHidDeviceFactory.ConnectToVirpilDeviceStatus.Success, result);

        device!.SetDefault();
    }

    private static void ServiceOnOnHidDeviceDisconnected(
        object? sender,
        HidDeviceDisconnectedEventArgs e
    )
    {
        Console.WriteLine($"X disconnected: {e.Discriminator}");
    }

    private static void ServiceOnOnHidDeviceConnected(object? sender, HidDeviceConnectedEventArgs e)
    {
        Console.WriteLine($"O    connected: {e.Discriminator}");
    }
}
