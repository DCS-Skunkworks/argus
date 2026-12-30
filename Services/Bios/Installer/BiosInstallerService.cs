using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Security;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Services.Bios.Installer.Github;
using Services.Exceptions;
using Testably.Abstractions;
using CurrentVersionResult = Services.Core.Result<
    Services.Bios.Installer.CurrentVersionStatus,
    Services.Bios.Installer.BiosVersion
>;

namespace Services.Bios.Installer;

/// <inheritdoc/>
public class BiosInstallerService(
    IGithubClient githubClient,
    IFileSystem fileSystem,
    ILogger<BiosInstallerService> log
) : IBiosInstallerService
{
    private const string BiosConfigFileName = "BIOSConfig.lua";

    private static readonly Regex BiosConfigVersionMatcher = Regexer.BiosConfigVersionRegex();

    /// <inheritdoc/>
    public async Task<GithubReleaseResponse?> GetLatestRelease()
    {
        return await githubClient.GetLatestRelease();
    }

    /// <inheritdoc/>
    public async Task<CurrentVersionResult> GetCurrentVersion(string dcsBiosPath)
    {
        var configFilePath = Environment.ExpandEnvironmentVariables(
            fileSystem.Path.Combine(dcsBiosPath, BiosConfigFileName)
        );

        if (!fileSystem.File.Exists(configFilePath))
        {
            return CurrentVersionResult.Fail(CurrentVersionStatus.ConfigFileNotFound);
        }

        var biosConfigLines = fileSystem.File.ReadLinesAsync(configFilePath);
        var versionLine = await biosConfigLines
            .Select(l => l.Trim())
            .Select(l => BiosConfigVersionMatcher.Match(l))
            .FirstOrDefaultAsync(m => m.Success);

        if (versionLine is null)
        {
            return CurrentVersionResult.Fail(CurrentVersionStatus.VersionLineNotFound);
        }

        var currentVersion = versionLine.Groups[1].Value;

        var versionType = VersionType.Stable;

        if (currentVersion.EndsWith("-nightly"))
        {
            versionType = VersionType.Nightly;
            currentVersion = currentVersion.Split("-")[0];
        }
        else if (currentVersion == "0.0.0")
        {
            versionType = VersionType.Local;
        }

        return Version.TryParse(currentVersion, out var v)
            ? CurrentVersionResult.Success(new BiosVersion(v, versionType))
            : CurrentVersionResult.Fail(CurrentVersionStatus.InvalidVersion);
    }

    /// <inheritdoc/>
    public async Task<string> Download(GithubReleaseResponse release)
    {
        log.LogInformation("downloading latest version of dcs-bios");

        var assetName = $"DCS-BIOS_{release.TagName}.zip";
        var asset = release.Assets.FirstOrDefault(a => a.Name == assetName);

        if (asset is null)
        {
            log.LogWarning("unable to find release asset");
            throw new AssetNotFoundException(assetName, "unable to find asset");
        }

        await using var assetStream = await githubClient.DownloadRelease(asset.BrowserDownloadUrl);

        if (assetStream is null)
        {
            throw new DownloadFailedException(
                asset.BrowserDownloadUrl,
                "received null stream attempting to download asset"
            );
        }

        try
        {
            var location = fileSystem.Directory.CreateTempSubdirectory();

            var path = fileSystem.Path.Combine(location.FullName, asset.Name);
            await using var fileStream = fileSystem.File.OpenWrite(path); // if writing to a temp directory fails, eep
            await assetStream.CopyToAsync(fileStream);

            log.LogInformation("downloaded dcs-bios");

            return path;
        }
        catch (Exception e)
        {
            throw new UnauthorizedAccessException(
                "unable to store download in temporary directory",
                e
            );
        }
    }

    /// <inheritdoc/>
    public async Task Install(string dcsBiosFile, string installDcsBiosPath)
    {
        if (!fileSystem.File.Exists(dcsBiosFile))
        {
            throw new FileNotFoundException("dcs-bios asset not found");
        }

        var installLocation = Environment.ExpandEnvironmentVariables(installDcsBiosPath);

        // we want to clear the dcs-bios directory
        // we want to extract to scripts
        // don't overwrite export.lua

        var scriptsPath = ScriptsPath(installDcsBiosPath);

        // create all subdirectories up to installLocation
        fileSystem.Directory.CreateDirectory(scriptsPath);

        log.LogInformation("created scripts directory");

        try
        {
            // but we don't actually want installLocation, since we're going to move a folder there
            // delete recursively in case there is something in there
            fileSystem.Directory.Delete(installLocation, true);
            log.LogInformation("cleared install location directory");
        }
        catch (DirectoryNotFoundException)
        {
            // this is fine, we're just deleting it to make room
            log.LogInformation("install location does not exist");
        }
        catch (IOException e)
        {
            // IOException is thrown in many cases when deleting, but it's basically always some form of unauthorized access.
            throw new UnauthorizedAccessException("error deleting install directory", e);
        }

        var zipFile = await fileSystem.ZipFile.OpenReadAsync(dcsBiosFile);

        log.LogInformation("opened dcs-bios zip file");

        await using (zipFile)
        {
            foreach (var e in zipFile.Entries)
            {
                if (
                    e.FullName == "Export.lua" // don't overwrite Export.lua
                    || (e.Name == string.Empty && e.FullName.EndsWith('/')) // skip directories
                )
                {
                    continue;
                }

                var destinationPath = fileSystem.Path.Combine(scriptsPath, e.FullName);
                try
                {
                    var directory = fileSystem.FileInfo.New(destinationPath).DirectoryName;
                    if (directory is not null)
                    {
                        fileSystem.Directory.CreateDirectory(directory);
                    }
                }
                catch (SecurityException se)
                {
                    throw new UnauthorizedAccessException(
                        "error accessing directory name of zip archive entry",
                        se
                    );
                }

                await e.ExtractToFileAsync(destinationPath);
            }
        }

        await UpdateExportLua(scriptsPath);

        log.LogInformation("removing temporary download file");

        try
        {
            fileSystem.File.Delete(dcsBiosFile);
            log.LogInformation("temporary download file deleted");
        }
        catch (Exception e)
        {
            // this is fine, it'll get cleaned up on restart anyway
            log.LogWarning(e, "unable to delete temporary download");
        }
    }

    /// <exception cref="UnauthorizedAccessException">The user did not have permissions to view the parent directory</exception>
    /// <exception cref="PathTooLongException"><paramref name="dcsBiosPath"/> was too long</exception>
    private string ScriptsPath(string dcsBiosPath)
    {
        try
        {
            return fileSystem.DirectoryInfo.New(dcsBiosPath).Parent!.FullName;
        }
        catch (SecurityException e)
        {
            throw new UnauthorizedAccessException(
                "unable to access parent directory information",
                e
            );
        }
    }

    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="FileFormatException">The Export.lua format was invalid</exception>
    /// <exception cref="DirectoryNotFoundException"></exception>
    /// <exception cref="UnauthorizedAccessException"></exception>
    /// <exception cref="PathTooLongException"></exception>
    /// <exception cref="NotSupportedException"></exception>
    /// <exception cref="IOException"></exception>
    private async Task UpdateExportLua(string scriptsPath, bool install = true)
    {
        scriptsPath = Environment.ExpandEnvironmentVariables(scriptsPath);

        var exportLuaPath = fileSystem.Path.Combine(scriptsPath, "Export.lua");

        const string exportLuaLine = "dofile(lfs.writedir() .. [[Scripts/DCS-BIOS/BIOS.lua]])";
        const string sentinel = "-- @DCS-BIOS";
        const string sentinelStart = $"{sentinel} start@";
        const string sentinelEnd = $"{sentinel} end@";

        List<string> contents = [sentinelStart, exportLuaLine, sentinelEnd];

        string[] exportLuaContents;

        try
        {
            exportLuaContents = await fileSystem.File.ReadAllLinesAsync(exportLuaPath);
        }
        catch (FileNotFoundException)
        {
            log.LogInformation("No Export.lua file found");

            if (install)
            {
                await fileSystem.File.WriteAllLinesAsync(exportLuaPath, contents);

                log.LogInformation("created new Export.lua file");
            }

            return;
        }
        catch (SecurityException e)
        {
            throw new UnauthorizedAccessException("unable to read Export.lua", e);
        }

        List<string> newExportLuaLines = [];
        var needsAppend = true;

        for (var i = 0; i < exportLuaContents.Length; i++)
        {
            var line = exportLuaContents[i];
            if (line == sentinelStart)
            {
                log.LogInformation("found Export.lua sentinel string");

                var end = exportLuaContents.IndexOf(sentinelEnd);
                if (end < i)
                {
                    log.LogError("invalid export.lua format, aborting update");
                    throw new FileFormatException("Export.lua", "invalid export.lua format");
                }

                i = end;

                if (install)
                {
                    newExportLuaLines.AddRange(contents);
                }
                needsAppend = false;
                continue;
            }

            if (line.Contains("DCS-BIOS") && !line.StartsWith("--"))
            {
                log.LogInformation("found legacy DCS-BIOS export");

                // if we're here, it's likely a legacy export (which isn't commented out)
                // add the new export instead
                if (install)
                {
                    newExportLuaLines.AddRange(contents);
                }
                needsAppend = false;
                continue;
            }

            newExportLuaLines.Add(line);
        }

        if (needsAppend && install)
        {
            newExportLuaLines.AddRange(contents);
        }

        try
        {
            await fileSystem.File.WriteAllLinesAsync(exportLuaPath, newExportLuaLines);
        }
        catch (SecurityException e)
        {
            throw new UnauthorizedAccessException("unable to write Export.lua", e);
        }

        log.LogInformation("updated Export.lua");
    }

    /// <inheritdoc/>
    public async Task Uninstall(string dcsBiosPath)
    {
        try
        {
            fileSystem.Directory.Delete(dcsBiosPath, true);
        }
        catch (DirectoryNotFoundException)
        {
            // swallow, it doesn't exist, that's fine
            log.LogInformation("dcs-bios directory not found");
        }
        catch (IOException e)
        {
            // IOException is thrown in many cases when deleting, but it's basically always some form of unauthorized access.
            throw new UnauthorizedAccessException("error deleting dcs-bios directory", e);
        }

        log.LogInformation("dcs-bios deleted");

        await UpdateExportLua(ScriptsPath(dcsBiosPath), false);
    }
}

internal static partial class Regexer
{
    [GeneratedRegex(
        """
        ^\s*version\s*=\s*"(.+?)"
        """
    )]
    internal static partial Regex BiosConfigVersionRegex();
}

internal enum UpdateExportLuaResult
{
    Success,

    /// <summary>
    /// The Export.lua file contained a sentinel start string, but no sentinel end string.
    /// </summary>
    InvalidFormat,
    DirectoryNotFound,
    UnauthorizedAccess,
}
