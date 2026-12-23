using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using RentADeveloper.ResXLocalization;

namespace Argus.Services;

public class FolderService : IFolderService
{
    private static Window? MainWindow =>
        (
            Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime
        )?.MainWindow;

    public async Task<string?> PickFolder(ResourceKey title)
    {
        if (MainWindow is not { } window)
        {
            return null;
        }

        var folders = await window.StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions { Title = Localizer.Current.Get(title) }
        );
        return folders.FirstOrDefault()?.TryGetLocalPath();
    }

    public async Task OpenFolder(string path)
    {
        if (MainWindow is not { } window)
        {
            return;
        }

        await window.Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(path));
    }
}
