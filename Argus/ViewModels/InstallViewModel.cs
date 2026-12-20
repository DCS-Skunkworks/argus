using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Argus.Bios.Installer;
using Argus.Bios.Installer.Github;
using Argus.Core;
using Argus.Options.Bios;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Argus.ViewModels;

public partial class InstallViewModel(IBiosInstallerService installer) : ViewModelBase
{
    private GithubReleaseResponse? _release;
    private BiosVersion? _current;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(Title),
        nameof(Text),
        nameof(ProgressLabel),
        nameof(IsChecking),
        nameof(IsConfirm),
        nameof(IsAlreadyInstalled),
        nameof(IsOlder),
        nameof(IsProgress)
    )]
    public partial InstallState State { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DcsBiosPath))]
    public partial string DcsPath { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text), nameof(ProgressLabel))]
    public partial string Version { get; set; } = "";

    [ObservableProperty]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    public partial List<InstallChoice> Choices { get; set; } = [];

    [ObservableProperty]
    public partial InstallChoice? Selected { get; set; }

    public string DcsBiosPath => new BiosOptions { DcsPath = DcsPath }.DcsBiosPath!;

    public bool IsChecking => State == InstallState.Checking;

    public bool IsConfirm => State == InstallState.Confirm;

    public bool IsAlreadyInstalled => State == InstallState.AlreadyInstalled;

    public bool IsOlder => _current is { Type: VersionType.Stable };

    public bool IsProgress => State is not (InstallState.Confirm or InstallState.AlreadyInstalled);

    public string Title =>
        State switch
        {
            InstallState.Checking or InstallState.Confirm => "Install DCS-BIOS",
            InstallState.AlreadyInstalled => "DCS-BIOS is already installed",
            InstallState.Downloading or InstallState.Installing => "Installing DCS-BIOS",
            _ => throw new ArgumentOutOfRangeException(nameof(State)),
        };

    public string Text =>
        State switch
        {
            InstallState.Checking => "Argus is asking GitHub for the latest DCS-BIOS release.",
            InstallState.Confirm =>
                $"DCS-BIOS {Version} is the latest version. Argus will make these changes in your DCS folder.",
            InstallState.AlreadyInstalled => _current switch
            {
                { Type: VersionType.Stable } =>
                    "This DCS folder already has DCS-BIOS. A newer version is available.",
                { Type: VersionType.Nightly } =>
                    $"This DCS folder has a nightly build of DCS-BIOS. The latest release is {Version}.",
                { Type: VersionType.Local } =>
                    $"This DCS folder has a local build of DCS-BIOS. The latest release is {Version}.",
                _ =>
                    $"Argus can't read which version of DCS-BIOS this folder has. The latest release is {Version}.",
            },
            InstallState.Downloading or InstallState.Installing =>
                "This takes a few seconds. Keep DCS closed until it is done.",
            _ => throw new ArgumentOutOfRangeException(nameof(State)),
        };

    public string ProgressLabel =>
        State switch
        {
            InstallState.Checking => "Getting the latest version",
            InstallState.Confirm or InstallState.AlreadyInstalled => "",
            InstallState.Downloading => $"Downloading DCS-BIOS {Version}",
            InstallState.Installing => $"Installing DCS-BIOS {Version}",
            _ => throw new ArgumentOutOfRangeException(nameof(State)),
        };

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
        Version = latest.TagName;
        State = InstallState.Confirm;
    }

    public void ShowAlreadyInstalled(
        GithubReleaseResponse latest,
        Result<CurrentVersionStatus, BiosVersion> current
    )
    {
        _release = latest;
        _current = current.Data;
        Version = latest.TagName;
        Name = VersionName.Of(current);
        Choices = NewChoices();
        Selected = Choices[IsOlder ? 0 : 1];
        State = InstallState.AlreadyInstalled;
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

    private List<InstallChoice> NewChoices()
    {
        var replace = new InstallChoice(
            IsOlder ? $"Update to {Version}" : $"Replace with {Version}",
            $"Argus deletes the current DCS-BIOS folder and installs {Version}. Settings you changed in that folder are lost.",
            IsOlder,
            IsOlder ? "Update DCS-BIOS" : "Replace DCS-BIOS",
            "/Assets/Icons/refresh-cw.svg",
            true
        );
        var keep = new InstallChoice(
            _current switch
            {
                { Type: VersionType.Stable } => $"Keep v{_current.Version} for now",
                { Type: VersionType.Nightly } => "Keep the nightly build",
                { Type: VersionType.Local } => "Keep the local build",
                _ => "Keep the current version",
            },
            IsOlder
                ? "Argus leaves the folder as it is and shows the update on the Overview page."
                : "Argus leaves the folder as it is.",
            false,
            "Continue",
            null,
            false
        );
        return [replace, keep];
    }
}

public enum InstallState
{
    Checking,
    Confirm,
    AlreadyInstalled,
    Downloading,
    Installing,
}

public record InstallChoice(
    string Title,
    string Description,
    bool IsRecommended,
    string ButtonText,
    string? ButtonIcon,
    bool Installs
);
