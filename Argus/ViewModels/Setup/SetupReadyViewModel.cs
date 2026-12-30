using CommunityToolkit.Mvvm.ComponentModel;
using RentADeveloper.ResXLocalization;
using Services.Bios.Installer;

namespace Argus.ViewModels.Setup;

public partial class SetupReadyViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VersionKey), nameof(InstalledVersion))]
    public partial BiosVersion? Version { get; set; }

    [ObservableProperty]
    public partial string DcsBiosPath { get; set; } = "";

    [ObservableProperty]
    public partial bool IsTelemetryEnabled { get; set; }

    public ResourceKey VersionKey => VersionName.Key(Version);

    public string? InstalledVersion => VersionName.Text(Version);

    public void Show(BiosVersion? version, string dcsBiosPath)
    {
        Version = version;
        DcsBiosPath = dcsBiosPath;
        IsTelemetryEnabled = true;
    }
}
