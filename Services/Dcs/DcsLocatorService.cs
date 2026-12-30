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

    // this should never throw
#pragma warning disable Ex0104
    private static readonly string UserProfileFolder = Environment.GetFolderPath(
#pragma warning restore Ex0104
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

    /// <exception cref="UnauthorizedAccessException">Access to the log file is not allowed</exception>
    /// <exception cref="System.IO.PathTooLongException">The log file path length is too long</exception>
    /// <exception cref="NotSupportedException">The log file path format is invalid</exception>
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
