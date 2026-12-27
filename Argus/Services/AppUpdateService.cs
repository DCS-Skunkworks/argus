using System;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform;
using NetSparkleUpdater;
using NetSparkleUpdater.Enums;
using NetSparkleUpdater.SignatureVerifiers;
using NetSparkleUpdater.UI.Avalonia;
using NetSparkleUpdater.UI.Avalonia.ViewModels;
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
            UIFactory = new UIFactory(icon)
            {
                HideReleaseNotes = true,
                ProcessWindowAfterInit = (window, _) => ApplyStyle(window),
            },
        };
    }

    private static void ApplyStyle(Window window)
    {
        window.Classes.Add("updater");
        switch (window.DataContext)
        {
            case UpdateAvailableWindowViewModel:
                ClearUpdateAvailableStyle(window);
                break;
            case DownloadProgressWindowViewModel download:
                download.BackgroundColorChanger = null;
                ClearDownloadStyle(window);
                break;
        }
    }

    private static void ClearUpdateAvailableStyle(Window window)
    {
        window.ClearValue(Layoutable.HeightProperty);
        window.ClearValue(Layoutable.MinHeightProperty);

        Grid.SetRowSpan(window.GetControl<Image>("AppIcon"), 2);

        var title = window.GetControl<TextBlock>("TitleHeader");
        title.Classes.Add("h3");
        title.ClearValue(TextBlock.FontSizeProperty);
        title.ClearValue(Layoutable.MarginProperty);
        window.GetControl<TextBlock>("InfoText").ClearValue(Layoutable.MarginProperty);
    }

    private static void ClearDownloadStyle(Window window)
    {
        foreach (var name in new[] { "DownloadingTitle", "DownloadProgress" })
        {
            var text = window.GetControl<TextBlock>(name);
            text.ClearValue(TextBlock.FontSizeProperty);
            text.ClearValue(TextBlock.FontWeightProperty);
        }
    }
}
