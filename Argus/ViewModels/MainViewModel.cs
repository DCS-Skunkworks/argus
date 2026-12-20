using System.ComponentModel;
using System.Threading.Tasks;
using Argus.Options;
using Argus.ViewModels.Setup;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Argus.ViewModels;

public partial class MainViewModel(
    OverviewViewModel overview,
    SettingsViewModel settings,
    SetupViewModel setup,
    IOptions options
) : ViewModelBase
{
    public OverviewViewModel Overview { get; } = overview;

    public SettingsViewModel Settings { get; } = settings;

    public SetupViewModel Setup { get; } = setup;

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; } = overview;

    [ObservableProperty]
    public partial bool IsResetAlertVisible { get; set; } = options.WasReset;

    partial void OnCurrentPageChanged(ViewModelBase value)
    {
        if (value == Overview)
        {
            Overview.LoadCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task Start()
    {
        Setup.PropertyChanged += ReloadOverviewWhenSetupCloses;
        await Overview.LoadCommand.ExecuteAsync(null);
        if (options.ApplicationOptions.CheckForUpdates)
        {
            await Overview.CheckForUpdatesCommand.ExecuteAsync(null);
        }
    }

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

    private void ReloadOverviewWhenSetupCloses(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SetupViewModel.IsOpen) && !Setup.IsOpen)
        {
            Overview.LoadCommand.Execute(null);
        }
    }
}
