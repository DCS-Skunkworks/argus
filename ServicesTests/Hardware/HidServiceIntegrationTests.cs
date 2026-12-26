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

        var sendResult = device!.SetLed(
            BoardType.OnBoard,
            1,
            LedPower.Full,
            LedPower.Zero,
            LedPower.Zero
        );

        Assert.Equal(IVirpilDevice.SendCommandStatus.Success, sendResult);

        var sendResult2 = device!.SetLed(
            BoardType.OnBoard,
            2,
            LedPower.Zero,
            LedPower.Full,
            LedPower.Zero
        );

        Assert.Equal(IVirpilDevice.SendCommandStatus.Success, sendResult2);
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

        var sendResult = device.SetLed(
            BoardType.OnBoard,
            1,
            LedPower.Full,
            LedPower.Zero,
            LedPower.Zero
        );

        Assert.Equal(IVirpilDevice.SendCommandStatus.DeviceClosed, sendResult);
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

        using (device)
        {
            Console.WriteLine("used device");
        }

        var sendResult = device!.SetLed(
            BoardType.OnBoard,
            1,
            LedPower.Full,
            LedPower.Zero,
            LedPower.Zero
        );

        Assert.Equal(IVirpilDevice.SendCommandStatus.DeviceClosed, sendResult);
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

        var sendResult = device!.SetDefault();

        Assert.Equal(IVirpilDevice.SetDefaultStatus.Success, sendResult);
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
