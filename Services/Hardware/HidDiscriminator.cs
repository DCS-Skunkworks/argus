namespace Services.Hardware;

/// <summary>
/// A semi-unique identifier for a hardware device.
/// </summary>
/// <param name="VendorId">The device vendor id</param>
/// <param name="ProductId">The device product id</param>
/// <param name="Name">The device name (if present)</param>
/// <param name="SerialNumber">The device serial number (if present)</param>
public record HidDiscriminator(
    ushort VendorId,
    ushort ProductId,
    string? Name,
    string? SerialNumber
);
