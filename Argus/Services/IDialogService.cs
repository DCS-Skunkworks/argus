using System.Threading.Tasks;
using Argus.ViewModels.Dialogs;

namespace Argus.Services;

public interface IDialogService
{
    DialogViewModel? Current { get; }

    Task<bool> ShowInApp(DialogViewModel dialog);

    Task<bool> ShowInWindow(DialogViewModel dialog);
}
