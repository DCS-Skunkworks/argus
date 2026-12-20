using System.Threading.Tasks;
using Argus.Options;
using Argus.Options.Bios;
using Argus.Services;
using Argus.ViewModels.Setup;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Argus.ViewModels;

public partial class SettingsViewModel(
    IWritableOptions options,
    IThemeService themes,
    IFolderService folderService,
    SetupViewModel setup
) : ViewModelBase
{
    public SetupViewModel Setup { get; } = setup;

    public BiosOptions Bios { get; } = options.ApplicationOptions.Bios;

    [ObservableProperty]
    public partial Theme Theme { get; set; } = options.ApplicationOptions.Theme;

    partial void OnThemeChanged(Theme value)
    {
        themes.Apply(value);
        SaveThemeCommand.Execute(value);
    }

    [ObservableProperty]
    public partial bool CheckForUpdates { get; set; } = options.ApplicationOptions.CheckForUpdates;

    partial void OnCheckForUpdatesChanged(bool value)
    {
        SaveCheckForUpdatesCommand.Execute(value);
    }

    [RelayCommand]
    private async Task Browse()
    {
        var path = await folderService.PickFolder("Choose your DCS Saved Games folder");
        if (path is null)
        {
            return;
        }

        await options.Save(o => o.Bios.DcsPath = path);
    }

    [RelayCommand]
    private Task SaveCheckForUpdates(bool value)
    {
        return options.Save(o => o.CheckForUpdates = value);
    }

    [RelayCommand]
    private Task SaveTheme(Theme theme)
    {
        return options.Save(o => o.Theme = theme);
    }
}
