using System;
using System.Globalization;
using System.IO;
using System.IO.Abstractions;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Argus.Options;

public class OptionsService(IFileSystem fileSystem, string saveDirectory) : IWritableOptions
{
    // set in Load()
    private ApplicationOptions _options = new();

    public ApplicationOptions ApplicationOptions =>
        _options ?? throw new Exception("Options not yet loaded");

    public bool IsFailed { get; private set; }

    public string FilePath { get; } = fileSystem.Path.Combine(saveDirectory, "settings.json");

    public async Task Load()
    {
        if (!fileSystem.File.Exists(FilePath))
        {
            await LoadDefaultOptions();
            return;
        }

        if (await Read() is { } data)
        {
            _options = data;
            await SaveMissingTelemetryId();
        }
        else
        {
            IsFailed = true;
        }
    }

    private async Task<ApplicationOptions?> Read()
    {
        try
        {
            var contents = await fileSystem.File.ReadAllTextAsync(FilePath);
            return JsonSerializer.Deserialize<ApplicationOptions>(
                contents,
                OptionsJsonContext.Default.ApplicationOptions
            );
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private async Task LoadDefaultOptions()
    {
        _options = new ApplicationOptions();
        await Save(AddTelemetryId);
    }

    private async Task SaveMissingTelemetryId()
    {
        if (_options.TelemetryId is not null)
        {
            return;
        }

        try
        {
            await Save(AddTelemetryId);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public async Task Save(Action<ApplicationOptions> changeOptions)
    {
        changeOptions(_options);
        var contents = JsonSerializer.Serialize(
            _options,
            OptionsJsonContext.Default.ApplicationOptions
        );
        fileSystem.Directory.CreateDirectory(saveDirectory);

        await fileSystem.File.WriteAllTextAsync(FilePath, contents);
    }

    public async Task<bool> Reset()
    {
        try
        {
            if (fileSystem.File.Exists(FilePath))
            {
                fileSystem.File.Move(FilePath, NewBackupLocation());
            }

            await Save(AddTelemetryId);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        IsFailed = false;
        return true;
    }

    private static void AddTelemetryId(ApplicationOptions options)
    {
        options.TelemetryId ??= Guid.NewGuid();
    }

    private string NewBackupLocation()
    {
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture);
        return fileSystem.Path.Combine(saveDirectory, $"settings.backup-{timestamp}.json");
    }
}

[JsonSourceGenerationOptions(RespectNullableAnnotations = true)]
[JsonSerializable(typeof(ApplicationOptions))]
internal partial class OptionsJsonContext : JsonSerializerContext { }
