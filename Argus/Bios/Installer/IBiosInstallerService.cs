using System.Threading.Tasks;
using Argus.Bios.Installer.Github;
using Argus.Core;

namespace Argus.Bios.Installer;

public interface IBiosInstallerService
{
    Task<GithubReleaseResponse?> GetLatestRelease();
    Task<Result<CurrentVersionStatus, BiosVersion>> GetCurrentVersion();
    Task<Result<DownloadStatus, string>> Download(GithubReleaseResponse release);
    Task<InstallStatus> Install(string downloadPath);
}

public record BiosVersion(System.Version Version, VersionType Type);

public enum VersionType
{
    Stable,
    Nightly,
    Local,
}

public enum InstallStatus
{
    Success,

    /// <summary>
    /// The DCS-BIOS path has not been configured.
    /// </summary>
    DcsBiosPathNotConfigured,

    /// <summary>
    /// The download directory did not contain a DCS-BIOS download
    /// </summary>
    DownloadDirectoryEmpty,

    /// <summary>
    /// The Export.lua file contained a sentinel start string, but no sentinel end string.
    /// </summary>
    InvalidExportLuaFormat,
}

public enum CurrentVersionStatus
{
    Success,

    /// <summary>
    /// The DCS-BIOS path has not been configured.
    /// </summary>
    DcsBiosPathNotConfigured,

    /// <summary>
    /// The configured DCS-BIOS path does not contain a config file.
    /// </summary>
    ConfigFileNotFound,

    /// <summary>
    /// The DCS-BIOS config file does not contain a version line.
    /// </summary>
    VersionLineNotFound,

    /// <summary>
    /// Failed to parse the version in the DCS-BIOS config file.
    /// </summary>
    InvalidVersion,
}

public enum DownloadStatus
{
    Success,

    /// <summary>
    /// The release object did not have a valid DCS-BIOS release asset.
    /// </summary>
    AssetNotFound,

    /// <summary>
    /// The asset was unable to be downloaded.
    /// </summary>
    DownloadFailed,
}
