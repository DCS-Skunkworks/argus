using System.ComponentModel;
using System.Threading.Tasks;
using Argus.Options;
using Argus.ViewModels.Setup;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Argus.ViewModels;

public partial class MainViewModel(
    HomeViewModel home,
    SettingsViewModel settings,
    SetupViewModel setup,
    IOptions options
) : ViewModelBase
{
    public HomeViewModel Home { get; } = home;

    public SettingsViewModel Settings { get; } = settings;

    public SetupViewModel Setup { get; } = setup;

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; } = home;

    [ObservableProperty]
    public partial bool IsResetAlertVisible { get; set; } = options.WasReset;

    partial void OnCurrentPageChanged(ViewModelBase value)
    {
        if (value == Home)
        {
            Home.LoadCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task Start()
    {
        Setup.PropertyChanged += ReloadHomeWhenSetupCloses;
        await Home.LoadCommand.ExecuteAsync(null);
        if (options.ApplicationOptions.CheckForUpdates)
        {
            await Home.CheckForUpdatesCommand.ExecuteAsync(null);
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

    private void ReloadHomeWhenSetupCloses(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SetupViewModel.IsOpen) && !Setup.IsOpen)
        {
            Home.LoadCommand.Execute(null);
        }
    }
}
