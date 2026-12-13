using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Argus.Bios.Installer.Github;

public record GithubReleaseResponse(
    [property: JsonPropertyName("tag_name")] string TagName,
    string Name,
    bool Draft,
    bool Prerelease,
    [property: JsonPropertyName("html_url")] string HtmlUrl,
    List<GithubAsset> Assets
);
