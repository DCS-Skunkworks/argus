using System.Text.Json;
using System.Text.Json.Serialization;
using Argus.Options;
using Argus.Options.Bios;
using Argus.Options.File;

namespace ArgusTests.Options;

public class OptionsServiceTests
{
    private const string SettingsFileName = "settings.json";

    [Fact]
    public async Task Load_ExistingOptions_ReturnsOptions()
    {
        var fs = new MemoryFileSystem();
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

        fs.WriteFileAsync(SettingsFileName, JsonSerializer.Serialize(expected));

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
        var fs = new MemoryFileSystem();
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
        var fs = new MemoryFileSystem();
        var os = await NewOptionsService(fs);
        await os.Load();

        const Theme newTheme = Theme.Dark;

        await os.Save(o => o.Theme = newTheme);

        var options = await NewOptionsService(fs);
        Assert.Equal(newTheme, options.ApplicationOptions.Theme);
    }

    private static async Task<OptionsService> NewOptionsService(IFileSystem? fs = null)
    {
        fs ??= new MemoryFileSystem();
        var os = new OptionsService(fs, string.Empty);
        await os.Load();
        return os;
    }

    private class MemoryFileSystem : IFileSystem
    {
        private readonly Dictionary<string, string> _files = [];

        public Task<string> ReadFileAsync(string path)
        {
            return Task.FromResult(_files[path]);
        }

        public Task WriteFileAsync(string path, string contents)
        {
            _files[path] = contents;
            return Task.CompletedTask;
        }

        public async IAsyncEnumerable<string> ReadLinesAsync(string path)
        {
            foreach (var line in await ReadAllLinesAsync(path))
            {
                yield return line;
            }
        }

        public async Task<string[]> ReadAllLinesAsync(string path)
        {
            return (await ReadFileAsync(path)).Split(Environment.NewLine);
        }

        public async Task WriteAllLinesAsync(string path, IEnumerable<string> contents)
        {
            await WriteFileAsync(path, string.Join(Environment.NewLine, contents));
        }

        public void CreateDirectory(string path)
        {
            // no-op
        }

        public bool Exists(string path)
        {
            return _files.ContainsKey(path);
        }
    }
}
