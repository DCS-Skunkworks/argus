using System.Threading.Tasks;
using Argus.ViewModels.Dialogs;
using Argus.Views.Dialogs;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Argus.Services;

public partial class DialogService : ObservableObject, IDialogService
{
    private static Window? MainWindow =>
        (
            Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime
        )?.MainWindow;

    [ObservableProperty]
    public partial DialogViewModel? Current { get; private set; }

    public async Task<bool> ShowInApp(DialogViewModel dialog)
    {
        if (Current is not null)
        {
            return false;
        }

        var result = new TaskCompletionSource<bool>();
        dialog.CloseRequested += accepted => result.TrySetResult(accepted);
        Current = dialog;
        var isAccepted = await result.Task;
        Current = null;
        return isAccepted;
    }

    public async Task<bool> ShowInWindow(DialogViewModel dialog)
    {
        if (MainWindow is not { } owner)
        {
            return false;
        }

        var window = new DialogWindow { DataContext = dialog };
        dialog.CloseRequested += accepted => window.Close(accepted);
        return await window.ShowDialog<bool>(owner);
    }
}
