using System;
using System.IO.Abstractions;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Argus.Options;

public class OptionsService(IFileSystem fileSystem, string saveDirectory) : IWritableOptions
{
    private readonly string _saveLocation = fileSystem.Path.Combine(saveDirectory, "settings.json");
    private readonly string _damagedLocation = fileSystem.Path.Combine(
        saveDirectory,
        "settings.damaged.json"
    );

    // set in Load()
    private ApplicationOptions _options = new();

    public ApplicationOptions ApplicationOptions =>
        _options ?? throw new Exception("Options not yet loaded");

    public bool WasReset { get; private set; }

    public async Task Load()
    {
        if (!fileSystem.File.Exists(_saveLocation))
        {
            await LoadDefaultOptions();
            return;
        }

        var contents = await fileSystem.File.ReadAllTextAsync(_saveLocation);
        var data = Deserialize(contents);
        if (data is null)
        {
            fileSystem.File.Move(_saveLocation, _damagedLocation, overwrite: true);
            WasReset = true;
            _options = new ApplicationOptions();
            await Save(o => o.CompletedSetupVersion = ApplicationOptions.CurrentSetupVersion);
        }
        else
        {
            _options = data;
        }
    }

    private static ApplicationOptions? Deserialize(string contents)
    {
        try
        {
            return JsonSerializer.Deserialize<ApplicationOptions>(
                contents,
                OptionsJsonContext.Default.ApplicationOptions
            );
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task LoadDefaultOptions()
    {
        _options = new ApplicationOptions();
        await Save(_ => { });
    }

    public async Task Save(Action<ApplicationOptions> changeOptions)
    {
        changeOptions(_options);
        var contents = JsonSerializer.Serialize(
            _options,
            OptionsJsonContext.Default.ApplicationOptions
        );
        fileSystem.Directory.CreateDirectory(saveDirectory);

        await fileSystem.File.WriteAllTextAsync(_saveLocation, contents);
    }

    public async Task Reset()
    {
        await LoadDefaultOptions();
    }
}

[JsonSerializable(typeof(ApplicationOptions))]
internal partial class OptionsJsonContext : JsonSerializerContext { }
