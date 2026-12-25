using Microsoft.Extensions.Logging.Abstractions;
using Services.Hardware;
using Services.Hardware.Devices;
using Services.Hardware.Devices.Virpil;

namespace ArgusTests.Hardware;

[SkipInCi]
public class HidServiceIntegrationTests
{
    [Fact]
    public void Test()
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

        var sendResult = device!.SendCommand(
            BoardType.OnBoard,
            1,
            LedPower.Full,
            LedPower.Zero,
            LedPower.Zero
        );

        Assert.Equal(IVirpilDevice.SendCommandStatus.Success, sendResult);
    }

    [Fact]
    public void TestClosedConnection()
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

        var sendResult = device.SendCommand(
            BoardType.OnBoard,
            1,
            LedPower.Full,
            LedPower.Zero,
            LedPower.Zero
        );

        Assert.Equal(IVirpilDevice.SendCommandStatus.DeviceClosed, sendResult);
    }

    [Fact]
    public void TestDisposedConnection()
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

        using (device)
        {
            Console.WriteLine("used device");
        }

        var sendResult = device!.SendCommand(
            BoardType.OnBoard,
            1,
            LedPower.Full,
            LedPower.Zero,
            LedPower.Zero
        );

        Assert.Equal(IVirpilDevice.SendCommandStatus.DeviceClosed, sendResult);
    }

    private void ServiceOnOnHidDeviceDisconnected(object? sender, HidDeviceDisconnectedEventArgs e)
    {
        Console.WriteLine($"X disconnected: {e.Discriminator}");
    }

    private void ServiceOnOnHidDeviceConnected(object? sender, HidDeviceConnectedEventArgs e)
    {
        Console.WriteLine($"O    connected: {e.Discriminator}");
    }
}
