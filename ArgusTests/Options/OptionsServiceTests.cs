using System.IO.Abstractions;
using System.Text.Json;
using Argus.Options;
using Argus.Options.Bios;
using Testably.Abstractions.Testing;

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
            CheckForBiosUpdates = false,
            CheckForAppUpdates = false,
        };

        await fs.File.WriteAllTextAsync(
            SettingsFileName,
            JsonSerializer.Serialize(expected),
            TestContext.Current.CancellationToken
        );

        var os = new OptionsService(fs, string.Empty);
        await os.Load();

        Assert.Equivalent(expected, os.ApplicationOptions);
        Assert.False(os.WasReset);
    }

    [Fact]
    public async Task Load_NewOptions_ReturnsDefault()
    {
        var options = await NewOptionsService();

        Assert.Equivalent(new ApplicationOptions(), options.ApplicationOptions);
        Assert.False(options.WasReset);
    }

    [Fact]
    public async Task Load_MissingOptions_ReturnsDefaultsForMissing()
    {
        var fs = new MockFileSystem();
        await WriteSettings(fs, """{"Theme":2}""");

        var os = await NewOptionsService(fs);

        var expected = new ApplicationOptions { Theme = Theme.Dark };
        Assert.Equivalent(expected, os.ApplicationOptions);
    }

    [Theory]
    [InlineData("{ not json", TestDisplayName = "Invalid JSON")]
    [InlineData("", TestDisplayName = "Empty file")]
    [InlineData("""{"Theme":"wrong"}""", TestDisplayName = "Wrong type")]
    [InlineData("null", TestDisplayName = "Null")]
    public async Task Load_DamagedOptions_ReturnsDefaultAndKeepsDamagedFile(string contents)
    {
        var fs = new MockFileSystem();
        await WriteSettings(fs, contents);

        var os = await NewOptionsService(fs);

        Assert.Equivalent(
            new ApplicationOptions
            {
                CompletedSetupVersion = ApplicationOptions.CurrentSetupVersion,
            },
            os.ApplicationOptions
        );
        Assert.True(os.WasReset);
        Assert.Equal(
            contents,
            await fs.File.ReadAllTextAsync(
                Path.Combine("dir", "settings.damaged.json"),
                TestContext.Current.CancellationToken
            )
        );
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
        Assert.Equivalent(new ApplicationOptions(), os.ApplicationOptions);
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

    private static async Task WriteSettings(MockFileSystem fs, string contents)
    {
        fs.Directory.CreateDirectory("dir");
        await fs.File.WriteAllTextAsync(
            Path.Combine("dir", SettingsFileName),
            contents,
            TestContext.Current.CancellationToken
        );
    }

    private static async Task<OptionsService> NewOptionsService(IFileSystem? fs = null)
    {
        fs ??= new MockFileSystem();
        var os = new OptionsService(fs, "dir");
        await os.Load();
        return os;
    }
}
