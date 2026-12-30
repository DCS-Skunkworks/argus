using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Argus.Localization;
using Argus.Options.Bios;
using Argus.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RentADeveloper.ResXLocalization;
using Services.Bios.Installer;
using Services.Dcs;

namespace Argus.ViewModels.Setup;

public partial class SetupFindDcsViewModel(
    IDcsLocatorService locator,
    IBiosInstallerService installer,
    IFolderService folderService
) : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(IsNone), nameof(IsCard), nameof(IsSeveral))]
    public partial FindDcsState State { get; set; }

    [ObservableProperty]
    public partial List<DcsFolder> Folders { get; set; } = [];

    [ObservableProperty]
    public partial DcsFolder? Selected { get; set; }

    public bool IsNone => State == FindDcsState.None;

    public bool IsCard => State == FindDcsState.One;

    public bool IsSeveral => State == FindDcsState.Several;

    public ResourceKey Title =>
        State switch
        {
            FindDcsState.None => SetupKeys.FindDcs_None_Title,
            FindDcsState.One => SetupKeys.FindDcs_Folder_Title,
            FindDcsState.Several => SetupKeys.FindDcs_Several_Title,
            _ => throw new ArgumentOutOfRangeException(nameof(State)),
        };

    public async Task Load()
    {
        var paths = locator.FindDcsUserFolders();
        var found = new List<DcsFolder>();
        foreach (var path in paths)
        {
            found.Add(await Describe(path, found.Count == 0 && paths.Count > 1));
        }

        Folders = found;
        Selected = found.FirstOrDefault();
        State = found.Count switch
        {
            0 => FindDcsState.None,
            1 => FindDcsState.One,
            _ => FindDcsState.Several,
        };
    }

    [RelayCommand]
    private async Task ChooseFolder()
    {
        var path = await folderService.PickFolder(CommonKeys.DcsFolder_Pick);
        if (path is null)
        {
            return;
        }

        await Choose(path);
    }

    private async Task Choose(string path)
    {
        var folder = await Describe(path, false);
        Folders = [folder];
        Selected = folder;
        State = FindDcsState.One;
    }

    private async Task<DcsFolder> Describe(string path, bool isRecommended)
    {
        var isInstalled = true;

        try
        {
            await installer.GetCurrentVersion(new BiosOptions { DcsPath = path }.DcsBiosPath!);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            isInstalled = false;
        }
        catch (Exception) { }

        return new DcsFolder(path, isInstalled, isRecommended);
    }
}

public enum FindDcsState
{
    None,
    One,
    Several,
}

public record DcsFolder(string Path, bool IsInstalled, bool IsRecommended);
