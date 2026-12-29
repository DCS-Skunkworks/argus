using System.Collections.Generic;

namespace Services.Hardware.Devices.Virpil;

/// <summary>
/// A Virpil device.
/// </summary>
public interface IVirpilDevice : IHidDevice
{
    /// <summary>
    /// Virpil Vendor Id.
    /// </summary>
    public const ushort Vid = 0x3344;

    /// <summary>
    /// Known Product Ids for the Control Panel 1.
    /// </summary>
    public static readonly HashSet<ushort> ControlPanel1Pids = [0x0259];

    /// <summary>
    /// Known Product Ids for the Control Panel 2.
    /// </summary>
    public static readonly HashSet<ushort> ControlPanel2Pids = [0x025B, 0x825B];

    /// <summary>
    /// Known Product Ids for the Throttle CM2.
    /// </summary>
    public static readonly HashSet<ushort> ThrottleCm2Pids = [0x8193];

    /// <summary>
    /// Known Product Ids for the Throttle CM3.
    /// </summary>
    public static readonly HashSet<ushort> ThrottleCm3Pids = [0x0194, 0x8194];

    /// <summary>
    /// Sends a command to set an LED.
    /// </summary>
    /// <param name="boardType">The type of the board</param>
    /// <param name="ledNumber">The LED number to set (1-20)</param>
    /// <param name="red">The red LED power</param>
    /// <param name="green">The green LED power</param>
    /// <param name="blue">The blue LED power</param>
    SendCommandStatus SetLed(
        BoardType boardType,
        int ledNumber,
        LedPower red,
        LedPower green,
        LedPower blue
    );

    /// <summary>
    /// Sets the LEDs to their default setting.
    /// </summary>
    SetDefaultStatus SetDefault();

    /// <summary>
    /// The status of sending a command.
    /// </summary>
    enum SendCommandStatus
    {
        /// <summary>
        /// The command was sent successfully.
        /// </summary>
        Success,

        /// <summary>
        /// The provided LED number was out of the valid range (1-20).
        /// </summary>
        LedNumberOutOfRange,

        /// <summary>
        /// The command was not sent as the connection to the device was closed.
        /// </summary>
        DeviceClosed,

        /// <summary>
        /// An error occurred while attempting to send the command.
        /// </summary>
        UnknownError,
    }

    /// <summary>
    /// The status of sending a default command.
    /// </summary>
    enum SetDefaultStatus
    {
        /// <summary>
        /// The command was sent successfully.
        /// </summary>
        Success,

        /// <summary>
        /// The command was not sent as the connection to the device was closed.
        /// </summary>
        DeviceClosed,

        /// <summary>
        /// An error occurred while attempting to send the command.
        /// </summary>
        UnknownError,
    }
}
