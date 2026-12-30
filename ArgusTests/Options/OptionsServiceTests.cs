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
            TelemetryId = Guid.NewGuid(),
        };

        await fs.File.WriteAllTextAsync(
            SettingsFileName,
            JsonSerializer.Serialize(expected),
            TestContext.Current.CancellationToken
        );

        var os = new OptionsService(fs, string.Empty);
        await os.Load();

        Assert.Equivalent(expected, os.ApplicationOptions);
        Assert.False(os.IsFailed);
    }

    [Fact]
    public async Task Load_NewOptions_ReturnsDefault()
    {
        var options = await NewOptionsService();

        var expected = new ApplicationOptions
        {
            TelemetryId = options.ApplicationOptions.TelemetryId,
        };
        Assert.Equivalent(expected, options.ApplicationOptions);
        Assert.False(options.IsFailed);
    }

    [Fact]
    public async Task Load_NewOptions_SavesTelemetryId()
    {
        var fs = new MockFileSystem();
        var os = await NewOptionsService(fs);

        var reloaded = await NewOptionsService(fs);

        Assert.NotNull(os.ApplicationOptions.TelemetryId);
        Assert.Equal(os.ApplicationOptions.TelemetryId, reloaded.ApplicationOptions.TelemetryId);
    }

    [Fact]
    public async Task Load_OptionsWithoutTelemetryId_SavesNewId()
    {
        var fs = new MockFileSystem();
        await WriteSettings(fs, """{"Theme":2}""");
        var os = await NewOptionsService(fs);

        var reloaded = await NewOptionsService(fs);

        Assert.NotNull(os.ApplicationOptions.TelemetryId);
        Assert.Equal(os.ApplicationOptions.TelemetryId, reloaded.ApplicationOptions.TelemetryId);
        Assert.Equal(Theme.Dark, reloaded.ApplicationOptions.Theme);
    }

    [Fact]
    public async Task Load_UnsavableTelemetryId_KeepsIdInMemory()
    {
        const string contents = """{"Theme":2}""";
        var fs = new MockFileSystem();
        await WriteSettings(fs, contents);
        fs.WithDrive(d => d.SetTotalSize(contents.Length));

        var os = await NewOptionsService(fs);

        Assert.NotNull(os.ApplicationOptions.TelemetryId);
        Assert.False(os.IsFailed);
    }

    [Fact]
    public async Task Load_MissingOptions_ReturnsDefaultsForMissing()
    {
        var fs = new MockFileSystem();
        await WriteSettings(fs, """{"Theme":2}""");

        var os = await NewOptionsService(fs);

        var expected = new ApplicationOptions
        {
            Theme = Theme.Dark,
            TelemetryId = os.ApplicationOptions.TelemetryId,
        };
        Assert.Equivalent(expected, os.ApplicationOptions);
    }

    [Theory]
    [InlineData("{ not json", TestDisplayName = "Invalid JSON")]
    [InlineData("", TestDisplayName = "Empty file")]
    [InlineData("""{"Theme":"wrong"}""", TestDisplayName = "Wrong type")]
    [InlineData("null", TestDisplayName = "Null")]
    [InlineData("""{"Bios":null}""", TestDisplayName = "Null value")]
    public async Task Load_InvalidOptions_ReturnsDefaultAndKeepsFile(string contents)
    {
        var fs = new MockFileSystem();
        await WriteSettings(fs, contents);

        var os = await NewOptionsService(fs);

        Assert.Equivalent(new ApplicationOptions(), os.ApplicationOptions);
        Assert.True(os.IsFailed);
        Assert.Equal(contents, await ReadFile(fs, SettingsFileName));
        Assert.Empty(await ReadBackups(fs));
    }

    [Fact]
    public async Task Load_LockedOptions_ReturnsDefault()
    {
        var fs = new MockFileSystem();
        await WriteSettings(fs, """{"Theme":2}""");
        await using var lockedFile = fs.File.Open(
            Path.Combine("dir", SettingsFileName),
            FileMode.Open,
            FileAccess.Read,
            FileShare.None
        );

        var os = await NewOptionsService(fs);

        Assert.Equivalent(new ApplicationOptions(), os.ApplicationOptions);
        Assert.True(os.IsFailed);
    }

    [Fact]
    public async Task Reset_InvalidOptions_KeepsFileAndSavesDefaults()
    {
        const string contents = "{ not json";
        var fs = new MockFileSystem();
        await WriteSettings(fs, contents);
        var os = await NewOptionsService(fs);

        var isReset = await os.Reset();

        Assert.True(isReset);
        Assert.False(os.IsFailed);
        Assert.Equal([contents], await ReadBackups(fs));
        var reloaded = await NewOptionsService(fs);
        Assert.False(reloaded.IsFailed);
        Assert.NotNull(os.ApplicationOptions.TelemetryId);
        var expected = new ApplicationOptions { TelemetryId = os.ApplicationOptions.TelemetryId };
        Assert.Equivalent(expected, reloaded.ApplicationOptions);
    }

    [Fact]
    public async Task Reset_DeletedOptions_SavesDefaults()
    {
        var fs = new MockFileSystem();
        await WriteSettings(fs, "{ not json");
        var os = await NewOptionsService(fs);
        fs.File.Delete(Path.Combine("dir", SettingsFileName));

        var isReset = await os.Reset();

        Assert.True(isReset);
        Assert.False(os.IsFailed);
        var reloaded = await NewOptionsService(fs);
        Assert.False(reloaded.IsFailed);
        Assert.NotNull(os.ApplicationOptions.TelemetryId);
        var expected = new ApplicationOptions { TelemetryId = os.ApplicationOptions.TelemetryId };
        Assert.Equivalent(expected, reloaded.ApplicationOptions);
    }

    [Fact]
    public async Task Reset_FullDisk_KeepsBackup()
    {
        const string contents = "{ not json";
        var fs = new MockFileSystem();
        await WriteSettings(fs, contents);
        var os = await NewOptionsService(fs);
        fs.WithDrive(d => d.SetTotalSize(contents.Length));

        Assert.False(await os.Reset());
        Assert.False(await os.Reset());

        Assert.True(os.IsFailed);
        Assert.Contains(contents, await ReadBackups(fs));
    }

    [Fact]
    public async Task Reset_ExistingBackup_KeepsBoth()
    {
        const string oldBackup = "old backup";
        const string contents = "{ not json";
        var fs = new MockFileSystem();
        await WriteSettings(fs, contents);
        await fs.File.WriteAllTextAsync(
            Path.Combine("dir", "settings.backup-2026-01-01-120000.json"),
            oldBackup,
            TestContext.Current.CancellationToken
        );
        var os = await NewOptionsService(fs);

        Assert.True(await os.Reset());

        Assert.Equivalent(new[] { oldBackup, contents }, await ReadBackups(fs), strict: true);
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

    private static Task<string> ReadFile(MockFileSystem fs, string fileName)
    {
        return fs.File.ReadAllTextAsync(
            Path.Combine("dir", fileName),
            TestContext.Current.CancellationToken
        );
    }

    private static async Task<string[]> ReadBackups(MockFileSystem fs)
    {
        var files = fs.Directory.GetFiles("dir", "settings.backup-*.json");
        return await Task.WhenAll(
            files.Select(f => fs.File.ReadAllTextAsync(f, TestContext.Current.CancellationToken))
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
