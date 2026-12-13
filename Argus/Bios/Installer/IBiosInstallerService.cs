using System.Threading.Tasks;
using Argus.Bios.Installer.Github;

namespace Argus.Bios.Installer;

public interface IBiosInstallerService
{
    Task<UpdateResponse> CheckForUpdates();
    Task DownloadAndInstall(GithubReleaseResponse release);
}
