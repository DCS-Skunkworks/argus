using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;
using Argus.Options.Bios;
using CommunityToolkit.Mvvm.ComponentModel;
using Services.Bios.Installer;
using Services.Bios.Installer.Github;
using Services.Core;

namespace Argus.ViewModels.Setup;

public partial class SetupInstallViewModel(IBiosInstallerService installer) : ViewModelBase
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
        nameof(IsFailed),
        nameof(IsOlder),
        nameof(IsProgress),
        nameof(IsContinueDisabled)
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

    [ObservableProperty]
    public partial InstallError? Error { get; set; }

    public string DcsBiosPath => new BiosOptions { DcsPath = DcsPath }.DcsBiosPath!;

    public bool IsChecking => State == InstallState.Checking;

    public bool IsConfirm => State == InstallState.Confirm;

    public bool IsAlreadyInstalled => State == InstallState.AlreadyInstalled;

    public bool IsFailed => State == InstallState.Failed;

    public bool IsOlder => _current is { Type: VersionType.Stable };

    public bool IsProgress =>
        State is InstallState.Checking or InstallState.Downloading or InstallState.Installing;

    public bool IsContinueDisabled =>
        State is not (InstallState.Confirm or InstallState.AlreadyInstalled);

    public string Title =>
        State switch
        {
            InstallState.Checking or InstallState.Confirm or InstallState.Failed =>
                "Install DCS-BIOS",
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
            InstallState.Failed => Error?.Text ?? "",
            _ => throw new ArgumentOutOfRangeException(nameof(State)),
        };

    public string ProgressLabel =>
        State switch
        {
            InstallState.Checking => "Getting the latest version",
            InstallState.Confirm or InstallState.AlreadyInstalled or InstallState.Failed => "",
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

    public void ShowGithubError(ICommand retry)
    {
        Fail(
            new InstallError(
                "Argus needs to get the latest DCS-BIOS release from GitHub before it can install it.",
                "Couldn't reach GitHub",
                "Argus couldn't get the latest DCS-BIOS release. Check your internet connection and try again.",
                retry
            )
        );
    }

    public async Task<bool> Run(string dcsBiosPath, ICommand retry)
    {
        var text = $"Argus will install DCS-BIOS {Version} in {DcsPath}.";

        State = InstallState.Downloading;
        var download = await installer.Download(_release!);
        if (download is not { Status: DownloadStatus.Success, Data: { } downloadPath })
        {
            Fail(
                download.Status switch
                {
                    DownloadStatus.AssetNotFound => new InstallError(
                        text,
                        "This release can't be installed",
                        $"DCS-BIOS {Version} on GitHub has no file Argus can install. Try again later, or install it manually from the releases page.",
                        null
                    ),
                    _ => new InstallError(
                        text,
                        "The download failed",
                        $"Argus couldn't download DCS-BIOS {Version} from GitHub. Check your internet connection and try again.",
                        retry
                    ),
                }
            );
            return false;
        }

        State = InstallState.Installing;
        var status = await installer.Install(downloadPath, dcsBiosPath);
        if (status == InstallStatus.Success)
        {
            return true;
        }

        Fail(
            status switch
            {
                InstallStatus.InvalidExportLuaFormat => new InstallError(
                    $"Argus copied DCS-BIOS {Version} to your DCS folder, but couldn't finish setting it up.",
                    "Export.lua needs a fix",
                    "Argus can't find where the DCS-BIOS lines end in Scripts\\Export.lua. Add the line \"-- @DCS-BIOS end@\" after them and try again.",
                    retry
                ),
                _ => new InstallError(
                    text,
                    "The install didn't finish",
                    "Argus couldn't install DCS-BIOS in your DCS folder. Close DCS and try again.",
                    retry
                ),
            }
        );
        return false;
    }

    private void Fail(InstallError error)
    {
        Error = error;
        State = InstallState.Failed;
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
    Failed,
}

public record InstallChoice(
    string Title,
    string Description,
    bool IsRecommended,
    string ButtonText,
    string? ButtonIcon,
    bool Installs
);

public record InstallError(string Text, string Title, string Message, ICommand? Retry);
