using System;

namespace Argus.ViewModels;

public static class ExternalLinks
{
    public static Uri Discord { get; } = new("https://discord.gg/5svGwKX");

    public static Uri GithubReportIssue { get; } =
        new("https://github.com/DCS-Skunkworks/argus/issues/new/choose");

    public static Uri Donate { get; } = new("https://opencollective.com/dcs-skunkworks");
}
