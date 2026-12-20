using Argus.Options;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Argus.ViewModels;

public partial class MainViewModel(
    OverviewViewModel overview,
    SettingsViewModel settings,
    IOptions options
) : ViewModelBase
{
    public OverviewViewModel Overview { get; } = overview;

    public SettingsViewModel Settings { get; } = settings;

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; } = overview;

    [ObservableProperty]
    public partial bool IsResetAlertVisible { get; set; } = options.WasReset;

    [RelayCommand]
    private void DismissResetAlert()
    {
        IsResetAlertVisible = false;
    }

    [RelayCommand]
    private void OpenSettings()
    {
        CurrentPage = Settings;
        IsResetAlertVisible = false;
    }
}
