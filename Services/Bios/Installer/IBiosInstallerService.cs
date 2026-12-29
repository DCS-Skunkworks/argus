using System;
using System.IO;
using System.Threading.Tasks;
using Services.Bios.Installer.Github;
using Services.Core;

namespace Services.Bios.Installer;

/// <summary>
/// Service for installing DCS-BIOS.
/// </summary>
public interface IBiosInstallerService
{
    /// <summary>
    /// Gets the latest DCS-BIOS release.
    /// </summary>
    Task<GithubReleaseResponse?> GetLatestRelease();

    /// <summary>
    /// Gets the currently-installed DCS-BIOS version.
    /// </summary>
    /// <param name="dcsBiosPath">The path of the user's DCS-BIOS install</param>
    Task<Result<CurrentVersionStatus, BiosVersion>> GetCurrentVersion(string dcsBiosPath);

    /// <summary>
    /// Downloads a DCS-BIOS release from GitHub.
    /// </summary>
    /// <param name="release">The release to download</param>
    Task<Result<DownloadStatus, string>> Download(GithubReleaseResponse release);

    /// <summary>
    /// Installs a DCS-BIOS download.
    /// </summary>
    /// <param name="dcsBiosFile">The path to the DCS-BIOS zip file</param>
    /// <param name="installDcsBiosPath">The path to unpack and install the zip file</param>
    /// <exception cref="NotSupportedException">A file path contains an invalid format</exception>
    /// <exception cref="DirectoryNotFoundException"></exception>
    /// <exception cref="FileNotFoundException"><paramref name="dcsBiosFile"/> could not be found</exception>
    /// <exception cref="PathTooLongException">One of the file paths is too long</exception>
    /// <exception cref="UnauthorizedAccessException">The user does not have permission to complete one of the file actions</exception>
    /// <exception cref="IOException"></exception>
    /// <exception cref="InvalidDataException"><paramref name="dcsBiosFile"/> could not be read as a zip file</exception>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="FormatException">The Export.lua format was invalid</exception>
    Task Install(string dcsBiosFile, string installDcsBiosPath);

    /// <summary>
    /// Uninstalls DCS-BIOS.
    /// </summary>
    /// <param name="dcsBiosPath">The DCS-BIOS path to uninstall</param>
    /// <exception cref="PathTooLongException">The file path was too long</exception>
    /// <exception cref="UnauthorizedAccessException">The user does not have permissions to delete the provided folder</exception>
    /// <exception cref="FormatException">The Export.lua format was invalid</exception>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="IOException"></exception>
    /// <exception cref="NotSupportedException"><paramref name="dcsBiosPath"/> format is invalid</exception>
    Task Uninstall(string dcsBiosPath);
}

/// <summary>
/// A DCS-BIOS version.
/// </summary>
/// <param name="Version">The base version number</param>
/// <param name="Type">The release type</param>
public record BiosVersion(System.Version Version, VersionType Type);

/// <summary>
/// A type of DCS-BIOS version.
/// </summary>
public enum VersionType
{
    /// <summary>
    /// Stable release.
    /// </summary>
    Stable,

    /// <summary>
    /// Nightly release.
    /// </summary>
    Nightly,

    /// <summary>
    /// Local git clone setup.
    /// </summary>
    Local,
}

/// <summary>
/// The installation status.
/// </summary>
public enum InstallStatus
{
    /// <summary>
    /// The installation was successful.
    /// </summary>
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

/// <summary>
/// The status of fetching the current version.
/// </summary>
public enum CurrentVersionStatus
{
    /// <summary>
    /// The version was fetched successfully.
    /// </summary>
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

/// <summary>
/// The status of downloading a release.
/// </summary>
public enum DownloadStatus
{
    /// <summary>
    /// The release was downloaded successfully.
    /// </summary>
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

/// <summary>
/// The status of uninstalling a release.
/// </summary>
public enum UninstallStatus
{
    /// <summary>
    /// The release was uninstalled successfully.
    /// </summary>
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
