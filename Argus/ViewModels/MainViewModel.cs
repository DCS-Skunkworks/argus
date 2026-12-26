using System.ComponentModel;
using System.Threading.Tasks;
using Argus.Options;
using Argus.Services;
using Argus.ViewModels.Home;
using Argus.ViewModels.Setup;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Argus.ViewModels;

public partial class MainViewModel(
    HomeViewModel home,
    SettingsViewModel settings,
    SetupViewModel setup,
    IOptions options,
    IAppUpdateService appUpdates,
    IDialogService dialogs
) : ViewModelBase
{
    public HomeViewModel Home { get; } = home;

    public SettingsViewModel Settings { get; } = settings;

    public SetupViewModel Setup { get; } = setup;

    public IDialogService Dialogs { get; } = dialogs;

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; } = home;

    [ObservableProperty]
    public partial bool IsResetAlertVisible { get; set; } = options.WasReset;

    [ObservableProperty]
    public partial bool IsSidebarCollapsed { get; set; }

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
        appUpdates.SetEnabled(options.ApplicationOptions.CheckForAppUpdates);
        Setup.PropertyChanged += ReloadHomeWhenSetupCloses;
        await Home.LoadCommand.ExecuteAsync(null);
        if (options.ApplicationOptions.CheckForBiosUpdates)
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

    [RelayCommand]
    private void ToggleSidebar()
    {
        IsSidebarCollapsed = !IsSidebarCollapsed;
    }

    private void ReloadHomeWhenSetupCloses(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SetupViewModel.IsOpen) && !Setup.IsOpen)
        {
            Home.LoadCommand.Execute(null);
        }
    }
}
