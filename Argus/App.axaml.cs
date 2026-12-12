using System;
using System.IO;
using System.IO.Abstractions;
using System.Threading.Tasks;
using Argus.Options;
using Argus.Options.Bios;
using Argus.ViewModels;
using Argus.Views;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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

        collection.AddTransient<MainViewModel>();

        var fs = new FileSystem();
        var os = new OptionsService(fs, SaveDirectory());
        var loadTask = new Task(async () => await os.Load());
        loadTask.RunSynchronously();

        collection.AddSingleton<IOptions>(os);
        collection.AddSingleton<IWritableOptions>(os);
        collection.AddSingleton<IBiosOptionsService>(os);

        var services = collection.BuildServiceProvider();

        var viewModel = services.GetRequiredService<MainViewModel>();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { DataContext = viewModel };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static string SaveDirectory()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Argus"
        );
    }
}
