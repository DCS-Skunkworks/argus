using System;
using Avalonia.Controls;
using Avalonia.Platform;
using NetSparkleUpdater;
using NetSparkleUpdater.Enums;
using NetSparkleUpdater.SignatureVerifiers;
using NetSparkleUpdater.UI.Avalonia;

namespace Argus.Services;

public class AppUpdateService : IAppUpdateService
{
    private SparkleUpdater? _sparkle;

    public void SetEnabled(bool isEnabled)
    {
        if (!isEnabled)
        {
            _sparkle?.StopLoop();
            return;
        }

        var icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Argus/Assets/logo.ico")));
        _sparkle = new SparkleUpdater(
            "https://argusinstaller.dcsbios.com/appcast.xml",
            new Ed25519Checker(SecurityMode.Strict, "cmBb7PN+Cv/qrtVCefRDJkDJ6I6vyDprVRWqSI+TMyo=")
        )
        {
            UIFactory = new UIFactory(icon),
        };
        _ = _sparkle.StartLoop(true, true);
    }
}
