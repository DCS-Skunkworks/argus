using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Argus.Bios.Installer;
using Argus.Core;
using Argus.Dcs;
using Argus.Options;
using Argus.Options.Bios;
using Argus.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Argus.ViewModels;

public partial class FindDcsViewModel(
    IOptions options,
    IDcsLocatorService locator,
    IBiosInstallerService installer,
    IFolderPickerService folderPicker
) : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(Title),
        nameof(Text),
        nameof(IsNone),
        nameof(IsCard),
        nameof(IsSeveral)
    )]
    public partial FindDcsState State { get; set; }

    [ObservableProperty]
    public partial List<DcsFolder> Folders { get; set; } = [];

    [ObservableProperty]
    public partial DcsFolder? Selected { get; set; }

    public bool IsNone => State == FindDcsState.None;

    public bool IsCard => State is FindDcsState.One or FindDcsState.Chosen;

    public bool IsSeveral => State == FindDcsState.Several;

    public string Title =>
        State switch
        {
            FindDcsState.None => "We couldn't find DCS",
            FindDcsState.One => "We found your DCS folder",
            FindDcsState.Several => "Which DCS folder do you use?",
            FindDcsState.Chosen => "Your DCS folder",
            _ => throw new ArgumentOutOfRangeException(nameof(State)),
        };

    public string Text =>
        State switch
        {
            FindDcsState.None =>
                "DCS keeps your settings in a folder inside Saved Games. Choose it and Argus will install DCS-BIOS there.",
            FindDcsState.One or FindDcsState.Chosen =>
                "Argus will install DCS-BIOS in this folder. If you play from another folder, choose it instead.",
            FindDcsState.Several =>
                "Argus found more than one DCS folder. Pick the one you play with. You can change it later in Settings.",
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

        var saved = options.ApplicationOptions.Bios.DcsPath;
        if (saved is not null && !paths.Contains(saved))
        {
            await Choose(saved);
            return;
        }

        Folders = found;
        Selected = found.Find(f => f.Path == saved) ?? found.FirstOrDefault();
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
        var path = await folderPicker.PickFolder("Choose your DCS Saved Games folder");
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
        State = FindDcsState.Chosen;
    }

    private async Task<DcsFolder> Describe(string path, bool isSuggested)
    {
        var result = await installer.GetCurrentVersion(
            new BiosOptions { DcsPath = path }.DcsBiosPath!
        );
        return new DcsFolder(
            path,
            Status(result),
            result.Status != CurrentVersionStatus.ConfigFileNotFound,
            isSuggested
        );
    }

    private static string Status(Result<CurrentVersionStatus, BiosVersion> result)
    {
        return (result.Status, result.Data) switch
        {
            (CurrentVersionStatus.Success, { Type: VersionType.Stable } version) =>
                $"DCS-BIOS v{version.Version} installed",
            (CurrentVersionStatus.Success, { Type: VersionType.Nightly } version) =>
                $"DCS-BIOS nightly v{version.Version} installed",
            (CurrentVersionStatus.Success, { Type: VersionType.Local }) =>
                "DCS-BIOS local build installed",
            (CurrentVersionStatus.ConfigFileNotFound, _) => "DCS-BIOS is not installed",
            (CurrentVersionStatus.VersionLineNotFound or CurrentVersionStatus.InvalidVersion, _) =>
                "DCS-BIOS installed, unknown version",
            _ => throw new ArgumentOutOfRangeException(nameof(result)),
        };
    }
}

public enum FindDcsState
{
    None,
    One,
    Several,
    Chosen,
}

public record DcsFolder(string Path, string Status, bool IsInstalled, bool IsSuggested);
