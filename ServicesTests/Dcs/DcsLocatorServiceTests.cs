using Services.Dcs;
using Testably.Abstractions.Testing;

namespace ArgusTests.Dcs;

public class DcsLocatorServiceTests
{
    private const string DcsDirectoryName = "DCS";
    private const string DcsOpenBetaDirectoryName = "DCS.openbeta";

    [Fact]
    public void FindDcsUserFolders_NoFolders()
    {
        var fs = MakeSavedGamesFileSystem();
        var locator = new DcsLocatorService(fs);

        var result = locator.FindDcsUserFolders();

        Assert.Empty(result);
    }

    [Theory]
    [InlineData(DcsDirectoryName, TestDisplayName = "Default DCS Folder")]
    [InlineData(DcsOpenBetaDirectoryName, TestDisplayName = "Legacy OpenBeta Folder")]
    public void FindDcsUserFolders_OneFolder(string folderName)
    {
        var fs = MakeSavedGamesFileSystem();
        var locator = new DcsLocatorService(fs);

        CreateDcsDirectory(fs, folderName);

        var result = locator.FindDcsUserFolders();

        var item = Assert.Single(result);
        var di = fs.DirectoryInfo.New(item);
        Assert.Equal(FullDcsFolderPath(fs, folderName), di.FullName);
    }

    [Fact]
    public void FindDcsUserFolders_ManyFolders_NoLogs()
    {
        var fs = MakeSavedGamesFileSystem();
        var locator = new DcsLocatorService(fs);

        CreateDcsDirectory(fs, DcsDirectoryName);
        CreateDcsDirectory(fs, DcsOpenBetaDirectoryName);

        var result = locator.FindDcsUserFolders();

        // DcsDirectoryName is the default for new installs, so we should rate that more highly
        Assert.Equal(DcsFolderPaths(fs, [DcsDirectoryName, DcsOpenBetaDirectoryName]), result);
    }

    [Fact]
    public void FindDcsUserFolders_ManyFolders_DcsLog()
    {
        var fs = MakeSavedGamesFileSystem();
        var locator = new DcsLocatorService(fs);

        CreateDcsDirectory(fs, DcsDirectoryName, DateTime.MinValue);
        CreateDcsDirectory(fs, DcsOpenBetaDirectoryName);

        var result = locator.FindDcsUserFolders();

        // DcsDirectoryName comes first, as it's the one with a log file
        Assert.Equal(DcsFolderPaths(fs, [DcsDirectoryName, DcsOpenBetaDirectoryName]), result);
    }

    [Fact]
    public void FindDcsUserFolders_ManyFolders_OpenBetaLog()
    {
        var fs = MakeSavedGamesFileSystem();
        var locator = new DcsLocatorService(fs);

        CreateDcsDirectory(fs, DcsDirectoryName);
        CreateDcsDirectory(fs, DcsOpenBetaDirectoryName, DateTime.MinValue);

        var result = locator.FindDcsUserFolders();

        // DcsOpenBetaDirectoryName comes first, as it's the one with a log file
        Assert.Equal(DcsFolderPaths(fs, [DcsOpenBetaDirectoryName, DcsDirectoryName]), result);
    }

    [Fact]
    public void FindDcsUserFolders_ManyFolders_BothLogs_DcsFirst()
    {
        var fs = MakeSavedGamesFileSystem();
        var locator = new DcsLocatorService(fs);

        CreateDcsDirectory(fs, DcsDirectoryName, DateTime.MaxValue);
        CreateDcsDirectory(fs, DcsOpenBetaDirectoryName, DateTime.MinValue);

        var result = locator.FindDcsUserFolders();

        Assert.Equal(DcsFolderPaths(fs, [DcsDirectoryName, DcsOpenBetaDirectoryName]), result);
    }

    [Fact]
    public void FindDcsUserFolders_ManyFolders_BothLogs_OpenBetaFirst()
    {
        var fs = MakeSavedGamesFileSystem();
        var locator = new DcsLocatorService(fs);

        CreateDcsDirectory(fs, DcsDirectoryName, DateTime.MinValue);
        CreateDcsDirectory(fs, DcsOpenBetaDirectoryName, DateTime.MaxValue);

        var result = locator.FindDcsUserFolders();

        Assert.Equal(DcsFolderPaths(fs, [DcsOpenBetaDirectoryName, DcsDirectoryName]), result);
    }

    private static void CreateDcsDirectory(
        MockFileSystem fileSystem,
        string dcsDirectoryName,
        DateTime? logFileLastAccessed = null
    )
    {
        const string dcsLogsDirectoryName = "Logs";
        const string dcsLogFileName = "dcs.log";

        var dcsDir = fileSystem.Directory.CreateDirectory(
            fileSystem.Path.Combine(
                SavedGamesFolder(fileSystem),
                dcsDirectoryName,
                dcsLogsDirectoryName
            )
        );

        if (logFileLastAccessed is { } accessTime)
        {
            var fileName = fileSystem.Path.Combine(dcsDir.FullName, dcsLogFileName);
            fileSystem.File.WriteAllTextAsync(fileName, string.Empty);
            fileSystem.File.SetLastAccessTimeUtc(fileName, accessTime);
        }
    }

    private static MockFileSystem MakeSavedGamesFileSystem()
    {
        var fs = new MockFileSystem();
        SeedSavedGames(fs);
        return fs;
    }

    private static List<string> DcsFolderPaths(
        MockFileSystem fileSystem,
        IEnumerable<string> folders
    )
    {
        return [.. folders.Select(f => FullDcsFolderPath(fileSystem, f))];
    }

    private static string FullDcsFolderPath(MockFileSystem fileSystem, string dcsFolder)
    {
        return fileSystem.Path.Combine(SavedGamesFolder(fileSystem), dcsFolder);
    }

    private static string SavedGamesFolder(MockFileSystem fileSystem)
    {
        var userProfileFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return fileSystem.Path.Combine(userProfileFolder, "Saved Games");
    }

    private static void SeedSavedGames(MockFileSystem fileSystem)
    {
        List<string> seedDirs =
        [
            "335575d9-f0b9-4fa2-a9d3-2eeae6c7c296",
            "ff9030ec-85eb-4362-b4b9-83ddccbdf1b3",
            "24354d45-1ccb-4917-b29c-801874dd5e97",
            "55c1941c-07a0-48d1-a950-edf2c311c0ce",
            "55ddb943-5739-4dbd-a2c1-b477b62df255",
        ];

        foreach (var dir in seedDirs)
        {
            fileSystem.Directory.CreateDirectory(
                fileSystem.Path.Combine(SavedGamesFolder(fileSystem), dir)
            );
        }
    }
}
