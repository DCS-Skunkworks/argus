using System;
using System.IO;
using System.Threading.Tasks;
using Argus.Models;
using Argus.Options;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Services.Bios.Installer;

namespace Argus.ViewModels.Setup;

public partial class SetupViewModel(
    IWritableOptions options,
    IBiosInstallerService installer,
    SetupFindDcsViewModel findDcs,
    SetupInstallViewModel install,
    SetupReadyViewModel ready
) : ViewModelBase
{
    public SetupFindDcsViewModel FindDcs { get; } = findDcs;

    public SetupInstallViewModel Install { get; } = install;

    public SetupReadyViewModel Ready { get; } = ready;

    public bool CanCancel =>
        options.ApplicationOptions.CompletedSetupVersion >= ApplicationOptions.CurrentSetupVersion
        && Step != SetupStep.Ready
        && !IsInstalling;

    public bool CanGoBack => IsFindDcs || (IsInstall && !IsInstalling);

    public bool IsWelcome => Step == SetupStep.Welcome;

    public bool IsFindDcs => Step == SetupStep.FindDcs;

    public bool IsFindDcsDone => Step >= SetupStep.Install;

    public bool IsInstall => Step == SetupStep.Install;

    public bool IsReady => Step == SetupStep.Ready;

    [ObservableProperty]
    public partial bool IsOpen { get; set; } =
        options.ApplicationOptions.CompletedSetupVersion < ApplicationOptions.CurrentSetupVersion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(CanCancel),
        nameof(CanGoBack),
        nameof(IsWelcome),
        nameof(IsFindDcs),
        nameof(IsFindDcsDone),
        nameof(IsInstall),
        nameof(IsReady)
    )]
    public partial SetupStep Step { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCancel), nameof(CanGoBack))]
    public partial bool IsInstalling { get; set; }

    private string DcsBiosPath => options.ApplicationOptions.Bios.DcsBiosPath!;

    [RelayCommand]
    private void Open()
    {
        Step = SetupStep.Welcome;
        IsOpen = true;
    }

    [RelayCommand]
    private async Task GetStarted()
    {
        await FindDcs.Load();
        Step = SetupStep.FindDcs;
    }

    [RelayCommand]
    private void Back()
    {
        Step = IsInstall ? SetupStep.FindDcs : SetupStep.Welcome;
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task Continue()
    {
        if (FindDcs.Selected is not { } folder)
        {
            return;
        }

        await options.Save(o => o.Bios.DcsPath = folder.Path);
        Install.Start(folder.Path);
        Step = SetupStep.Install;
        await Check(folder.Path);
    }

    [RelayCommand]
    private async Task InstallDcsBios()
    {
        if (Install.Selected is { Installs: false })
        {
            ShowReady(Install.Current);
            return;
        }

        IsInstalling = true;
        if (await Install.Run(DcsBiosPath, InstallDcsBiosCommand, ContinueCommand))
        {
            BiosVersion? version = null;

            try
            {
                version = await installer.GetCurrentVersion(DcsBiosPath);
            }
            catch (Exception) { }

            ShowReady(version);
        }

        IsInstalling = false;
    }

    [RelayCommand]
    private async Task OpenArgus()
    {
        await options.Save(o =>
        {
            o.CompletedSetupVersion = ApplicationOptions.CurrentSetupVersion;
            o.IsTelemetryEnabled = Ready.IsTelemetryEnabled;
        });
        OnPropertyChanged(nameof(CanCancel));
        IsOpen = false;
    }

    [RelayCommand]
    private void Cancel()
    {
        IsOpen = false;
    }

    private async Task Check(string dcsPath)
    {
        BiosVersion? current = null;

        var isInstalled = true;

        try
        {
            current = await installer.GetCurrentVersion(DcsBiosPath);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            isInstalled = false;
        }
        catch (Exception) { }

        if (!IsChecking(dcsPath))
        {
            return;
        }

        var release = await installer.GetLatestRelease();
        if (!IsChecking(dcsPath))
        {
            return;
        }

        var update = new UpdateResponse(current?.Version, release);
        if (
            release is null
            || update.Status == UpdateResponse.UpdateStatus.UnableToFetchLatestVersion
        )
        {
            if (isInstalled)
            {
                ShowReady(current);
            }
            else
            {
                Install.ShowGithubError(ContinueCommand);
            }
        }
        else if (!isInstalled)
        {
            Install.Confirm(release);
        }
        else if (
            current is { Type: VersionType.Stable }
            && update.Status == UpdateResponse.UpdateStatus.InstalledLatestVersion
        )
        {
            ShowReady(current);
        }
        else
        {
            Install.ShowAlreadyInstalled(release, current);
        }
    }

    private bool IsChecking(string dcsPath)
    {
        return IsInstall && Install.IsChecking && Install.DcsPath == dcsPath;
    }

    private void ShowReady(BiosVersion? version)
    {
        Ready.Show(version, DcsBiosPath);
        Step = SetupStep.Ready;
    }
}

public enum SetupStep
{
    Welcome,
    FindDcs,
    Install,
    Ready,
}
