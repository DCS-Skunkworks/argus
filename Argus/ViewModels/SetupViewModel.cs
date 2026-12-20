using System.Threading.Tasks;
using Argus.Bios.Installer;
using Argus.Core;
using Argus.Options;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Argus.ViewModels;

public partial class SetupViewModel(
    IWritableOptions options,
    IBiosInstallerService installer,
    FindDcsViewModel findDcs,
    InstallViewModel install,
    ReadyViewModel ready
) : ViewModelBase
{
    public FindDcsViewModel FindDcs { get; } = findDcs;

    public InstallViewModel Install { get; } = install;

    public ReadyViewModel Ready { get; } = ready;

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
        IsInstalling = true;
        if (await Install.Run(DcsBiosPath))
        {
            ShowReady(await installer.GetCurrentVersion(DcsBiosPath));
        }
        else
        {
            Step = SetupStep.FindDcs;
        }

        IsInstalling = false;
    }

    [RelayCommand]
    private async Task OpenArgus()
    {
        await options.Save(o => o.CompletedSetupVersion = ApplicationOptions.CurrentSetupVersion);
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
        var current = await installer.GetCurrentVersion(DcsBiosPath);
        if (!IsChecking(dcsPath))
        {
            return;
        }

        if (current.Status != CurrentVersionStatus.ConfigFileNotFound)
        {
            ShowReady(current);
            return;
        }

        var release = await installer.GetLatestRelease();
        if (!IsChecking(dcsPath))
        {
            return;
        }

        if (release is null)
        {
            Step = SetupStep.FindDcs;
            return;
        }

        Install.Confirm(release);
    }

    private bool IsChecking(string dcsPath)
    {
        return IsInstall && Install.IsChecking && Install.DcsPath == dcsPath;
    }

    private void ShowReady(Result<CurrentVersionStatus, BiosVersion> current)
    {
        Ready.Show(VersionName.Of(current), DcsBiosPath);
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
