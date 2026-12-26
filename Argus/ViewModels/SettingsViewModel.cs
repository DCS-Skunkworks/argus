using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Argus.Localization;
using Argus.Options;
using Argus.Options.Bios;
using Argus.Services;
using Argus.ViewModels.Setup;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RentADeveloper.ResXLocalization;

namespace Argus.ViewModels;

public partial class SettingsViewModel(
    IWritableOptions options,
    IThemeService themes,
    ILanguageService languages,
    IAppUpdateService appUpdates,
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

    public IReadOnlyList<Language> Languages { get; } = languages.Supported;

    [ObservableProperty]
    public partial Language Language { get; set; } = languages.Current;

    partial void OnLanguageChanged(Language value)
    {
        languages.Apply(value.Code);
        SaveLanguageCommand.Execute(value);
    }

    [ObservableProperty]
    public partial bool CheckForBiosUpdates { get; set; } =
        options.ApplicationOptions.CheckForBiosUpdates;

    partial void OnCheckForBiosUpdatesChanged(bool value)
    {
        SaveCheckForBiosUpdatesCommand.Execute(value);
    }

    [ObservableProperty]
    public partial bool CheckForAppUpdates { get; set; } =
        options.ApplicationOptions.CheckForAppUpdates;

    partial void OnCheckForAppUpdatesChanged(bool value)
    {
        appUpdates.SetEnabled(value);
        SaveCheckForAppUpdatesCommand.Execute(value);
    }

    public string InstalledAppVersion => $"v{appUpdates.InstalledVersion}";

    [ObservableProperty]
    public partial string? LatestAppVersion { get; set; }

    [ObservableProperty]
    public partial ResourceKey AppVersionText { get; set; } =
        SettingsKeys.Updates_Version_Installed;

    [RelayCommand]
    private async Task CheckForNewVersion()
    {
        AppVersionText = SettingsKeys.Updates_Version_Checking;
        var check = await appUpdates.Check();
        LatestAppVersion = $"v{check.Data}";
        AppVersionText = check.Status switch
        {
            AppUpdateStatus.Found => SettingsKeys.Updates_Version_Available,
            AppUpdateStatus.UpToDate => SettingsKeys.Updates_Version_Installed,
            AppUpdateStatus.Failed => SettingsKeys.Updates_Version_Failed,
            _ => throw new ArgumentOutOfRangeException(nameof(check)),
        };
    }

    [RelayCommand]
    private async Task Browse()
    {
        var path = await folderService.PickFolder(CommonKeys.DcsFolder_Pick);
        if (path is null)
        {
            return;
        }

        await options.Save(o => o.Bios.DcsPath = path);
    }

    [RelayCommand]
    private Task SaveCheckForBiosUpdates(bool value)
    {
        return options.Save(o => o.CheckForBiosUpdates = value);
    }

    [RelayCommand]
    private Task SaveCheckForAppUpdates(bool value)
    {
        return options.Save(o => o.CheckForAppUpdates = value);
    }

    [RelayCommand]
    private Task SaveTheme(Theme theme)
    {
        return options.Save(o => o.Theme = theme);
    }

    [RelayCommand]
    private Task SaveLanguage(Language language)
    {
        return options.Save(o => o.Language = language.Code);
    }
}
