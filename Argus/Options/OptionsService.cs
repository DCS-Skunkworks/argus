using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Argus.Options.Bios;
using Argus.Options.File;

namespace Argus.Options;

public class OptionsService(IFileSystem fileSystem, string saveDirectory)
    : IWritableOptions,
        IBiosOptionsService
{
    private readonly string _saveLocation = Path.Combine(saveDirectory, "settings.json");

    // set in Load()
    private ApplicationOptions _options = ApplicationOptions.Default();

    public ApplicationOptions ApplicationOptions =>
        _options ?? throw new Exception("Options not yet loaded");

    public IBiosOptions BiosOptions => ApplicationOptions.Bios;

    public async Task Load()
    {
        if (fileSystem.Exists(_saveLocation))
        {
            var contents = await fileSystem.ReadFileAsync(_saveLocation);
            var data = JsonSerializer.Deserialize<ApplicationOptions>(contents);
            _options = data ?? await LoadDefaultOptions();
        }
        else
        {
            await LoadDefaultOptions();
        }
    }

    private async Task<ApplicationOptions> LoadDefaultOptions()
    {
        _options = ApplicationOptions.Default();
        await Save(_ => { });
        return _options;
    }

    public async Task Save(Action<ApplicationOptions> changeOptions)
    {
        changeOptions(_options);
        var contents = JsonSerializer.Serialize(_options);
        fileSystem.CreateDirectory(saveDirectory);

        await fileSystem.WriteFileAsync(_saveLocation, contents);
    }

    public async Task Reset()
    {
        await LoadDefaultOptions();
    }
}
