using System.IO.Abstractions;
using System.Threading.Tasks;

namespace Argus.Bios.Installer.Github;

public interface IGithubClient
{
    Task<GithubReleaseResponse?> GetLatestRelease();
    Task<IDirectoryInfo?> DownloadRelease(GithubReleaseResponse release);
}
