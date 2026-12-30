using System;
using Argus.Options.Bios;

namespace Argus.Options;

public class ApplicationOptions
{
    public const int CurrentSetupVersion = 2;

    public BiosOptions Bios { get; set; } = new();
    public Theme Theme { get; set; } = Theme.System;
    public string? Language { get; set; }
    public bool CheckForBiosUpdates { get; set; } = true;
    public bool CheckForAppUpdates { get; set; } = true;
    public int CompletedSetupVersion { get; set; }
    public bool IsTelemetryEnabled { get; set; } = true;
    public Guid? TelemetryId { get; set; }
}
