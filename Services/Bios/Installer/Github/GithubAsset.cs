using System.Text.Json.Serialization;

namespace Services.Bios.Installer.Github;

public record GithubAsset(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("browser_download_url")] string BrowserDownloadUrl
);
