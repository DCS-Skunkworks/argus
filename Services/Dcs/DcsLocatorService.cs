using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;

namespace Services.Dcs;

/// <inheritdoc/>
public class DcsLocatorService(IFileSystem fileSystem) : IDcsLocatorService
{
    private const string DcsDirectoryName = "DCS";
    private const string DcsOpenBetaDirectoryName = "DCS.openbeta";

    private const string SavedGamesFolderName = "Saved Games";

    private static readonly string UserProfileFolder = Environment.GetFolderPath(
        Environment.SpecialFolder.UserProfile
    );

    private readonly string _defaultDcsSavedGamesFolder = fileSystem.Path.Combine(
        UserProfileFolder,
        SavedGamesFolderName,
        DcsDirectoryName
    );

    private readonly string _dcsOpenBetaSavedGamesFolder = fileSystem.Path.Combine(
        UserProfileFolder,
        SavedGamesFolderName,
        DcsOpenBetaDirectoryName
    );

    /// <inheritdoc/>
    public List<string> FindDcsUserFolders()
    {
        List<string> results = [];

        if (fileSystem.Directory.Exists(_defaultDcsSavedGamesFolder))
        {
            results.Add(_defaultDcsSavedGamesFolder);
        }

        if (fileSystem.Directory.Exists(_dcsOpenBetaSavedGamesFolder))
        {
            results.Add(_dcsOpenBetaSavedGamesFolder);
        }

        return [.. results.OrderByDescending(LogFileDateModified)];
    }

    private DateTime? LogFileDateModified(string dcsFolder)
    {
        const string logFolderName = "Logs";
        const string logFileName = "dcs.log";

        var logFile = fileSystem.Path.Combine(dcsFolder, logFolderName, logFileName);

        if (fileSystem.File.Exists(logFile))
        {
            return fileSystem.File.GetLastAccessTime(logFile);
        }

        return null;
    }
}
