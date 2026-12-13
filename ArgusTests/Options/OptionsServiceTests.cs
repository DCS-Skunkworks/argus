using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Argus.Options;
using Argus.Options.Bios;

namespace ArgusTests.Options;

public class OptionsServiceTests
{
    private const string SettingsFileName = "settings.json";

    [Fact]
    public async Task Load_ExistingOptions_ReturnsOptions()
    {
        var fs = new MockFileSystem();
        var expected = new ApplicationOptions
        {
            Bios = new BiosOptions
            {
                DcsPath = "path",
                ListenerServers =
                [
                    new Server
                    {
                        Type = Server.ServerType.Udp,
                        IpAddress = "1.2.3.4",
                        SendPort = 1,
                        ReceivePort = 2,
                    },
                ],
            },
            Theme = Theme.Dark,
        };

        await fs.File.WriteAllTextAsync(
            SettingsFileName,
            JsonSerializer.Serialize(expected),
            TestContext.Current.CancellationToken
        );

        var os = new OptionsService(fs, string.Empty);
        await os.Load();

        Assert.Equivalent(expected, os.ApplicationOptions);
    }

    [Fact]
    public async Task Load_NewOptions_ReturnsDefault()
    {
        var options = await NewOptionsService();

        Assert.Equivalent(ApplicationOptions.Default(), options.ApplicationOptions);
    }

    [Fact]
    public async Task Reset_Options_Resets()
    {
        var fs = new MockFileSystem();
        var os = await NewOptionsService(fs);

        const Theme newTheme = Theme.Dark;

        await os.Save(o => o.Theme = newTheme);
        await os.Reset();

        os = await NewOptionsService(fs);
        Assert.Equivalent(ApplicationOptions.Default(), os.ApplicationOptions);
    }

    [Fact]
    public async Task Save_Options_Saves()
    {
        var fs = new MockFileSystem();
        var os = await NewOptionsService(fs);
        await os.Load();

        const Theme newTheme = Theme.Dark;

        await os.Save(o => o.Theme = newTheme);

        var options = await NewOptionsService(fs);
        Assert.Equal(newTheme, options.ApplicationOptions.Theme);
    }

    private static async Task<OptionsService> NewOptionsService(IFileSystem? fs = null)
    {
        fs ??= new MockFileSystem();
        var os = new OptionsService(fs, "dir");
        await os.Load();
        return os;
    }
}
