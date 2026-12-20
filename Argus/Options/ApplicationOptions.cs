using Argus.Options.Bios;

namespace Argus.Options;

public class ApplicationOptions
{
    public const int CurrentSetupVersion = 1;

    public BiosOptions Bios { get; set; } = new();
    public Theme Theme { get; set; } = Theme.System;
    public int CompletedSetupVersion { get; set; }
}
