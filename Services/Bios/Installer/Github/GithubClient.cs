using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Services.Bios.Installer.Github;

/// <inheritdoc/>
public class GithubClient(HttpClient client, ILogger<GithubClient> log) : IGithubClient
{
    private const string LatestReleasesUrl =
        "https://api.github.com/repos/DCS-Skunkworks/dcs-bios/releases?per_page=2";

    /// <inheritdoc/>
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

    /// <inheritdoc/>
    public async Task<Stream?> DownloadRelease(string assetUrl)
    {
        try
        {
            var result = await client.GetAsync(assetUrl);
            return await result.Content.ReadAsStreamAsync();
        }
        catch (Exception ex)
        {
            // probably a github rate limit. we'll just skip for now
            // network can also be offline
            log.LogError("exception downloading release from github: {Exception}", ex);
            return null;
        }
    }
}

[JsonSerializable(typeof(List<GithubReleaseResponse>))]
internal partial class GitHubJsonContext : JsonSerializerContext { }
