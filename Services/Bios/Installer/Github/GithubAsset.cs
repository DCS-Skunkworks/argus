using System.Text.Json.Serialization;

namespace Services.Bios.Installer.Github;

/// <summary>
/// A GitHub Asset.
/// </summary>
/// <param name="Name">The name of the asset</param>
/// <param name="BrowserDownloadUrl">The url to download the asset</param>
public record GithubAsset(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("browser_download_url")] string BrowserDownloadUrl
);
