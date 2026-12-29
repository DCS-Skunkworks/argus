using Services.Core;
using Services.Hardware.Devices.Virpil;

namespace Services.Hardware.Devices;

/// <summary>
/// A factory for constructing HID devices.
/// </summary>
public interface IHidDeviceFactory
{
    /// <summary>
    /// Opens a connection to a Virpil device.
    /// </summary>
    /// <param name="discriminator">Discriminator of the device to connect to</param>
    Result<ConnectToVirpilDeviceStatus, IVirpilDevice> ConnectToVirpilDevice(
        in HidDiscriminator discriminator
    );

    /// <summary>
    /// The connection status.
    /// </summary>
    enum ConnectToVirpilDeviceStatus
    {
        /// <summary>
        /// Connection was opened successfully.
        /// </summary>
        Success,

        /// <summary>
        /// No device matching the discriminator was found.
        /// </summary>
        DeviceNotConnected,

        /// <summary>
        /// An error occurred while attempting to open the connection.
        /// </summary>
        ErrorOpeningConnection,
    }
}
