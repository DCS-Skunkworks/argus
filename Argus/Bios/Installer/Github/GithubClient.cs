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
            log.LogWarning("exception fetching latest version from github: {Exception}", ex);
            return null;
        }
    }

    public async Task<IDirectoryInfo?> DownloadRelease(GithubReleaseResponse release)
    {
        log.LogInformation("downloading latest version of dcs-bios");
        var latestRelease = release;

        var asset = latestRelease.Assets.FirstOrDefault(a =>
            a.Name == $"DCS-BIOS_{latestRelease.TagName}.zip"
        );

        if (asset is null)
        {
            log.LogWarning("unable to find release asset");
            return null;
        }

        var client = httpClientFactory.CreateClient();
        var result = await client.GetAsync(asset.BrowserDownloadUrl);
        await using var contentStream = await result.Content.ReadAsStreamAsync();
        await using var zip = new ZipArchive(contentStream);

        var temporaryDownloadLocation = fileSystem.Directory.CreateTempSubdirectory();
        // todo: figure out a way to test this
        await zip.ExtractToDirectoryAsync(temporaryDownloadLocation.FullName);

        return temporaryDownloadLocation;
    }
}
