using System.Text.Json.Serialization;

namespace Argus.Bios.Installer.Github;

public record GithubAsset(
    string Name,
    [property: JsonPropertyName("browser_download_url")] string BrowserDownloadUrl
);
