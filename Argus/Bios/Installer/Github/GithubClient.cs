using System;
using System.IO.Abstractions;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Argus.Bios.Installer.Github;

public class GithubClient(
    IHttpClientFactory httpClientFactory,
    IFileSystem fileSystem,
    ILogger<GithubClient> log
) : IGithubClient
{
    private const string LatestReleaseUrl =
        "https://api.github.com/repos/DCS-Skunkworks/dcs-bios/releases/latest";

    public async Task<GithubReleaseResponse?> GetLatestRelease()
    {
        try
        {
            var client = httpClientFactory.CreateClient();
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

    public async Task<bool> DownloadRelease(string assetUrl, string path)
    {
        try
        {
            var client = httpClientFactory.CreateClient();
            var result = await client.GetAsync(assetUrl);
            await using var contentStream = await result.Content.ReadAsStreamAsync();
            await using var zip = new ZipArchive(contentStream);

            await zip.ExtractToDirectoryAsync(path);
        }
        catch (Exception ex)
        {
            // probably a github rate limit. we'll just skip for now
            // network can also be offline
            log.LogError("exception downloading release from github: {Exception}", ex);
            return false;
        }

        return true;
    }
}
