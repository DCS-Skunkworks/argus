using System;
using System.IO.Abstractions;
using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Argus.Bios.Installer.Github;

public class GithubClient(HttpClient client, IFileSystem fileSystem, ILogger<GithubClient> log)
    : IGithubClient
{
    private const string LatestReleaseUrl =
        "https://api.github.com/repos/DCS-Skunkworks/dcs-bios/releases/latest";

    public async Task<GithubReleaseResponse?> GetLatestRelease()
    {
        try
        {
            var result = await client.GetAsync(LatestReleaseUrl);
            return await result.Content.ReadFromJsonAsync<GithubReleaseResponse>();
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
