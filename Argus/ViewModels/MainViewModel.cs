using CommunityToolkit.Mvvm.ComponentModel;

namespace Argus.ViewModels;

public partial class MainViewModel(OverviewViewModel overview, SettingsViewModel settings)
    : ViewModelBase
{
    public OverviewViewModel Overview { get; } = overview;

    public SettingsViewModel Settings { get; } = settings;

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; } = overview;
}
