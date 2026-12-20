using System;
using System.IO.Abstractions;
using System.Threading.Tasks;
using Argus.Bios.Client;
using Argus.Bios.Installer;
using Argus.Bios.Installer.Github;
using Argus.Dcs;
using Argus.Options;
using Argus.Services;
using Argus.ViewModels;
using Argus.ViewModels.Setup;
using Argus.Views;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Testably.Abstractions;

namespace Argus;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var collection = new ServiceCollection();

        collection.AddLogging(b => b.AddConsole());

        // view models
        collection.AddTransient<MainViewModel>();
        collection.AddSingleton<OverviewViewModel>();
        collection.AddSingleton<SettingsViewModel>();
        collection.AddSingleton<SetupViewModel>();
        collection.AddSingleton<SetupFindDcsViewModel>();
        collection.AddSingleton<SetupInstallViewModel>();
        collection.AddSingleton<SetupReadyViewModel>();

        // ui services
        collection.AddSingleton<IThemeService, ThemeService>();
        collection.AddSingleton<IFolderService, FolderService>();

        // services
        collection.AddHttpClient<IGithubClient, GithubClient>(c =>
        {
            c.DefaultRequestHeaders.Add("User-Agent", "DCS-Skunkworks/Argus");
        });
        collection.AddSingleton<IBiosInstallerService, BiosInstallerService>();

        collection.AddSingleton<IBiosConfigService, BiosConfigService>();
        collection.AddSingleton<IBiosClientFactoryService, BiosClientFactoryService>();

        collection.AddSingleton<IDcsLocatorService, DcsLocatorService>();

        // options
        var fs = new RealFileSystem();
        var os = new OptionsService(fs, SaveDirectory(fs));
        var loadTask = Task.Run(async () => await os.Load());
        loadTask.GetAwaiter().GetResult();

        collection.AddSingleton<IOptions>(os);
        collection.AddSingleton<IWritableOptions>(os);
        collection.AddSingleton<IFileSystem>(fs);

        var services = collection.BuildServiceProvider();

        services
            .GetRequiredService<IThemeService>()
            .Apply(services.GetRequiredService<IOptions>().ApplicationOptions.Theme);

        var viewModel = services.GetRequiredService<MainViewModel>();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { DataContext = viewModel };
            viewModel.StartCommand.Execute(null);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static string SaveDirectory(IFileSystem fileSystem)
    {
        return fileSystem.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Argus"
        );
    }
}
