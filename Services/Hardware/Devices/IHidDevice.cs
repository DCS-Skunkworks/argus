using System;

namespace Services.Hardware.Devices;

/// <summary>
/// An HID device.
/// </summary>
public interface IHidDevice : IDisposable
{
    /// <summary>
    /// Closes an existing open connection with the HID device.
    /// </summary>
    void CloseConnection();

    /// <summary>
    /// Fires when an open connection with the device is closed through an action other than <see cref="CloseConnection"/>
    /// (such as a user disconnecting the device).
    /// </summary>
    event EventHandler OnConnectionPrematurelyClosed;
}
