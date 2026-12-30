using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
using Argus.Localization;
using Argus.Options.Bios;
using Argus.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RentADeveloper.ResXLocalization;
using Services.Bios.Installer;
using Services.Bios.Installer.Github;
using Services.Exceptions;

namespace Argus.ViewModels.Setup;

public partial class SetupInstallViewModel(
    IBiosInstallerService installer,
    IFolderService folderService
) : ViewModelBase
{
    private GithubReleaseResponse? _release;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(Title),
        nameof(Text),
        nameof(ProgressLabel),
        nameof(IsChecking),
        nameof(IsConfirm),
        nameof(IsAlreadyInstalled),
        nameof(IsFailed),
        nameof(IsProgress),
        nameof(IsContinueDisabled)
    )]
    public partial InstallState State { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DcsBiosPath))]
    public partial string DcsPath { get; set; } = "";

    [ObservableProperty]
    public partial string LatestVersion { get; set; } = "";

    [ObservableProperty]
    public partial List<InstallChoice> Choices { get; set; } = [];

    [ObservableProperty]
    public partial InstallChoice? Selected { get; set; }

    [ObservableProperty]
    public partial InstallError? Error { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VersionKey), nameof(InstalledVersion))]
    public partial BiosVersion? Current { get; set; }

    public ResourceKey VersionKey => VersionName.Key(Current);

    public string? InstalledVersion => VersionName.Text(Current);

    public string DcsBiosPath => new BiosOptions { DcsPath = DcsPath }.DcsBiosPath!;

    public bool IsChecking => State == InstallState.Checking;

    public bool IsConfirm => State == InstallState.Confirm;

    public bool IsAlreadyInstalled => State == InstallState.AlreadyInstalled;

    public bool IsFailed => State == InstallState.Failed;

    public bool IsProgress =>
        State is InstallState.Checking or InstallState.Downloading or InstallState.Installing;

    public bool IsContinueDisabled =>
        State is not (InstallState.Confirm or InstallState.AlreadyInstalled);

    public ResourceKey Title =>
        IsAlreadyInstalled ? SetupKeys.Install_Installed_Title : SetupKeys.Install_Title;

    public ResourceKey? Text =>
        State switch
        {
            InstallState.Checking or InstallState.Failed => null,
            InstallState.Confirm => SetupKeys.Install_Confirm_Text,
            InstallState.AlreadyInstalled => SetupKeys.Install_Installed_Text,
            InstallState.Downloading or InstallState.Installing => CommonKeys.Bios_TakesSeconds,
            _ => throw new ArgumentOutOfRangeException(nameof(State)),
        };

    public ResourceKey? ProgressLabel =>
        State switch
        {
            InstallState.Checking => CommonKeys.Bios_Checking,
            InstallState.Confirm or InstallState.AlreadyInstalled or InstallState.Failed => null,
            InstallState.Downloading => CommonKeys.Bios_Downloading,
            InstallState.Installing => CommonKeys.Bios_Installing,
            _ => throw new ArgumentOutOfRangeException(nameof(State)),
        };

    private bool IsOlder => Current is { Type: VersionType.Stable };

    public void Start(string dcsPath)
    {
        DcsPath = dcsPath;
        Selected = null;
        Choices = [];
        State = InstallState.Checking;
    }

    public void Confirm(GithubReleaseResponse latest)
    {
        _release = latest;
        LatestVersion = latest.TagName;
        State = InstallState.Confirm;
    }

    public void ShowAlreadyInstalled(GithubReleaseResponse latest, BiosVersion? current)
    {
        _release = latest;
        Current = current;
        LatestVersion = latest.TagName;
        Choices = NewChoices();
        Selected = Choices[IsOlder ? 0 : 1];
        State = InstallState.AlreadyInstalled;
    }

    public void ShowGithubError(ICommand retry)
    {
        Fail(new InstallError(CommonKeys.Error_GitHub_Title, CommonKeys.Error_GitHub_Text, retry));
    }

    public async Task<bool> Run(string dcsBiosPath, ICommand retry, ICommand check)
    {
        State = InstallState.Downloading;

        string downloadPath;

        try
        {
            downloadPath = await installer.Download(_release!);
        }
        catch (AssetNotFoundException)
        {
            Fail(
                new InstallError(
                    CommonKeys.Error_NoFile_Title,
                    CommonKeys.Error_NoFile_Text,
                    check,
                    CanReport: true
                )
            );
            return false;
        }
        catch (DownloadFailedException)
        {
            Fail(
                new InstallError(
                    CommonKeys.Error_Download_Title,
                    CommonKeys.Error_Download_Text,
                    retry
                )
            );
            return false;
        }
        catch (Exception)
        {
            Fail(
                new InstallError(
                    CommonKeys.Error_Download_Title,
                    CommonKeys.Error_Unknown_Text,
                    retry,
                    CanReport: true
                )
            );
            return false;
        }

        State = InstallState.Installing;
        try
        {
            await installer.Install(downloadPath, dcsBiosPath);
            return true;
        }
        catch (FileFormatException)
        {
            Fail(
                new InstallError(
                    CommonKeys.Error_ExportLua_Title,
                    CommonKeys.Error_ExportLua_Text,
                    retry,
                    IsExportLuaInvalid: true
                )
            );
        }
        catch (Exception e) when (e is FileNotFoundException or InvalidDataException)
        {
            Fail(
                new InstallError(
                    CommonKeys.Error_Install_Title,
                    CommonKeys.Error_Install_Text,
                    retry
                )
            );
        }
        catch (Exception)
        {
            Fail(
                new InstallError(
                    CommonKeys.Error_Install_Title,
                    CommonKeys.Error_Unknown_Text,
                    retry,
                    CanReport: true
                )
            );
        }

        return false;
    }

    [RelayCommand]
    private Task OpenScriptsFolder()
    {
        return folderService.OpenFolder(new BiosOptions { DcsPath = DcsPath }.DcsScriptsPath!);
    }

    private void Fail(InstallError error)
    {
        Error = error;
        State = InstallState.Failed;
    }

    private List<InstallChoice> NewChoices()
    {
        var install = new InstallChoice(
            SetupKeys.Install_New_Title,
            LatestVersion,
            IsOlder,
            SetupKeys.Install_Title,
            "/Assets/Icons/download.svg",
            true
        );
        var keep = new InstallChoice(
            SetupKeys.Install_Keep_Title,
            LatestVersion,
            false,
            CommonKeys.Action_Continue,
            null,
            false
        );
        return [install, keep];
    }
}

public enum InstallState
{
    Checking,
    Confirm,
    AlreadyInstalled,
    Downloading,
    Installing,
    Failed,
}

public record InstallChoice(
    ResourceKey Title,
    string LatestVersion,
    bool IsRecommended,
    ResourceKey ButtonText,
    string? ButtonIcon,
    bool Installs
);

public record InstallError(
    ResourceKey Title,
    ResourceKey Message,
    ICommand Retry,
    bool CanReport = false,
    bool IsExportLuaInvalid = false
);
