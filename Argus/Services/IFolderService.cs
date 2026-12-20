using System.Threading.Tasks;

namespace Argus.Services;

public interface IFolderService
{
    Task<string?> PickFolder(string title);
    Task OpenFolder(string path);
}
