using System.Threading.Tasks;
using Services.Bios.Installer.Github;
using Services.Core;

namespace Services.Bios.Installer;

public interface IBiosInstallerService
{
    Task<GithubReleaseResponse?> GetLatestRelease();
    Task<Result<CurrentVersionStatus, BiosVersion>> GetCurrentVersion(string dcsBiosPath);
    Task<Result<DownloadStatus, string>> Download(GithubReleaseResponse release);
    Task<InstallStatus> Install(string downloadPath, string installDcsBiosPath);
    Task<UninstallStatus> Uninstall(string dcsBiosPath);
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
    /// The download directory did not contain a DCS-BIOS download
    /// </summary>
    DownloadFileNotFound,

    /// <summary>
    /// The Export.lua file contained a sentinel start string, but no sentinel end string.
    /// </summary>
    InvalidExportLuaFormat,

    /// <summary>
    /// The volume to install to was not found.
    /// </summary>
    DirectoryNotFound,

    /// <summary>
    /// The user does not have permission to write to the specified install directory.
    /// </summary>
    UnauthorizedAccess,
}

public enum CurrentVersionStatus
{
    Success,

    /// <summary>
    /// The provided DCS-BIOS path does not contain a config file.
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

public enum UninstallStatus
{
    Success,

    /// <summary>
    /// The user does not have access to edit or delete the files in question.
    /// </summary>
    UnauthorizedAccess,

    /// <summary>
    /// DCS-BIOS was deleted, but Export.lua could not be cleaned up due to a sentinel string mismatch.
    /// </summary>
    InvalidExportLuaFormat,
}
