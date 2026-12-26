using System;
using System.IO.Abstractions;
using System.Reflection;
using System.Threading.Tasks;
using Argus.Options;
using Argus.Services;
using Argus.ViewModels;
using Argus.ViewModels.Dialogs;
using Argus.ViewModels.Home;
using Argus.ViewModels.Setup;
using Argus.Views;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using PostHog;
using Serilog;
using Services.Bios.Client;
using Services.Bios.Installer;
using Services.Bios.Installer.Github;
using Services.Dcs;
using Services.Hardware;
using Testably.Abstractions;

namespace Argus;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    // project tokens are safe to share publicly
    private const string PosthogProjectToken = "phc_znxcaKR42wRbPrdNYcEwjUu7puUSdeGks7YthMmwVDne";

    public override void OnFrameworkInitializationCompleted()
    {
        var collection = new ServiceCollection();

        var fs = new RealFileSystem();

        const string logPath = "logs/log.txt";

#if RELEASE
        var filePath = fs.Path.Combine(SaveDirectory(fs), logPath);
#else
        // ReSharper disable once InlineTemporaryVariable
        const string filePath = logPath;
#endif

        collection.AddLogging(b =>
        {
            b.AddConsole()
                .AddSerilog(
                    new LoggerConfiguration()
                        .WriteTo.File(filePath, rollingInterval: RollingInterval.Day)
                        .CreateLogger()
                );

            b.AddOpenTelemetry(l =>
            {
                l.SetResourceBuilder(
                    ResourceBuilder
                        .CreateDefault()
                        .AddService(
                            "argus",
                            serviceVersion: Assembly
                                .GetExecutingAssembly()
                                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                                ?.InformationalVersion
                        )
                );

                l.IncludeFormattedMessage = true;
                l.IncludeScopes = true;

                l.AddOtlpExporter(o =>
                {
                    o.Endpoint = new Uri("https://eu.i.posthog.com/i/v1/logs");
                    o.Protocol = OtlpExportProtocol.HttpProtobuf;
                    o.Headers = $"Authorization=Bearer {PosthogProjectToken}";
                });
            });
        });

        var posthog = new PostHogClient(
            new PostHogOptions
            {
                ProjectToken = PosthogProjectToken,
                HostUrl = new Uri("https://eu.i.posthog.com"),
            }
        );

        collection.AddSingleton<IPostHogClient>(posthog);

        // view models
        collection.AddTransient<MainViewModel>();
        collection.AddSingleton<HomeViewModel>();
        collection.AddSingleton<HomeServerViewModel>();
        collection.AddSingleton<SettingsViewModel>();
        collection.AddSingleton<SetupViewModel>();
        collection.AddSingleton<SetupFindDcsViewModel>();
        collection.AddSingleton<SetupInstallViewModel>();
        collection.AddSingleton<SetupReadyViewModel>();
        collection.AddSingleton<SettingsFailedDialogViewModel>();

        // ui services
        collection.AddSingleton<IThemeService, ThemeService>();
        collection.AddSingleton<ILanguageService, LanguageService>();
        collection.AddSingleton<IFolderService, FolderService>();
        collection.AddSingleton<IDialogService, DialogService>();
        collection.AddSingleton<IAppUpdateService, AppUpdateService>();
        collection.AddSingleton<IAppLifetimeService, AppLifetimeService>();

        // services
        collection.AddHttpClient<IGithubClient, GithubClient>(c =>
        {
            c.DefaultRequestHeaders.Add("User-Agent", "DCS-Skunkworks/Argus");
        });
        collection.AddSingleton<IBiosInstallerService, BiosInstallerService>();

        collection.AddSingleton<IBiosConfigService, BiosConfigService>();
        collection.AddSingleton<IBiosClientFactoryService, BiosClientFactoryService>();

        collection.AddSingleton<IDcsLocatorService, DcsLocatorService>();

        collection.AddSingleton<IHidService, HidService>();

        // options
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
        services
            .GetRequiredService<ILanguageService>()
            .Apply(services.GetRequiredService<IOptions>().ApplicationOptions.Language);

        var viewModel = services.GetRequiredService<MainViewModel>();

        services.GetRequiredService<ILogger<App>>().LogInformation("Starting application...");

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { DataContext = viewModel };
            desktop.MainWindow.Opened += (_, _) => viewModel.StartCommand.Execute(null);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static string SaveDirectory(RealFileSystem fileSystem)
    {
        return fileSystem.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Argus"
        );
    }
}
