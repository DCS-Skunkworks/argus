using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using Argus.Bios.Installer;
using Argus.Bios.Installer.Github;
using Argus.Options;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArgusTests.Bios.Installer;

public class BiosInstallerServiceTests
{
    #region CheckForUpdates

    [Fact]
    public async Task CheckForUpdates_UnableToFetchLatestVersion()
    {
        // no latest release
        var githubClient = new MockGithubClient(null);
        var fs = new MockFileSystem();
        var service = new BiosInstallerService(
            githubClient,
            await NewOptionsService(fs),
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var response = await service.CheckForUpdates();

        Assert.Equal(UpdateResponse.UpdateStatus.UnableToFetchLatestVersion, response.Status);
    }

    [Fact]
    public async Task CheckForUpdates_UnableToFetchLatestVersion_InvalidTag()
    {
        // tag name must start with "v"
        var latestRelease = new GithubReleaseResponse(
            "tagName",
            "DCS-BIOS v1.2.3",
            false,
            false,
            string.Empty,
            []
        );
        var githubClient = new MockGithubClient(latestRelease);
        var fs = new MockFileSystem();
        var service = new BiosInstallerService(
            githubClient,
            await NewOptionsService(fs),
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var response = await service.CheckForUpdates();

        Assert.Equal(UpdateResponse.UpdateStatus.UnableToFetchLatestVersion, response.Status);
    }

    [Fact]
    public async Task CheckForUpdates_BiosNotInstalled()
    {
        var latestRelease = new GithubReleaseResponse(
            "v1.2.3",
            "DCS-BIOS v1.2.3",
            false,
            false,
            string.Empty,
            []
        );
        var githubClient = new MockGithubClient(latestRelease);
        // fs has no bios config file
        var fs = new MockFileSystem();
        var service = new BiosInstallerService(
            githubClient,
            await NewOptionsService(fs),
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var response = await service.CheckForUpdates();

        Assert.Equal(UpdateResponse.UpdateStatus.BiosNotInstalled, response.Status);
    }

    [Theory]
    [InlineData("0.10.0")]
    [InlineData("1.2.2")]
    [InlineData("1.2")]
    public async Task CheckForUpdates_InstalledOutdatedVersion(string installedVersion)
    {
        var latestRelease = new GithubReleaseResponse(
            "v1.2.3",
            "DCS-BIOS v1.2.3",
            false,
            false,
            string.Empty,
            []
        );
        var githubClient = new MockGithubClient(latestRelease);
        // fs has no bios config file
        var fs = new MockFileSystem();
        var os = await NewOptionsService(fs);
        await os.Load();
        var path = fs.Path.Combine(os.BiosOptions.DcsBiosPath!, "BIOSConfig.lua");
        WriteSampleBiosConfigFile(fs, os.BiosOptions.DcsBiosPath!, installedVersion);

        var service = new BiosInstallerService(
            githubClient,
            os,
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var response = await service.CheckForUpdates();

        Assert.Equal(UpdateResponse.UpdateStatus.InstalledOutdatedVersion, response.Status);
    }

    [Theory]
    [InlineData("1.2.3")]
    [InlineData("1.2.4")]
    [InlineData("1.3.0")]
    [InlineData("2.0.0")]
    public async Task CheckForUpdates_InstalledLatestVersion(string installedVersion)
    {
        var latestRelease = new GithubReleaseResponse(
            "v1.2.3",
            "DCS-BIOS v1.2.3",
            false,
            false,
            string.Empty,
            []
        );
        var githubClient = new MockGithubClient(latestRelease);
        // fs has no bios config file
        var fs = new MockFileSystem();
        var os = await NewOptionsService(fs);
        await os.Load();
        var path = fs.Path.Combine(os.BiosOptions.DcsBiosPath!, "BIOSConfig.lua");
        WriteSampleBiosConfigFile(fs, os.BiosOptions.DcsBiosPath!, installedVersion);

        var service = new BiosInstallerService(
            githubClient,
            os,
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var response = await service.CheckForUpdates();

        Assert.Equal(UpdateResponse.UpdateStatus.InstalledLatestVersion, response.Status);
    }

    #endregion

    #region DownloadAndInstall

    // todo: test

    #endregion

    private static async Task<OptionsService> NewOptionsService(IFileSystem? fs = null)
    {
        fs ??= new MockFileSystem();
        var os = new OptionsService(fs, "dir");
        await os.Load();
        return os;
    }

    private static void WriteSampleBiosConfigFile(
        IFileSystem fileSystem,
        string folder,
        string version
    )
    {
        var contents = $$"""
            module("BIOSConfig", package.seeall)

            --- @class TCPConnectionConfig
            --- @field address string
            --- @field port integer

            --- @class UDPConnectionConfig
            --- @field send_address string
            --- @field send_port integer
            --- @field receive_address string
            --- @field receive_port integer

            --- @class BIOSConfig
            --- @field tcp_config TCPConnectionConfig[]
            --- @field udp_config UDPConnectionConfig[]
            --- @field dev_mode boolean whether dev mode is enabled and json/header files should be written
            --- @field clean_logs boolean whether duplicate log messages should be removed
            --- @field export_rate number export count by second (may vary depending on DCS frame rate), supported range: [1;30]
            --- @field version string the current dcs-bios version
            local BIOSConfig = {
            	tcp_config = {
            		{
            			address = "*",
            			port = 7778,
            		},
            	},
            	udp_config = {
            		{
            			send_address = "239.255.50.10",
            			send_port = 5010,
            			receive_address = "*",
            			receive_port = 7778,
            		},
            	},
            	dev_mode = true,
            	clean_logs = true,
            	export_rate = 30,
            	version = "{{version}}", -- set automatically, do not edit
            }

            return BIOSConfig

            """;

        var path = fileSystem.Path.Combine(folder, "BIOSConfig.lua");
        fileSystem.Directory.CreateDirectory(folder);
        fileSystem.File.WriteAllText(path, contents);
    }
}

internal class MockGithubClient(GithubReleaseResponse? latestRelease) : IGithubClient
{
    public Task<GithubReleaseResponse?> GetLatestRelease()
    {
        return Task.FromResult(latestRelease);
    }

    public Task<IDirectoryInfo?> DownloadRelease(GithubReleaseResponse release)
    {
        throw new NotImplementedException();
    }
}
