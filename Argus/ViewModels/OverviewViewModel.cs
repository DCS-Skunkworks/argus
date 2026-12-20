using System.Threading.Tasks;
using Argus.Bios.Installer;
using Argus.Bios.Installer.Github;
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

    public bool IsUpdatesChecking => UpdatesState == UpdatesState.Checking;

    public bool IsUpToDate => UpdatesState == UpdatesState.UpToDate;

    public bool IsUpdateAvailable => UpdatesState == UpdatesState.Available;

    public bool IsUpdatesNotInstalled => UpdatesState == UpdatesState.NotInstalled;

    public bool IsCheckFailed => UpdatesState == UpdatesState.Failed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(IsUpdatesChecking),
        nameof(IsUpToDate),
        nameof(IsUpdateAvailable),
        nameof(IsUpdatesNotInstalled),
        nameof(IsCheckFailed)
    )]
    public partial UpdatesState UpdatesState { get; set; } = UpdatesState.Checking;

    [ObservableProperty]
    public partial string UpdatesTitle { get; set; } = "Checking for updates";

    [ObservableProperty]
    public partial string UpdatesText { get; set; } =
        "Argus is asking GitHub for the latest DCS-BIOS release.";

    private GithubReleaseResponse? _release;
    private BiosVersion? _installed;
    private bool _isInstalled;
    private bool _hasChecked;
    private bool _isCheckingUpdates;

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task Load()
    {
        OnPropertyChanged(nameof(Location));
        if (options.ApplicationOptions.Bios.DcsBiosPath is not { } path)
        {
            Show(DcsBiosState.NotFound, "Not installed");
            _isInstalled = false;
            _installed = null;
            RefreshUpdates();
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

        _isInstalled = current.Status != CurrentVersionStatus.ConfigFileNotFound;
        _installed = current.Data;
        RefreshUpdates();
    }

    [RelayCommand]
    private async Task CheckForUpdates()
    {
        _isCheckingUpdates = true;
        RefreshUpdates();
        _release = await installer.GetLatestRelease();
        _hasChecked = true;
        _isCheckingUpdates = false;
        RefreshUpdates();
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

    private void RefreshUpdates()
    {
        var update = new UpdateResponse(_installed?.Version, _release);
        if (!_isInstalled)
        {
            ShowUpdates(
                UpdatesState.NotInstalled,
                "DCS-BIOS is not installed",
                "Install it with setup to get updates."
            );
        }
        else if (_isCheckingUpdates)
        {
            ShowUpdates(
                UpdatesState.Checking,
                "Checking for updates",
                "Argus is asking GitHub for the latest DCS-BIOS release."
            );
        }
        else if (!_hasChecked)
        {
            ShowUpdates(
                UpdatesState.NotChecked,
                "Updates aren't checked automatically",
                "Check now, or turn on automatic checks in Settings."
            );
        }
        else if (update.Status == UpdateResponse.UpdateStatus.UnableToFetchLatestVersion)
        {
            ShowUpdates(
                UpdatesState.Failed,
                "Couldn't reach GitHub",
                "Argus couldn't get the latest DCS-BIOS release. Check your internet connection and try again."
            );
        }
        else if (
            _installed is { Type: VersionType.Stable }
            && update.Status == UpdateResponse.UpdateStatus.InstalledLatestVersion
        )
        {
            ShowUpdates(
                UpdatesState.UpToDate,
                $"DCS-BIOS v{update.LatestVersion} is the latest version",
                "You have the latest release installed."
            );
        }
        else
        {
            ShowUpdates(
                UpdatesState.Available,
                $"DCS-BIOS v{update.LatestVersion} is available",
                _installed switch
                {
                    { Type: VersionType.Stable } => $"You have v{_installed.Version} installed.",
                    { Type: VersionType.Nightly } =>
                        $"You have nightly v{_installed.Version} installed.",
                    { Type: VersionType.Local } => "You have a local build installed.",
                    _ => "Argus can't read which version you have.",
                }
            );
        }
    }

    private void ShowUpdates(UpdatesState state, string title, string text)
    {
        UpdatesTitle = title;
        UpdatesText = text;
        UpdatesState = state;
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

public enum UpdatesState
{
    NotChecked,
    Checking,
    UpToDate,
    Available,
    NotInstalled,
    Failed,
}
