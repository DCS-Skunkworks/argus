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
    public void Load_ExistingOptions_ReturnsOptions()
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

        fs.WriteFile(SettingsFileName, JsonSerializer.Serialize(expected));

        var os = new OptionsService(fs, string.Empty);
        os.Load();

        Assert.Equivalent(expected, os.ApplicationOptions);
    }

    [Fact]
    public void Load_NewOptions_ReturnsDefault()
    {
        var options = NewOptionsService();

        Assert.Equivalent(ApplicationOptions.Default(), options.ApplicationOptions);
    }

    [Fact]
    public void Reset_Options_Resets()
    {
        var fs = new MemoryFileSystem();
        var os = NewOptionsService(fs);

        const Theme newTheme = Theme.Dark;

        os.Save(o => o.Theme = newTheme);
        os.Reset();

        os = NewOptionsService(fs);
        Assert.Equivalent(ApplicationOptions.Default(), os.ApplicationOptions);
    }

    [Fact]
    public void Save_Options_Saves()
    {
        var fs = new MemoryFileSystem();
        var os = NewOptionsService(fs);
        os.Load();

        const Theme newTheme = Theme.Dark;

        os.Save(o => o.Theme = newTheme);

        var options = NewOptionsService(fs);
        Assert.Equal(newTheme, options.ApplicationOptions.Theme);
    }

    private static OptionsService NewOptionsService(IFileSystem? fs = null)
    {
        fs ??= new MemoryFileSystem();
        var os = new OptionsService(fs, string.Empty);
        os.Load();
        return os;
    }

    private class MemoryFileSystem : IFileSystem
    {
        private readonly Dictionary<string, string> _files = [];

        public string ReadFile(string path)
        {
            return _files[path];
        }

        public void WriteFile(string path, string contents)
        {
            _files[path] = contents;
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
