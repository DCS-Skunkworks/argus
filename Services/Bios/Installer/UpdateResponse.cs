using System;
using Services.Bios.Installer.Github;

namespace Services.Bios.Installer;

public record UpdateResponse(Version? CurrentVersion, GithubReleaseResponse? LatestRelease)
{
    public Version? LatestVersion =>
        Version.TryParse(LatestRelease?.TagName.TrimStart('v'), out var latestVersion)
            ? latestVersion
            : null;

    public UpdateStatus Status
    {
        get
        {
            if (LatestRelease is null || LatestVersion is null)
            {
                return UpdateStatus.UnableToFetchLatestVersion;
            }

            if (CurrentVersion is null)
            {
                return UpdateStatus.BiosNotInstalled;
            }

            return CurrentVersion < LatestVersion
                ? UpdateStatus.InstalledOutdatedVersion
                : UpdateStatus.InstalledLatestVersion;
        }
    }

    public enum UpdateStatus
    {
        BiosNotInstalled,
        UnableToFetchLatestVersion,
        InstalledOutdatedVersion,
        InstalledLatestVersion,
    }
};
