using System.IO;
using System.Threading.Tasks;

namespace Services.Bios.Installer.Github;

public interface IGithubClient
{
    Task<GithubReleaseResponse?> GetLatestRelease(bool prerelease = false);

    /// <summary>
    /// Downloads a GitHub release.
    /// </summary>
    /// <param name="assetUrl">The asset to download</param>
    /// <returns>Stream of the release contents</returns>
    Task<Stream?> DownloadRelease(string assetUrl);
}
