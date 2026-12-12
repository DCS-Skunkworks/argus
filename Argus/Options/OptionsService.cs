using System;
using System.IO;
using System.Text.Json;

namespace Argus.Options;

public class OptionsService : IWritableOptions, IBiosOptionsService
{
    private static readonly string SaveDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Argus"
    );
    private static readonly string SaveLocation = Path.Combine(SaveDirectory, "settings.json");

    // set in Load()
    private ApplicationOptions _options = null!;

    public ApplicationOptions ApplicationOptions =>
        _options ?? throw new Exception("Options not yet loaded");

    public IBiosOptions BiosOptions => ApplicationOptions.Bios;

    public void Load()
    {
        if (File.Exists(SaveLocation))
        {
            var contents = File.ReadAllText(SaveLocation);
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
        Directory.CreateDirectory(SaveDirectory);

        File.WriteAllText(SaveLocation, contents);
    }

    public void Reset()
    {
        LoadDefaultOptions();
    }
}
