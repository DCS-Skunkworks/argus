using System.Threading.Tasks;
using Services.Core;

namespace Argus.Services;

public interface IAppUpdateService
{
    string InstalledVersion { get; }

    void SetEnabled(bool isEnabled);

    Task<Result<AppUpdateStatus, string>> Check();
}

public enum AppUpdateStatus
{
    Found,
    UpToDate,
    Failed,
}
