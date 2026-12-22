using System.Threading.Tasks;
using Argus.Options;
using Argus.Services;
using Argus.ViewModels.Setup;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Services.Bios.Installer;
using Services.Bios.Installer.Github;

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

    public bool IsUpdating => UpdatesState == UpdatesState.Updating;

    public bool IsUpdateFailed => UpdatesState == UpdatesState.UpdateFailed;

    public bool CanCheck =>
        !IsUpdatesNotInstalled && !IsUpdating && !IsUpdateAvailable && !CanRetryUpdate;

    public bool CanRetryUpdate => IsUpdateFailed && _updateError is { CanRetry: true };

    public string UpdateLabel =>
        _installed is { Type: VersionType.Stable } ? "Update DCS-BIOS" : "Replace DCS-BIOS";

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(IsUpdatesChecking),
        nameof(IsUpToDate),
        nameof(IsUpdateAvailable),
        nameof(IsUpdatesNotInstalled),
        nameof(IsCheckFailed),
        nameof(IsUpdating),
        nameof(IsUpdateFailed)
    )]
    public partial UpdatesState UpdatesState { get; set; } = UpdatesState.Checking;

    [ObservableProperty]
    public partial string UpdatesTitle { get; set; } = "Checking for updates";

    [ObservableProperty]
    public partial string UpdatesText { get; set; } =
        "Argus is asking GitHub for the latest DCS-BIOS release.";

    [ObservableProperty]
    public partial string ProgressLabel { get; set; } = "";

    private GithubReleaseResponse? _release;
    private BiosVersion? _installed;
    private bool _isInstalled;
    private bool _hasChecked;
    private bool _isCheckingUpdates;
    private bool _isUpdating;
    private UpdateError? _updateError;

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
        _updateError = null;
        _isCheckingUpdates = true;
        RefreshUpdates();
        _release = await installer.GetLatestRelease();
        _hasChecked = true;
        _isCheckingUpdates = false;
        RefreshUpdates();
    }

    [RelayCommand]
    private async Task Update()
    {
        var version = _release!.TagName;
        _updateError = null;
        _isUpdating = true;
        ProgressLabel = $"Downloading DCS-BIOS {version}";
        RefreshUpdates();

        var download = await installer.Download(_release);
        if (download is not { Status: DownloadStatus.Success, Data: { } downloadPath })
        {
            FailUpdate(
                download.Status switch
                {
                    DownloadStatus.AssetNotFound => new UpdateError(
                        "This release can't be installed",
                        $"DCS-BIOS {version} on GitHub has no file Argus can install. Try again later, or install it manually from the releases page.",
                        false
                    ),
                    _ => new UpdateError(
                        "The download failed",
                        $"Argus couldn't download DCS-BIOS {version} from GitHub. Check your internet connection and try again.",
                        true
                    ),
                }
            );
            return;
        }

        ProgressLabel = $"Installing DCS-BIOS {version}";
        var status = await installer.Install(downloadPath, Location!);
        if (status == InstallStatus.Success)
        {
            _isUpdating = false;
            await LoadCommand.ExecuteAsync(null);
            return;
        }

        FailUpdate(
            status switch
            {
                InstallStatus.InvalidExportLuaFormat => new UpdateError(
                    "Export.lua needs a fix",
                    "Argus can't find where the DCS-BIOS lines end in Scripts\\Export.lua. Add the line \"-- @DCS-BIOS end@\" after them and try again.",
                    true
                ),
                _ => new UpdateError(
                    "The install didn't finish",
                    "Argus couldn't install DCS-BIOS in your DCS folder. Close DCS and try again.",
                    true
                ),
            }
        );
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

    private void FailUpdate(UpdateError error)
    {
        _updateError = error;
        _isUpdating = false;
        RefreshUpdates();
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
        else if (_isUpdating)
        {
            ShowUpdates(
                UpdatesState.Updating,
                "Updating DCS-BIOS",
                "This takes a few seconds. Keep DCS closed until it is done."
            );
        }
        else if (_updateError is { } error)
        {
            ShowUpdates(UpdatesState.UpdateFailed, error.Title, error.Text);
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
        OnPropertyChanged(nameof(CanRetryUpdate));
        OnPropertyChanged(nameof(CanCheck));
        OnPropertyChanged(nameof(UpdateLabel));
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
    Updating,
    UpdateFailed,
}

public record UpdateError(string Title, string Text, bool CanRetry);
