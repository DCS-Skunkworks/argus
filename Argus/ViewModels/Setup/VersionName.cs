using Argus.Localization;
using RentADeveloper.ResXLocalization;
using Services.Bios.Installer;

namespace Argus.ViewModels.Setup;

public static class VersionName
{
    public static ResourceKey Key(BiosVersion? version)
    {
        return version switch
        {
            { Type: VersionType.Stable } => CommonKeys.Bios_Version_Stable,
            { Type: VersionType.Nightly } => CommonKeys.Bios_Version_Nightly,
            { Type: VersionType.Local } => CommonKeys.Bios_Version_Local,
            _ => CommonKeys.Bios_Version_Unknown,
        };
    }

    public static string? Text(BiosVersion? version)
    {
        return version is null ? null : $"v{version.Version}";
    }
}
