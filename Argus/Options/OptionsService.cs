using System;
using System.IO;
using System.Text.Json;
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

    public void Load()
    {
        if (fileSystem.Exists(_saveLocation))
        {
            var contents = fileSystem.ReadFile(_saveLocation);
            var data = JsonSerializer.Deserialize<ApplicationOptions>(contents);
            _options = data ?? LoadDefaultOptions();
        }
        else
        {
            LoadDefaultOptions();
        }
    }

    private ApplicationOptions LoadDefaultOptions()
    {
        _options = ApplicationOptions.Default();
        Save(_ => { });
        return _options;
    }

    public void Save(Action<ApplicationOptions> changeOptions)
    {
        changeOptions(_options);
        var contents = JsonSerializer.Serialize(_options);
        fileSystem.CreateDirectory(saveDirectory);

        fileSystem.WriteFile(_saveLocation, contents);
    }

    public void Reset()
    {
        LoadDefaultOptions();
    }
}
