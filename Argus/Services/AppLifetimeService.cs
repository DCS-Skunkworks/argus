using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace Argus.Services;

public class AppLifetimeService : IAppLifetimeService
{
    public void Close()
    {
        (
            Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime
        )?.Shutdown();
    }
}
