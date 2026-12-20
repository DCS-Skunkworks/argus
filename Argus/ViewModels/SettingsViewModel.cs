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
    IFolderPickerService folderPicker,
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

    [RelayCommand]
    private async Task Browse()
    {
        var path = await folderPicker.PickFolder("Choose your DCS Saved Games folder");
        if (path is null)
        {
            return;
        }

        await options.Save(o => o.Bios.DcsPath = path);
    }

    [RelayCommand]
    private Task SaveTheme(Theme theme)
    {
        return options.Save(o => o.Theme = theme);
    }
}
