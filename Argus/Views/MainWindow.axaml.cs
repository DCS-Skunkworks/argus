using Avalonia.Controls;
using NetSparkleUpdater;
using NetSparkleUpdater.Enums;
using NetSparkleUpdater.SignatureVerifiers;

namespace Argus.Views;

public partial class MainWindow : Window
{
    private readonly SparkleUpdater _sparkle;

    public MainWindow()
    {
        InitializeComponent();

        _sparkle = new SparkleUpdater(
            "https://pub-b119575c2ea047da88662d2acaf5d064.r2.dev/appcast.xml",
            new Ed25519Checker(SecurityMode.Strict, "cmBb7PN+Cv/qrtVCefRDJkDJ6I6vyDprVRWqSI+TMyo=")
        )
        {
            UIFactory = new NetSparkleUpdater.UI.Avalonia.UIFactory(Icon),
        };

        StartSparkle();
    }

    private async void StartSparkle()
    {
        await _sparkle.StartLoop(true, true);
    }
}
