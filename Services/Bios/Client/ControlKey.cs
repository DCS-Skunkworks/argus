namespace Services.Bios.Client;

/// <summary>
/// A unique key for a DCS-BIOS control.
/// </summary>
/// <param name="ModuleName">The ID of the module containing the control</param>
/// <param name="Identifier">The control ID within the module</param>
public readonly record struct ControlKey(string ModuleName, string Identifier);
