using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Services.Bios.Installer.Github;

public record GithubReleaseResponse(
    [property: JsonPropertyName("tag_name")] string TagName,
    string Name,
    [property: JsonPropertyName("draft")] bool Draft,
    [property: JsonPropertyName("prerelease")] bool Prerelease,
    [property: JsonPropertyName("html_url")] string HtmlUrl,
    [property: JsonPropertyName("assets")] List<GithubAsset> Assets,
    [property: JsonPropertyName("body")] string Body
);
