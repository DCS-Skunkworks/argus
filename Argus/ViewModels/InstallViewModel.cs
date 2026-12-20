using System;
using System.Threading.Tasks;
using Argus.Bios.Installer;
using Argus.Bios.Installer.Github;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Argus.ViewModels;

public partial class InstallViewModel(IBiosInstallerService installer) : ViewModelBase
{
    private GithubReleaseResponse? _release;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(Title),
        nameof(Text),
        nameof(ProgressLabel),
        nameof(IsChecking),
        nameof(IsConfirm),
        nameof(IsProgress)
    )]
    public partial InstallState State { get; set; }

    [ObservableProperty]
    public partial string DcsPath { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text), nameof(ProgressLabel))]
    public partial string Version { get; set; } = "";

    public bool IsChecking => State == InstallState.Checking;

    public bool IsConfirm => State == InstallState.Confirm;

    public bool IsProgress => State != InstallState.Confirm;

    public string Title =>
        State switch
        {
            InstallState.Checking or InstallState.Confirm => "Install DCS-BIOS",
            InstallState.Downloading or InstallState.Installing => "Installing DCS-BIOS",
            _ => throw new ArgumentOutOfRangeException(nameof(State)),
        };

    public string Text =>
        State switch
        {
            InstallState.Checking => "Argus is asking GitHub for the latest DCS-BIOS release.",
            InstallState.Confirm =>
                $"DCS-BIOS {Version} is the latest version. Argus will make these changes in your DCS folder.",
            InstallState.Downloading or InstallState.Installing =>
                "This takes a few seconds. Keep DCS closed until it is done.",
            _ => throw new ArgumentOutOfRangeException(nameof(State)),
        };

    public string ProgressLabel =>
        State switch
        {
            InstallState.Checking => "Getting the latest version",
            InstallState.Confirm => "",
            InstallState.Downloading => $"Downloading DCS-BIOS {Version}",
            InstallState.Installing => $"Installing DCS-BIOS {Version}",
            _ => throw new ArgumentOutOfRangeException(nameof(State)),
        };

    public void Start(string dcsPath)
    {
        DcsPath = dcsPath;
        State = InstallState.Checking;
    }

    public void Confirm(GithubReleaseResponse latest)
    {
        _release = latest;
        Version = latest.TagName;
        State = InstallState.Confirm;
    }

    public async Task<bool> Run(string dcsBiosPath)
    {
        if (_release is null)
        {
            return false;
        }

        State = InstallState.Downloading;
        if (
            await installer.Download(_release)
            is not { Status: DownloadStatus.Success, Data: { } downloadPath }
        )
        {
            return false;
        }

        State = InstallState.Installing;
        return await installer.Install(downloadPath, dcsBiosPath) == InstallStatus.Success;
    }
}

public enum InstallState
{
    Checking,
    Confirm,
    Downloading,
    Installing,
}
