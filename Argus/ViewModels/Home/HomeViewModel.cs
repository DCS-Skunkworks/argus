using System;
using System.IO;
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
using Services.Exceptions;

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

    [ObservableProperty]
    public partial string? DcsBiosVersion { get; set; }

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

    public bool CanReport => IsUpdateFailed && _updateError is { CanReport: true };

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

        (_isInstalled, _installed) = await ShowDcsBios(path);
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

        string downloadPath;

        try
        {
            downloadPath = await installer.Download(_release!);
        }
        catch (AssetNotFoundException)
        {
            FailUpdate(
                new UpdateError(
                    CommonKeys.Error_NoFile_Title,
                    CommonKeys.Error_NoFile_Text,
                    CanRetry: false,
                    CanReport: true
                )
            );
            return;
        }
        catch (DownloadFailedException)
        {
            FailUpdate(
                new UpdateError(
                    CommonKeys.Error_Download_Title,
                    CommonKeys.Error_Download_Text,
                    CanRetry: true
                )
            );
            return;
        }
        catch (Exception)
        {
            FailUpdate(
                new UpdateError(
                    CommonKeys.Error_Download_Title,
                    CommonKeys.Error_Unknown_Text,
                    CanRetry: true,
                    CanReport: true
                )
            );
            return;
        }

        ProgressLabel = CommonKeys.Bios_Installing;
        try
        {
            await installer.Install(downloadPath, Location!);
        }
        catch (FileFormatException)
        {
            FailUpdate(
                new UpdateError(
                    CommonKeys.Error_ExportLua_Title,
                    CommonKeys.Error_ExportLua_Text,
                    CanRetry: true,
                    IsExportLuaInvalid: true
                )
            );
            await ShowDcsBios(Location!);
            return;
        }
        catch (Exception e) when (e is FileNotFoundException or InvalidDataException)
        {
            FailUpdate(
                new UpdateError(
                    CommonKeys.Error_Install_Title,
                    CommonKeys.Error_Install_Text,
                    CanRetry: true
                )
            );
            await ShowDcsBios(Location!);
            return;
        }
        catch (Exception)
        {
            FailUpdate(
                new UpdateError(
                    CommonKeys.Error_Install_Title,
                    CommonKeys.Error_Unknown_Text,
                    CanRetry: true,
                    CanReport: true
                )
            );
            await ShowDcsBios(Location!);
            return;
        }

        _isUpdating = false;
        await LoadCommand.ExecuteAsync(null);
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

    private async Task<(bool IsInstalled, BiosVersion? Version)> ShowDcsBios(string path)
    {
        State = DcsBiosState.Checking;

        try
        {
            var version = await installer.GetCurrentVersion(path);
            DcsBiosVersion = VersionName.Text(version);
            Show(DcsBiosState.Installed, VersionName.Key(version));
            return (true, version);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            Show(DcsBiosState.NotFound, HomeKeys.Status_NotInstalled);
            return (false, null);
        }
        catch (Exception)
        {
            Show(DcsBiosState.Installed, CommonKeys.Bios_Version_Unknown);
            return (true, null);
        }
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
    bool CanReport = false,
    bool IsExportLuaInvalid = false
);
