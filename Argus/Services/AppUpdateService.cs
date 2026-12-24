using System;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform;
using NetSparkleUpdater;
using NetSparkleUpdater.Enums;
using NetSparkleUpdater.SignatureVerifiers;
using NetSparkleUpdater.UI.Avalonia;
using Services.Core;

namespace Argus.Services;

public class AppUpdateService : IAppUpdateService
{
    private SparkleUpdater? _sparkle;

    public string InstalledVersion { get; } =
        typeof(AppUpdateService)
            .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
            .InformationalVersion;

    public void SetEnabled(bool isEnabled)
    {
        if (!isEnabled)
        {
            _sparkle?.StopLoop();
            return;
        }

        _sparkle = CreateSparkle();
        _ = _sparkle.StartLoop(true, true);
    }

    public async Task<Result<AppUpdateStatus, string>> Check()
    {
        _sparkle ??= CreateSparkle();
        var update = await _sparkle.CheckForUpdatesQuietly(true);
        if (update.Status == UpdateStatus.UpdateAvailable)
        {
            _sparkle.ShowUpdateNeededUI(update.Updates);
        }

        return update.Status switch
        {
            UpdateStatus.UpdateAvailable => new(AppUpdateStatus.Found, update.Updates[0].Version),
            UpdateStatus.UpdateNotAvailable => new(AppUpdateStatus.UpToDate, null),
            _ => new(AppUpdateStatus.Failed, null),
        };
    }

    private static SparkleUpdater CreateSparkle()
    {
        var icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Argus/Assets/logo.ico")));
        return new SparkleUpdater(
            "https://argusinstaller.dcsbios.com/appcast.xml",
            new Ed25519Checker(SecurityMode.Strict, "cmBb7PN+Cv/qrtVCefRDJkDJ6I6vyDprVRWqSI+TMyo=")
        )
        {
            UIFactory = new UIFactory(icon),
        };
    }
}
