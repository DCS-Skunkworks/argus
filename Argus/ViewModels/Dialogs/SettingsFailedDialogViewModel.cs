using System.IO;
using System.Threading.Tasks;
using Argus.Localization;
using Argus.Options;
using Argus.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Argus.ViewModels.Dialogs;

public partial class SettingsFailedDialogViewModel(
    IWritableOptions options,
    IFolderService folderService
) : DialogViewModel(ShellKeys.SettingsFailed_Title)
{
    public override bool IsWarning => true;

    public string FilePath => options.FilePath;

    [ObservableProperty]
    public partial bool IsResetFailed { get; set; }

    [RelayCommand]
    private Task OpenFolder()
    {
        return folderService.OpenFolder(Path.GetDirectoryName(FilePath)!);
    }

    [RelayCommand]
    private void CloseApp()
    {
        Close(false);
    }

    [RelayCommand]
    private async Task Reset()
    {
        IsResetFailed = false;
        if (await options.Reset())
        {
            Close(true);
        }
        else
        {
            IsResetFailed = true;
        }
    }
}
