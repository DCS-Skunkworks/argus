using System.Threading.Tasks;
using Argus.Bios.Installer;
using Argus.Options;
using Argus.Services;
using Argus.ViewModels.Setup;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Argus.ViewModels;

public partial class OverviewViewModel(
    IOptions options,
    IBiosInstallerService installer,
    IFolderService folderService,
    SetupViewModel setup
) : ViewModelBase
{
    public SetupViewModel Setup { get; } = setup;

    public string? Location => options.ApplicationOptions.Bios.DcsBiosPath;

    public bool IsChecking => State == DcsBiosState.Checking;

    public bool IsInstalled => State == DcsBiosState.Installed;

    public bool IsNotFound => State == DcsBiosState.NotFound;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChecking), nameof(IsInstalled), nameof(IsNotFound))]
    public partial DcsBiosState State { get; set; } = DcsBiosState.Checking;

    [ObservableProperty]
    public partial string Version { get; set; } = "";

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task Load()
    {
        OnPropertyChanged(nameof(Location));
        if (options.ApplicationOptions.Bios.DcsBiosPath is not { } path)
        {
            Show(DcsBiosState.NotFound, "Not installed");
            return;
        }

        State = DcsBiosState.Checking;
        var current = await installer.GetCurrentVersion(path);
        switch (current.Status)
        {
            case CurrentVersionStatus.Success:
                Show(DcsBiosState.Installed, VersionText(current.Data));
                break;
            case CurrentVersionStatus.ConfigFileNotFound:
                Show(DcsBiosState.NotFound, "Not installed");
                break;
            case CurrentVersionStatus.VersionLineNotFound:
            case CurrentVersionStatus.InvalidVersion:
                Show(DcsBiosState.Installed, "Unknown version");
                break;
        }
    }

    [RelayCommand]
    private Task OpenFolder()
    {
        return folderService.OpenFolder(Location!);
    }

    private void Show(DcsBiosState state, string version)
    {
        Version = version;
        State = state;
    }

    private static string VersionText(BiosVersion? version)
    {
        return version switch
        {
            { Type: VersionType.Stable } => $"v{version.Version}",
            { Type: VersionType.Nightly } => $"Nightly v{version.Version}",
            { Type: VersionType.Local } => "Local build",
            _ => "Unknown version",
        };
    }
}

public enum DcsBiosState
{
    Checking,
    Installed,
    NotFound,
}
