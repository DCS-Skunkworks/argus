using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Services.Bios.Installer.Github;

public class GithubClient(HttpClient client, IFileSystem fileSystem, ILogger<GithubClient> log)
    : IGithubClient
{
    private const string LatestReleasesUrl =
        "https://api.github.com/repos/DCS-Skunkworks/dcs-bios/releases?per_page=2";

    public async Task<GithubReleaseResponse?> GetLatestRelease(bool prerelease = false)
    {
        try
        {
            var result = await client.GetAsync(LatestReleasesUrl);
            var releases = await result.Content.ReadFromJsonAsync<List<GithubReleaseResponse>>(
                GitHubJsonContext.Default.ListGithubReleaseResponse
            );
            return releases?.First(r => r.Prerelease == prerelease);
        }
        catch (Exception ex)
        {
            // probably a github rate limit. we'll just skip for now
            // network can also be offline
            log.LogError("exception fetching latest version from github: {Exception}", ex);
            return null;
        }
    }

    public async Task<string?> DownloadRelease(string assetUrl, string path, string name)
    {
        var destination = fileSystem.Path.Combine(path, name);
        try
        {
            var result = await client.GetAsync(assetUrl);
            await using var contentStream = await result.Content.ReadAsStreamAsync();
            fileSystem.Directory.CreateDirectory(path);
            await using var fileStream = fileSystem.File.OpenWrite(destination);
            await contentStream.CopyToAsync(fileStream);
        }
        catch (Exception ex)
        {
            // probably a github rate limit. we'll just skip for now
            // network can also be offline
            log.LogError("exception downloading release from github: {Exception}", ex);
            return null;
        }

        return destination;
    }
}

[JsonSerializable(typeof(List<GithubReleaseResponse>))]
internal partial class GitHubJsonContext : JsonSerializerContext { }
