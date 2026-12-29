using System.IO;
using System.Threading.Tasks;

namespace Services.Bios.Installer.Github;

/// <summary>
/// A client for fetching data from GitHub.
/// </summary>
public interface IGithubClient
{
    /// <summary>
    /// Get the latest release from GitHub.
    /// </summary>
    /// <param name="prerelease">Whether to include prereleases</param>
    Task<GithubReleaseResponse?> GetLatestRelease(bool prerelease = false);

    /// <summary>
    /// Downloads a GitHub release.
    /// </summary>
    /// <param name="assetUrl">The asset to download</param>
    /// <returns>Stream of the release contents</returns>
    Task<Stream?> DownloadRelease(string assetUrl);
}
