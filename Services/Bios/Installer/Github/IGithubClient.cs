using System.Threading.Tasks;

namespace Services.Bios.Installer.Github;

public interface IGithubClient
{
    Task<GithubReleaseResponse?> GetLatestRelease(bool prerelease = false);

    /// <summary>
    /// Downloads a GitHub release.
    /// </summary>
    /// <param name="assetUrl">The asset to download</param>
    /// <param name="path">The path to download the asset to</param>
    /// <param name="fileName">The name of the asset when downloaded</param>
    Task<string?> DownloadRelease(string assetUrl, string path, string fileName);
}
