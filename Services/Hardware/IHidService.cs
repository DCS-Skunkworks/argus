using System;
using System.Collections.Generic;
using Services.Hardware.Devices;

namespace Services.Hardware;

public interface IHidService
{
    /// <summary>
    /// Factory used to construct and connect to HID devices.
    /// </summary>
    IHidDeviceFactory DeviceFactory { get; }

    /// <summary>
    /// Fires when a new HID device is connected to the system.
    /// </summary>
    event EventHandler<HidDeviceConnectedEventArgs> OnHidDeviceConnected;

    /// <summary>
    /// Fires when an HID device is disconnected from the system.
    /// </summary>
    event EventHandler<HidDeviceDisconnectedEventArgs> OnHidDeviceDisconnected;

    /// <summary>
    /// Begins monitoring and sending events.
    /// </summary>
    void Monitor();

    /// <summary>
    /// Lists connected devices matching the specified filters.
    /// </summary>
    /// <param name="vendorId">The device vendor id (null for all vendors)</param>
    /// <param name="productId">The device product id (null for all products)</param>
    /// <param name="serialNumber">The device serial number (null for all serials)</param>
    List<HidDiscriminator> Devices(
        ushort? vendorId = null,
        ushort? productId = null,
        string? serialNumber = null
    );
}

public class HidDeviceConnectedEventArgs(HidDiscriminator discriminator) : EventArgs
{
    /// <summary>
    /// The discriminator of the connected device.
    /// </summary>
    public HidDiscriminator Discriminator { get; } = discriminator;
}

public class HidDeviceDisconnectedEventArgs(HidDiscriminator discriminator) : EventArgs
{
    /// <summary>
    /// The discriminator of the disconnected device.
    /// </summary>
    public HidDiscriminator Discriminator { get; } = discriminator;
}
