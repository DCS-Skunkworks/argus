using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Services.Bios.Installer.Github;

/// <summary>
/// A GitHub release object.
/// </summary>
/// <param name="TagName">The tag of the release</param>
/// <param name="Name">The name of the release</param>
/// <param name="Draft">Whether the release is a draft</param>
/// <param name="Prerelease">Whether the release is a prerelease</param>
/// <param name="HtmlUrl">The url of the release</param>
/// <param name="Assets">Assets attached to the release</param>
/// <param name="Body">The body content of the release (release notes, etc.)</param>
public record GithubReleaseResponse(
    [property: JsonPropertyName("tag_name")] string TagName,
    string Name,
    [property: JsonPropertyName("draft")] bool Draft,
    [property: JsonPropertyName("prerelease")] bool Prerelease,
    [property: JsonPropertyName("html_url")] string HtmlUrl,
    [property: JsonPropertyName("assets")] List<GithubAsset> Assets,
    [property: JsonPropertyName("body")] string Body
);
