using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Argus.Localization;
using Argus.Options;
using Argus.Options.Bios;
using Argus.Services;
using Argus.ViewModels.Dialogs;
using Argus.ViewModels.Setup;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RentADeveloper.ResXLocalization;
using Services.Bios.Installer;

namespace Argus.ViewModels;

public partial class SettingsViewModel(
    IWritableOptions options,
    IThemeService themes,
    ILanguageService languages,
    IAppUpdateService appUpdates,
    IFolderService folderService,
    IBiosInstallerService installer,
    IDialogService dialogs,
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

    [ObservableProperty]
    public partial bool IsTelemetryEnabled { get; set; } =
        options.ApplicationOptions.IsTelemetryEnabled;

    partial void OnIsTelemetryEnabledChanged(bool value)
    {
        SaveIsTelemetryEnabledCommand.Execute(value);
    }

    [ObservableProperty]
    public partial Guid? TelemetryId { get; set; } = options.ApplicationOptions.TelemetryId;

    public string InstalledAppVersion => $"v{appUpdates.InstalledVersion}";

    [ObservableProperty]
    public partial string? LatestAppVersion { get; set; }

    [ObservableProperty]
    public partial ResourceKey AppVersionText { get; set; } =
        SettingsKeys.Updates_Version_Installed;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UninstallCommand))]
    [NotifyPropertyChangedFor(nameof(UninstallText))]
    public partial bool IsInstalled { get; set; }

    public ResourceKey UninstallText =>
        IsInstalled ? SettingsKeys.Uninstall_Text : CommonKeys.Bios_NotInstalled;

    [ObservableProperty]
    public partial bool IsUninstallFailed { get; set; }

    [RelayCommand]
    private async Task Load()
    {
        IsUninstallFailed = false;
        IsTelemetryEnabled = options.ApplicationOptions.IsTelemetryEnabled;
        TelemetryId = options.ApplicationOptions.TelemetryId;
        if (options.ApplicationOptions.Bios.DcsBiosPath is not { } path)
        {
            IsInstalled = false;
            return;
        }

        var installed = true;

        try
        {
            await installer.GetCurrentVersion(path);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            installed = false;
        }
        catch (Exception) { }

        IsInstalled = installed;
    }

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
        await LoadCommand.ExecuteAsync(null);
    }

    [RelayCommand(CanExecute = nameof(IsInstalled))]
    private async Task Uninstall()
    {
        var confirmation = new ConfirmDialogViewModel(
            SettingsKeys.Uninstall_Dialog_Title,
            SettingsKeys.Uninstall_Text,
            SettingsKeys.Uninstall_Label,
            isDanger: true,
            iconPath: "/Assets/Icons/trash.svg"
        );
        if (!await dialogs.ShowInApp(confirmation))
        {
            return;
        }

        IsUninstallFailed = false;
        var isFailed = false;
        try
        {
            await installer.Uninstall(options.ApplicationOptions.Bios.DcsBiosPath!);
        }
        catch (Exception)
        {
            isFailed = true;
        }

        await LoadCommand.ExecuteAsync(null);
        IsUninstallFailed = isFailed;
    }

    [RelayCommand]
    private Task GenerateTelemetryId()
    {
        TelemetryId = Guid.NewGuid();
        return options.Save(o => o.TelemetryId = TelemetryId);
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
    private Task SaveIsTelemetryEnabled(bool value)
    {
        return options.Save(o => o.IsTelemetryEnabled = value);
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
