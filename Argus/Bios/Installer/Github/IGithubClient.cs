using System.Threading.Tasks;

namespace Argus.Bios.Installer.Github;

public interface IGithubClient
{
    Task<GithubReleaseResponse?> GetLatestRelease();
    Task<bool> DownloadRelease(string assetUrl, string path);
}
