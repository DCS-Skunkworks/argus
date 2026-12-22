using Services.Bios.Installer;
using Services.Core;

namespace Argus.ViewModels.Setup;

public static class VersionName
{
    public static string Of(Result<CurrentVersionStatus, BiosVersion> result)
    {
        return result.Data switch
        {
            { Type: VersionType.Stable } version => $"DCS-BIOS v{version.Version}",
            { Type: VersionType.Nightly } version => $"DCS-BIOS nightly v{version.Version}",
            { Type: VersionType.Local } => "DCS-BIOS local build",
            _ => "DCS-BIOS",
        };
    }
}
