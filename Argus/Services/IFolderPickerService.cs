using System.Threading.Tasks;

namespace Argus.Services;

public interface IFolderPickerService
{
    Task<string?> PickFolder(string title);
}
