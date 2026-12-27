using System.ComponentModel;
using System.Threading.Tasks;
using Argus.Options;
using Argus.Services;
using Argus.ViewModels.Dialogs;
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
    IDialogService dialogs,
    IAppLifetimeService lifetime,
    SettingsFailedDialogViewModel settingsFailed
) : ViewModelBase
{
    public HomeViewModel Home { get; } = home;

    public SettingsViewModel Settings { get; } = settings;

    public SetupViewModel Setup { get; } = setup;

    public IDialogService Dialogs { get; } = dialogs;

    [ObservableProperty]
    public partial ViewModelBase CurrentPage { get; set; } = home;

    [ObservableProperty]
    public partial bool IsSidebarCollapsed { get; set; }

    partial void OnCurrentPageChanged(ViewModelBase value)
    {
        if (value == Home)
        {
            Home.LoadCommand.Execute(null);
        }
        else if (value == Settings)
        {
            Settings.LoadCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task Start()
    {
        if (options.IsFailed && !await Dialogs.ShowInWindow(settingsFailed))
        {
            lifetime.Close();
            return;
        }

        appUpdates.SetEnabled(options.ApplicationOptions.CheckForAppUpdates);
        Setup.PropertyChanged += ReloadPagesWhenSetupCloses;
        await Home.LoadCommand.ExecuteAsync(null);
        if (options.ApplicationOptions.CheckForBiosUpdates)
        {
            await Home.CheckForUpdatesCommand.ExecuteAsync(null);
        }
    }

    [RelayCommand]
    private void ToggleSidebar()
    {
        IsSidebarCollapsed = !IsSidebarCollapsed;
    }

    private void ReloadPagesWhenSetupCloses(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SetupViewModel.IsOpen) && !Setup.IsOpen)
        {
            Home.LoadCommand.Execute(null);
            Settings.LoadCommand.Execute(null);
        }
    }
}
