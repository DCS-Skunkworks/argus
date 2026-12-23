using System.Threading.Tasks;
using RentADeveloper.ResXLocalization;

namespace Argus.Services;

public interface IFolderService
{
    Task<string?> PickFolder(ResourceKey title);
    Task OpenFolder(string path);
}
