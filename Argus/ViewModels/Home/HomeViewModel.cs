using System.Threading.Tasks;
using Argus.Localization;
using Argus.Models;
using Argus.Options;
using Argus.Services;
using Argus.ViewModels.Setup;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RentADeveloper.ResXLocalization;
using Services.Bios.Installer;
using Services.Bios.Installer.Github;

namespace Argus.ViewModels.Home;

public partial class HomeViewModel(
    IOptions options,
    IBiosInstallerService installer,
    IFolderService folderService,
    SetupViewModel setup,
    HomeServerViewModel server
) : ViewModelBase
{
    public SetupViewModel Setup { get; } = setup;

    public HomeServerViewModel Server { get; } = server;

    public string? Location => options.ApplicationOptions.Bios.DcsBiosPath;

    public bool IsChecking => State == DcsBiosState.Checking;

    public bool IsInstalled => State == DcsBiosState.Installed;

    public bool IsNotFound => State == DcsBiosState.NotFound;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChecking), nameof(IsInstalled), nameof(IsNotFound))]
    public partial DcsBiosState State { get; set; } = DcsBiosState.Checking;

    [ObservableProperty]
    public partial ResourceKey Version { get; set; }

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

    public bool CanReport => IsUpdateFailed && _updateError is { CanRetry: false };

    public bool IsExportLuaInvalid =>
        IsUpdateFailed && _updateError is { IsExportLuaInvalid: true };

    public ResourceKey UpdateLabel =>
        _installed is { Type: VersionType.Stable }
            ? CommonKeys.Bios_Update
            : CommonKeys.Bios_Replace;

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
    public partial ResourceKey UpdatesTitle { get; set; } = HomeKeys.Updates_Checking_Title;

    [ObservableProperty]
    public partial ResourceKey UpdatesText { get; set; } = CommonKeys.Bios_Checking;

    [ObservableProperty]
    public partial ResourceKey ProgressLabel { get; set; }

    public string? LatestVersion => _release?.TagName;

    public string? InstalledVersion => VersionName.Text(_installed);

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
            Show(DcsBiosState.NotFound, HomeKeys.Status_NotInstalled);
            _isInstalled = false;
            _installed = null;
            RefreshUpdates();
            await Server.Disconnect();
            return;
        }

        State = DcsBiosState.Checking;
        var current = await installer.GetCurrentVersion(path);
        switch (current.Status)
        {
            case CurrentVersionStatus.Success:
                Show(DcsBiosState.Installed, VersionName.Key(current.Data));
                break;
            case CurrentVersionStatus.ConfigFileNotFound:
                Show(DcsBiosState.NotFound, HomeKeys.Status_NotInstalled);
                break;
            case CurrentVersionStatus.VersionLineNotFound:
            case CurrentVersionStatus.InvalidVersion:
                Show(DcsBiosState.Installed, CommonKeys.Bios_Version_Unknown);
                break;
        }

        _isInstalled = current.Status != CurrentVersionStatus.ConfigFileNotFound;
        _installed = current.Data;
        RefreshUpdates();
        if (_isInstalled)
        {
            Server.Connect(_installed);
        }
        else
        {
            await Server.Disconnect();
        }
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
        _updateError = null;
        _isUpdating = true;
        ProgressLabel = CommonKeys.Bios_Downloading;
        RefreshUpdates();

        var download = await installer.Download(_release!);
        if (download is not { Status: DownloadStatus.Success, Data: { } downloadPath })
        {
            FailUpdate(
                download.Status switch
                {
                    DownloadStatus.AssetNotFound => new UpdateError(
                        CommonKeys.Error_NoFile_Title,
                        CommonKeys.Error_NoFile_Text,
                        false
                    ),
                    _ => new UpdateError(
                        CommonKeys.Error_Download_Title,
                        CommonKeys.Error_Download_Text,
                        true
                    ),
                }
            );
            return;
        }

        ProgressLabel = CommonKeys.Bios_Installing;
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
                    CommonKeys.Error_ExportLua_Title,
                    CommonKeys.Error_ExportLua_Text,
                    true,
                    IsExportLuaInvalid: true
                ),
                _ => new UpdateError(
                    CommonKeys.Error_Install_Title,
                    CommonKeys.Error_Install_Text,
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

    [RelayCommand]
    private Task OpenScriptsFolder()
    {
        return folderService.OpenFolder(options.ApplicationOptions.Bios.DcsScriptsPath!);
    }

    private void Show(DcsBiosState state, ResourceKey version)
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
                CommonKeys.Bios_NotInstalled,
                HomeKeys.Updates_NotInstalled_Text
            );
        }
        else if (_isUpdating)
        {
            ShowUpdates(
                UpdatesState.Updating,
                HomeKeys.Updates_Updating_Title,
                CommonKeys.Bios_TakesSeconds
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
                HomeKeys.Updates_Checking_Title,
                CommonKeys.Bios_Checking
            );
        }
        else if (!_hasChecked)
        {
            ShowUpdates(
                UpdatesState.NotChecked,
                HomeKeys.Updates_NotChecked_Title,
                HomeKeys.Updates_NotChecked_Text
            );
        }
        else if (update.Status == UpdateResponse.UpdateStatus.UnableToFetchLatestVersion)
        {
            ShowUpdates(
                UpdatesState.Failed,
                CommonKeys.Error_GitHub_Title,
                CommonKeys.Error_GitHub_Text
            );
        }
        else if (
            _installed is { Type: VersionType.Stable }
            && update.Status == UpdateResponse.UpdateStatus.InstalledLatestVersion
        )
        {
            ShowUpdates(
                UpdatesState.UpToDate,
                HomeKeys.Updates_UpToDate_Title,
                HomeKeys.Updates_UpToDate_Text
            );
        }
        else
        {
            ShowUpdates(
                UpdatesState.Available,
                HomeKeys.Updates_Available_Title,
                _installed switch
                {
                    { Type: VersionType.Stable } => HomeKeys.Updates_Available_Stable,
                    { Type: VersionType.Nightly } => HomeKeys.Updates_Available_Nightly,
                    { Type: VersionType.Local } => HomeKeys.Updates_Available_Local,
                    _ => HomeKeys.Updates_Available_Unknown,
                }
            );
        }
    }

    private void ShowUpdates(UpdatesState state, ResourceKey title, ResourceKey text)
    {
        UpdatesTitle = title;
        UpdatesText = text;
        UpdatesState = state;
        OnPropertyChanged(nameof(CanRetryUpdate));
        OnPropertyChanged(nameof(CanReport));
        OnPropertyChanged(nameof(IsExportLuaInvalid));
        OnPropertyChanged(nameof(CanCheck));
        OnPropertyChanged(nameof(UpdateLabel));
        OnPropertyChanged(nameof(LatestVersion));
        OnPropertyChanged(nameof(InstalledVersion));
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

public record UpdateError(
    ResourceKey Title,
    ResourceKey Text,
    bool CanRetry,
    bool IsExportLuaInvalid = false
);
