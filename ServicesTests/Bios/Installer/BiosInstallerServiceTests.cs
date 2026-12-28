using System.IO.Abstractions;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging.Abstractions;
using Services.Bios.Installer;
using Services.Bios.Installer.Github;
using Testably.Abstractions;
using Testably.Abstractions.Testing;

namespace ArgusTests.Bios.Installer;

public class BiosInstallerServiceTests
{
    #region GetLatestRelease

    // passthrough to GitHub API, nothing to test

    #endregion

    #region GetCurrentVersion

    [Fact]
    public async Task GetCurrentVersion_Success()
    {
        const string installedVersion = "1.2.3";

        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);
        WriteSampleBiosConfigFile(fs, InstallDir(fs), installedVersion);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var (status, biosVersion) = await service.GetCurrentVersion(InstallDir(fs));

        Assert.Equal(CurrentVersionStatus.Success, status);
        Assert.Equal(installedVersion, biosVersion!.Version.ToString());
        Assert.Equal(VersionType.Stable, biosVersion.Type);
    }

    [Fact]
    public async Task GetCurrentVersion_Local_Success()
    {
        const string installedVersion = "0.0.0";

        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);
        WriteSampleBiosConfigFile(fs, InstallDir(fs), installedVersion);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var (status, biosVersion) = await service.GetCurrentVersion(InstallDir(fs));

        Assert.Equal(CurrentVersionStatus.Success, status);
        Assert.Equal(installedVersion, biosVersion!.Version.ToString());
        Assert.Equal(VersionType.Local, biosVersion.Type);
    }

    [Fact]
    public async Task GetCurrentVersion_Nightly_Success()
    {
        const string installedVersion = "2026.12.18-nightly";

        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);
        WriteSampleBiosConfigFile(fs, InstallDir(fs), installedVersion);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var (status, biosVersion) = await service.GetCurrentVersion(InstallDir(fs));

        Assert.Equal(CurrentVersionStatus.Success, status);
        Assert.Equal("2026.12.18", biosVersion!.Version.ToString());
        Assert.Equal(VersionType.Nightly, biosVersion.Type);
    }

    [Fact]
    public async Task GetCurrentVersion_Success_MultipleFolders()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        const string folder1Name = "f1";
        const string folder1Version = "1.2.3";
        const string folder2Name = "f2";
        const string folder2Version = "4.5.6";

        WriteSampleBiosConfigFile(fs, folder1Name, folder1Version);
        WriteSampleBiosConfigFile(fs, folder2Name, folder2Version);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        var (status1, version1) = await service.GetCurrentVersion(folder1Name);

        Assert.Multiple(
            () => Assert.Equal(CurrentVersionStatus.Success, status1),
            () =>
                Assert.Equal(
                    new BiosVersion(new Version(folder1Version), VersionType.Stable),
                    version1
                )
        );

        var (status2, version2) = await service.GetCurrentVersion(folder2Name);

        Assert.Multiple(
            () => Assert.Equal(CurrentVersionStatus.Success, status2),
            () =>
                Assert.Equal(
                    new BiosVersion(new Version(folder2Version), VersionType.Stable),
                    version2
                )
        );
    }

    [Fact]
    public async Task GetCurrentVersion_Fail_ConfigFileNotFound()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var (status, version) = await service.GetCurrentVersion(InstallDir(fs));

        Assert.Equal(CurrentVersionStatus.ConfigFileNotFound, status);
        Assert.Null(version);
    }

    [Fact]
    public async Task GetCurrentVersion_Fail_VersionLineNotFound()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var path = fs.Path.Combine(InstallDir(fs), "BIOSConfig.lua");
        fs.Directory.CreateDirectory(InstallDir(fs));
        await fs.File.WriteAllTextAsync(path, "example", TestContext.Current.CancellationToken);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var (status, version) = await service.GetCurrentVersion(InstallDir(fs));

        Assert.Equal(CurrentVersionStatus.VersionLineNotFound, status);
        Assert.Null(version);
    }

    [Fact]
    public async Task GetCurrentVersion_Fail_InvalidVersion()
    {
        const string installedVersion = "1...";

        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);
        WriteSampleBiosConfigFile(fs, InstallDir(fs), installedVersion);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var (status, version) = await service.GetCurrentVersion(InstallDir(fs));

        Assert.Equal(CurrentVersionStatus.InvalidVersion, status);
        Assert.Null(version);
    }

    #endregion

    #region Download

    [Fact]
    public async Task Download_Success()
    {
        const string expectedAContents = "a";
        const string aPath = "a.txt";
        const string expectedBContents = "b";
        const string bPath = "b/b.txt";

        var latestRelease = new GithubReleaseResponse(
            "v1.2.3",
            "DCS-BIOS v1.2.3",
            false,
            false,
            string.Empty,
            [new GithubAsset($"DCS-BIOS_v1.2.3.zip", "https://example.com")],
            string.Empty
        );
        var fs = new MockFileSystem();
        List<FileData> files = [new(aPath, expectedAContents), new(bPath, expectedBContents)];
        var githubClient = new MockGithubClient(null, fs, files);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var (status, path) = await service.Download(latestRelease);

        Assert.Equal(DownloadStatus.Success, status);

        Assert.True(fs.File.Exists(path));
    }

    [Fact]
    public async Task Download_Fail_AssetNotFound()
    {
        var latestRelease = new GithubReleaseResponse(
            "v1.2.3",
            "DCS-BIOS v1.2.3",
            false,
            false,
            string.Empty,
            [],
            string.Empty
        );
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var (status, path) = await service.Download(latestRelease);

        Assert.Equal(DownloadStatus.AssetNotFound, status);
        Assert.Null(path);
    }

    [Fact]
    public async Task Download_Fail_DownloadFailed()
    {
        var latestRelease = new GithubReleaseResponse(
            "v1.2.3",
            "DCS-BIOS v1.2.3",
            false,
            false,
            string.Empty,
            [new GithubAsset($"DCS-BIOS_v1.2.3.zip", null!)],
            string.Empty
        );
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );
        var (status, path) = await service.Download(latestRelease);

        Assert.Equal(DownloadStatus.DownloadFailed, status);
        Assert.Null(path);
    }

    #endregion

    #region Install

    private const string ExportLuaLine = "dofile(lfs.writedir() .. [[Scripts/DCS-BIOS/BIOS.lua]])";
    private const string Sentinel = "-- @DCS-BIOS";
    private const string SentinelStart = $"{Sentinel} start@";
    private const string SentinelEnd = $"{Sentinel} end@";

    [Fact]
    public async Task Install_Success_NoExportLua()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        await AssertSuccessfulInstall(service, fs);
    }

    [Fact]
    public async Task Install_Success_NoExistingBios()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        const string existingExportLuaContents =
            @"dofile(lfs.writedir() .. [[Scripts\DCS-INSIGHT\lib\DCSInsight.lua]])";

        var exportLuaPath = fs.Path.Combine(ScriptsDir(fs), "Export.lua");
        await fs.File.WriteAllTextAsync(
            exportLuaPath,
            existingExportLuaContents,
            TestContext.Current.CancellationToken
        );

        await AssertSuccessfulInstall(service, fs);

        var exportLuaContents = await fs.File.ReadAllTextAsync(
            exportLuaPath,
            TestContext.Current.CancellationToken
        );

        const string expectedExportLuaContents = $"""
            {existingExportLuaContents}
            {SentinelStart}
            {ExportLuaLine}
            {SentinelEnd}

            """;

        Assert.Equal(expectedExportLuaContents, exportLuaContents);
    }

    [Fact]
    public async Task Install_Success_SkipsExportLua()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        var downloadDirectory = fs.Directory.CreateTempSubdirectory().FullName;
        var biosZipFile = fs.Path.Combine(downloadDirectory, "bios.zip");

        const string zippedExportLuaContents = "a";

        var zh = new ZipHelper(fs);
        await zh.ZipToFile([new FileData("Export.lua", zippedExportLuaContents)], biosZipFile);

        var status = await service.Install(biosZipFile, InstallDir(fs));

        Assert.Equal(InstallStatus.Success, status);
        var exportLuaPath = fs.Path.Combine(ScriptsDir(fs), "Export.lua");
        Assert.True(fs.File.Exists(exportLuaPath)); // the installer should add this
        Assert.NotEqual(
            zippedExportLuaContents,
            await fs.File.ReadAllTextAsync(exportLuaPath, TestContext.Current.CancellationToken)
        ); // but it should not be our extracted file
    }

    [Fact]
    public async Task Install_Success_ExistingBiosCommentedOut()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        const string existingExportLuaContents =
            @"--dofile(lfs.writedir() .. [[Scripts\DCS-BIOS\BIOS.lua]])";

        var exportLuaPath = fs.Path.Combine(ScriptsDir(fs), "Export.lua");
        await fs.File.WriteAllTextAsync(
            exportLuaPath,
            existingExportLuaContents,
            TestContext.Current.CancellationToken
        );

        await AssertSuccessfulInstall(service, fs);

        var exportLuaContents = await fs.File.ReadAllTextAsync(
            exportLuaPath,
            TestContext.Current.CancellationToken
        );

        const string expectedExportLuaContents = $"""
            {existingExportLuaContents}
            {SentinelStart}
            {ExportLuaLine}
            {SentinelEnd}

            """;

        Assert.Equal(expectedExportLuaContents, exportLuaContents);
    }

    [Fact]
    public async Task Install_Success_ExistingBiosNoSentinel()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        const string existingExportLuaContents = """
            dofile(lfs.writedir() .. [[Scripts\Export_BEH_Motion_Cls.lua]])
            dofile(lfs.writedir() .. [[Scripts\DCS-BIOS\BIOS.lua]])
            dofile(lfs.writedir() .. [[Scripts\DCS-INSIGHT\lib\DCSInsight.lua]])
            """;

        var exportLuaPath = fs.Path.Combine(ScriptsDir(fs), "Export.lua");
        await fs.File.WriteAllTextAsync(
            exportLuaPath,
            existingExportLuaContents,
            TestContext.Current.CancellationToken
        );

        await AssertSuccessfulInstall(service, fs);

        var exportLuaContents = await fs.File.ReadAllTextAsync(
            exportLuaPath,
            TestContext.Current.CancellationToken
        );

        const string expectedExportLuaContents = $"""
            dofile(lfs.writedir() .. [[Scripts\Export_BEH_Motion_Cls.lua]])
            {SentinelStart}
            {ExportLuaLine}
            {SentinelEnd}
            dofile(lfs.writedir() .. [[Scripts\DCS-INSIGHT\lib\DCSInsight.lua]])

            """;

        Assert.Equal(expectedExportLuaContents, exportLuaContents);
    }

    [Fact]
    public async Task Install_Success_ExistingBiosSentinel()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        const string existingExportLuaContents = $"""
            dofile(lfs.writedir() .. [[Scripts\Export_BEH_Motion_Cls.lua]])
            {SentinelStart}
            {ExportLuaLine}
            sometextthatshouldbeerased
            {SentinelEnd}
            dofile(lfs.writedir() .. [[Scripts\DCS-INSIGHT\lib\DCSInsight.lua]])

            """;

        var exportLuaPath = fs.Path.Combine(ScriptsDir(fs), "Export.lua");
        await fs.File.WriteAllTextAsync(
            exportLuaPath,
            existingExportLuaContents,
            TestContext.Current.CancellationToken
        );

        await AssertSuccessfulInstall(service, fs);

        var exportLuaContents = await fs.File.ReadAllTextAsync(
            exportLuaPath,
            TestContext.Current.CancellationToken
        );

        const string expectedExportLuaContents = $"""
            dofile(lfs.writedir() .. [[Scripts\Export_BEH_Motion_Cls.lua]])
            {SentinelStart}
            {ExportLuaLine}
            {SentinelEnd}
            dofile(lfs.writedir() .. [[Scripts\DCS-INSIGHT\lib\DCSInsight.lua]])

            """;

        Assert.Equal(expectedExportLuaContents, exportLuaContents);
    }

    private static async Task AssertSuccessfulInstall(
        IBiosInstallerService service,
        MockFileSystem fs
    )
    {
        const string installFile = "a.txt";
        const string installFileContents = "a";
        const string installFile2 = "dcs/b.txt";
        const string installFile2Contents = "b";

        var downloadDirectory = fs.Directory.CreateTempSubdirectory().FullName;
        var biosZipFile = fs.Path.Combine(downloadDirectory, "bios.zip");

        var zh = new ZipHelper(fs);
        await zh.ZipToFile(
            [
                new FileData(installFile, installFileContents),
                new FileData(installFile2, installFile2Contents),
            ],
            biosZipFile
        );

        var status = await service.Install(biosZipFile, InstallDir(fs));

        Assert.Equal(InstallStatus.Success, status);
        var installedFile = fs.Path.Combine(ScriptsDir(fs), installFile);
        Assert.True(fs.File.Exists(installedFile));
        var installedFile2 = fs.Path.Combine(ScriptsDir(fs), installFile2);
        Assert.True(fs.File.Exists(installedFile2));
        Assert.Equal(installFile2Contents, await fs.File.ReadAllTextAsync(installedFile2));
    }

    [Fact]
    public async Task Install_Fail_DownloadFileNotFound()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        var status = await service.Install("fake.zip", InstallDir(fs));

        Assert.Equal(InstallStatus.DownloadFileNotFound, status);
    }

    [Fact]
    public async Task Install_Fail_InvalidExportLuaFormat()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        var downloadDirectory = fs.Directory.CreateTempSubdirectory().FullName;
        var biosZipFile = fs.Path.Combine(downloadDirectory, "bios.zip");

        var zh = new ZipHelper(fs);
        await zh.ZipToFile([new FileData("a.txt", "a")], biosZipFile);

        // export.lua format is invalid when it contains a sentinel start but no sentinel end
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(ScriptsDir(fs), "Export.lua"),
            SentinelStart,
            TestContext.Current.CancellationToken
        );

        var status = await service.Install(biosZipFile, InstallDir(fs));

        Assert.Equal(InstallStatus.InvalidExportLuaFormat, status);
    }

    [Fact]
    public async Task Install_Fail_DirectoryNotFound_InstallDirectory()
    {
        Assert.SkipUnless(
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows),
            "test currently only works on windows"
        );

        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        const string installFile = "a.txt";
        const string installFileContents = "a";
        const string installFile2 = "dcs/b.txt";
        const string installFile2Contents = "b";

        var downloadDirectory = fs.Directory.CreateTempSubdirectory().FullName;
        var biosZipFile = fs.Path.Combine(downloadDirectory, "bios.zip");

        var zh = new ZipHelper(fs);
        await zh.ZipToFile(
            [
                new FileData(installFile, installFileContents),
                new FileData(installFile2, installFile2Contents),
            ],
            biosZipFile
        );

        const string fakeVolumePath = @"\\fake-server\path\dir\";

        var status = await service.Install(biosZipFile, fakeVolumePath);

        Assert.Equal(InstallStatus.DirectoryNotFound, status);
    }

    [Fact]
    public async Task Install_Fail_UnauthorizedAccess_InstallDirectoryReadOnly()
    {
        Assert.SkipUnless(
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows),
            "test currently only works on windows"
        );

        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        const string installFile = "a.txt";
        const string installFileContents = "a";
        const string installFile2 = "dcs/b.txt";
        const string installFile2Contents = "b";

        var downloadDirectory = fs.Directory.CreateTempSubdirectory().FullName;
        var biosZipFile = fs.Path.Combine(downloadDirectory, "bios.zip");

        var zh = new ZipHelper(fs);
        await zh.ZipToFile(
            [
                new FileData(installFile, installFileContents),
                new FileData(installFile2, installFile2Contents),
            ],
            biosZipFile
        );

        var installDir = fs.Directory.CreateDirectory("install/dir").FullName;
        fs.File.SetAttributes(installDir, FileAttributes.ReadOnly);

        var status = await service.Install(biosZipFile, installDir);

        Assert.Equal(InstallStatus.UnauthorizedAccess, status);
    }

    #endregion

    #region Uninstall

    // success, new export lua
    // success, old export lua
    // success, no export lua

    [Fact]
    public async Task Uninstall_Success_NewExportLuaModel()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        var installDir = InstallDir(fs);
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(installDir, "a.txt"),
            "a",
            TestContext.Current.CancellationToken
        );
        var subDir = fs.Directory.CreateDirectory(fs.Path.Combine(installDir, "subdir"));
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(subDir.FullName, "b.txt"),
            "b",
            TestContext.Current.CancellationToken
        );

        const string line1 = @"dofile(lfs.writedir() .. [[Scripts\Export_BEH_Motion_Cls.lua]])";
        const string line2 =
            @"dofile(lfs.writedir() .. [[Scripts\DCS-INSIGHT\lib\DCSInsight.lua]])";

        const string existingExportLuaContents = $"""
            {line1}
            {SentinelStart}
            {ExportLuaLine}
            {SentinelEnd}
            {line2}

            """;
        var exportLuaPath = fs.Path.Combine(ScriptsDir(fs), "Export.lua");
        await fs.File.WriteAllTextAsync(
            exportLuaPath,
            existingExportLuaContents,
            TestContext.Current.CancellationToken
        );

        var status = await service.Uninstall(InstallDir(fs));

        Assert.Equal(UninstallStatus.Success, status);

        const string expectedExportLuaContents = $"""
            {line1}
            {line2}

            """;

        Assert.False(fs.Directory.Exists(installDir));
        Assert.Equal(
            expectedExportLuaContents,
            await fs.File.ReadAllTextAsync(exportLuaPath, TestContext.Current.CancellationToken)
        );
    }

    [Fact]
    public async Task Uninstall_Success_OldExportLuaModel()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        var installDir = InstallDir(fs);
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(installDir, "a.txt"),
            "a",
            TestContext.Current.CancellationToken
        );
        var subDir = fs.Directory.CreateDirectory(fs.Path.Combine(installDir, "subdir"));
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(subDir.FullName, "b.txt"),
            "b",
            TestContext.Current.CancellationToken
        );

        const string line1 = @"dofile(lfs.writedir() .. [[Scripts\Export_BEH_Motion_Cls.lua]])";
        const string line2 =
            @"dofile(lfs.writedir() .. [[Scripts\DCS-INSIGHT\lib\DCSInsight.lua]])";

        const string existingExportLuaContents = $"""
            {line1}
            dofile(lfs.writedir() .. [[Scripts\DCS-BIOS\BIOS.lua]])
            {line2}

            """;
        var exportLuaPath = fs.Path.Combine(ScriptsDir(fs), "Export.lua");
        await fs.File.WriteAllTextAsync(
            exportLuaPath,
            existingExportLuaContents,
            TestContext.Current.CancellationToken
        );

        var status = await service.Uninstall(InstallDir(fs));

        Assert.Equal(UninstallStatus.Success, status);

        const string expectedExportLuaContents = $"""
            {line1}
            {line2}

            """;

        Assert.False(fs.Directory.Exists(installDir));
        Assert.Equal(
            expectedExportLuaContents,
            await fs.File.ReadAllTextAsync(exportLuaPath, TestContext.Current.CancellationToken)
        );
    }

    [Fact]
    public async Task Uninstall_Success_EmptyExportLua()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        var installDir = InstallDir(fs);
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(installDir, "a.txt"),
            "a",
            TestContext.Current.CancellationToken
        );
        var subDir = fs.Directory.CreateDirectory(fs.Path.Combine(installDir, "subdir"));
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(subDir.FullName, "b.txt"),
            "b",
            TestContext.Current.CancellationToken
        );

        var exportLuaPath = fs.Path.Combine(ScriptsDir(fs), "Export.lua");
        await fs.File.WriteAllTextAsync(
            exportLuaPath,
            string.Empty,
            TestContext.Current.CancellationToken
        );

        var status = await service.Uninstall(InstallDir(fs));

        Assert.Equal(UninstallStatus.Success, status);

        Assert.False(fs.Directory.Exists(installDir));
        Assert.Equal(
            string.Empty,
            await fs.File.ReadAllTextAsync(exportLuaPath, TestContext.Current.CancellationToken)
        );
    }

    [Fact]
    public async Task Uninstall_Success_NoExportLua()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        var installDir = InstallDir(fs);
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(installDir, "a.txt"),
            "a",
            TestContext.Current.CancellationToken
        );
        var subDir = fs.Directory.CreateDirectory(fs.Path.Combine(installDir, "subdir"));
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(subDir.FullName, "b.txt"),
            "b",
            TestContext.Current.CancellationToken
        );

        var exportLuaPath = fs.Path.Combine(ScriptsDir(fs), "Export.lua");

        var status = await service.Uninstall(InstallDir(fs));

        Assert.Equal(UninstallStatus.Success, status);

        Assert.False(fs.Directory.Exists(installDir));
        Assert.False(fs.File.Exists(exportLuaPath));
    }

    [Fact]
    public async Task Uninstall_Success_NoDirectory()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        var status = await service.Uninstall("dcs");

        Assert.Equal(UninstallStatus.Success, status);

        Assert.False(fs.Directory.Exists("dcs"));
    }

    [Fact]
    public async Task Uninstall_Fail_UnauthorizedAccess()
    {
        Assert.SkipUnless(
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows),
            "test currently only works on windows"
        );

        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        var installDir = InstallDir(fs);
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(installDir, "a.txt"),
            "a",
            TestContext.Current.CancellationToken
        );
        var subDir = fs.Directory.CreateDirectory(fs.Path.Combine(installDir, "subdir"));
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(subDir.FullName, "b.txt"),
            "b",
            TestContext.Current.CancellationToken
        );

        fs.File.SetAttributes(installDir, FileAttributes.ReadOnly);

        var status = await service.Uninstall(InstallDir(fs));

        Assert.Equal(UninstallStatus.UnauthorizedAccess, status);
    }

    [Fact]
    public async Task Uninstall_Fail_InvalidExportLuaFormat()
    {
        var fs = new MockFileSystem();
        var githubClient = new MockGithubClient(null, fs, []);

        var service = new BiosInstallerService(
            githubClient,
            fs,
            new NullLogger<BiosInstallerService>()
        );

        var installDir = InstallDir(fs);
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(installDir, "a.txt"),
            "a",
            TestContext.Current.CancellationToken
        );
        var subDir = fs.Directory.CreateDirectory(fs.Path.Combine(installDir, "subdir"));
        await fs.File.WriteAllTextAsync(
            fs.Path.Combine(subDir.FullName, "b.txt"),
            "b",
            TestContext.Current.CancellationToken
        );

        const string line1 = @"dofile(lfs.writedir() .. [[Scripts\Export_BEH_Motion_Cls.lua]])";
        const string line2 =
            @"dofile(lfs.writedir() .. [[Scripts\DCS-INSIGHT\lib\DCSInsight.lua]])";

        const string existingExportLuaContents = $"""
            {line1}
            {SentinelStart}
            {ExportLuaLine}
            {line2}

            """;
        var exportLuaPath = fs.Path.Combine(ScriptsDir(fs), "Export.lua");
        await fs.File.WriteAllTextAsync(
            exportLuaPath,
            existingExportLuaContents,
            TestContext.Current.CancellationToken
        );

        var status = await service.Uninstall(InstallDir(fs));

        Assert.Equal(UninstallStatus.InvalidExportLuaFormat, status);
    }

    #endregion

    private static string InstallDir(MockFileSystem fs)
    {
        var dir = fs.Directory.CreateDirectory("dcs");
        return dir.FullName;
    }

    private static string ScriptsDir(MockFileSystem fs)
    {
        return fs.DirectoryInfo.New(InstallDir(fs)).Parent!.FullName;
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

internal class MockGithubClient(
    GithubReleaseResponse? latestRelease,
    MockFileSystem fileSystem,
    List<FileData> files
) : IGithubClient
{
    private readonly ZipHelper _zipHelper = new ZipHelper(fileSystem);

    public Task<GithubReleaseResponse?> GetLatestRelease(bool prerelease = false)
    {
        return Task.FromResult(latestRelease);
    }

    public async Task<Stream?> DownloadRelease(string? assetUrl)
    {
        if (assetUrl is null)
        {
            return null;
        }

        return await _zipHelper.ZipToStream(files);
    }
}

internal record FileData(string Path, string Contents);

internal class ZipHelper(MockFileSystem fileSystem)
{
    public async Task ZipToFile(IEnumerable<FileData> files, string destination)
    {
        // var zipLocation = fileSystem.Directory.CreateTempSubdirectory().FullName;
        //
        // foreach (var file in files)
        // {
        //     var fullPath = fileSystem.Path.Combine(zipLocation, file.Path);
        //     var d = fileSystem.Directory.GetParent(fullPath);
        //     fileSystem.Directory.CreateDirectory(d!.FullName);
        //     await fileSystem.File.WriteAllTextAsync(fullPath, file.Contents);
        // }

        await using var memoryStream = await ZipToStream(files);

        var parentDir = fileSystem.FileInfo.New(destination).Directory!.FullName;
        fileSystem.Directory.CreateDirectory(parentDir);

        await using var zipStream = fileSystem.File.OpenWrite(destination);

        await memoryStream.CopyToAsync(zipStream);
    }

    public async Task<Stream> ZipToStream(IEnumerable<FileData> files)
    {
        var zipLocation = fileSystem.Directory.CreateTempSubdirectory().FullName;

        foreach (var file in files)
        {
            var fullPath = fileSystem.Path.Combine(zipLocation, file.Path);
            var d = fileSystem.Directory.GetParent(fullPath);
            fileSystem.Directory.CreateDirectory(d!.FullName);
            await fileSystem.File.WriteAllTextAsync(fullPath, file.Contents);
        }

        var zipStream = new MemoryStream();
        await fileSystem.ZipFile.CreateFromDirectoryAsync(zipLocation, zipStream);
        zipStream.Seek(0, SeekOrigin.Begin);

        return zipStream;
    }
}
