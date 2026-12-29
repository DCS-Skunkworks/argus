namespace Services.Hardware.Devices.Virpil;

/// <summary>
/// A Virpil board type.
/// </summary>
public enum BoardType
{
    /// <summary>
    /// LEDs which are part of a board that is directly attached to the target board (e.g. a joystick).
    /// </summary>
    AddBoard,

    /// <summary>
    /// LEDs which are on the board that is directly connected to USB.
    /// </summary>
    OnBoard,

    /// <summary>
    /// LEDs which are on a slave board connected to a parent board which is directly connected to USB.
    /// </summary>
    SlaveBoard,

    /// <summary>
    /// LEDs used by boards such as the Alpha Prime (why? who knows!).
    /// </summary>
    ExtraBoard,
}
