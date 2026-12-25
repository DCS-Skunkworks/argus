using Microsoft.Extensions.Logging;
using Services.Hardware.Devices.Virpil;
using ConnectToVirpilDeviceResult = Services.Core.Result<
    Services.Hardware.Devices.IHidDeviceFactory.ConnectToVirpilDeviceStatus,
    Services.Hardware.Devices.Virpil.IVirpilDevice
>;

namespace Services.Hardware.Devices;

internal class HidDeviceFactory(HidService hidService, ILoggerFactory loggerFactory)
    : IHidDeviceFactory
{
    public ConnectToVirpilDeviceResult ConnectToVirpilDevice(in HidDiscriminator discriminator)
    {
        if (!hidService.TryGetConnectedDevice(discriminator, out var device))
        {
            return ConnectToVirpilDeviceResult.Fail(
                IHidDeviceFactory.ConnectToVirpilDeviceStatus.DeviceNotConnected
            );
        }

        if (!device.TryOpen(out var stream))
        {
            return ConnectToVirpilDeviceResult.Fail(
                IHidDeviceFactory.ConnectToVirpilDeviceStatus.ErrorOpeningConnection
            );
        }

        var virpilDevice = new VirpilDevice(stream, loggerFactory.CreateLogger<VirpilDevice>());

        return ConnectToVirpilDeviceResult.Success(virpilDevice);
    }
}
