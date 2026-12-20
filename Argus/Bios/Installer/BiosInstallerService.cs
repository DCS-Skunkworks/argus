using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Argus.Bios.Installer.Github;
using Microsoft.Extensions.Logging;
using Testably.Abstractions;
using CurrentVersionResult = Argus.Core.Result<
    Argus.Bios.Installer.CurrentVersionStatus,
    Argus.Bios.Installer.BiosVersion
>;
using DownloadResult = Argus.Core.Result<Argus.Bios.Installer.DownloadStatus, string>;

namespace Argus.Bios.Installer;

public class BiosInstallerService(
    IGithubClient githubClient,
    IFileSystem fileSystem,
    ILogger<BiosInstallerService> log
) : IBiosInstallerService
{
    private const string BiosConfigFileName = "BIOSConfig.lua";

    private static readonly Regex BiosConfigVersionMatcher = Regexer.BiosConfigVersionRegex();

    public async Task<GithubReleaseResponse?> GetLatestRelease()
    {
        return await githubClient.GetLatestRelease();
    }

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

    public async Task<DownloadResult> Download(GithubReleaseResponse release)
    {
        var location = fileSystem.Directory.CreateTempSubdirectory();

        log.LogInformation("downloading latest version of dcs-bios");

        var asset = release.Assets.FirstOrDefault(a => a.Name == $"DCS-BIOS_{release.TagName}.zip");

        if (asset is null)
        {
            log.LogWarning("unable to find release asset");
            return DownloadResult.Fail(DownloadStatus.AssetNotFound);
        }

        var assetPath = await githubClient.DownloadRelease(
            asset.BrowserDownloadUrl,
            location.FullName,
            asset.Name
        );

        if (assetPath is null)
        {
            fileSystem.Directory.Delete(location.FullName, true);

            return DownloadResult.Fail(DownloadStatus.DownloadFailed);
        }

        log.LogInformation("downloaded dcs-bios to {Path}", location.FullName);

        return DownloadResult.Success(assetPath);
    }

    public async Task<InstallStatus> Install(string dcsBiosFile, string installDcsBiosPath)
    {
        if (!fileSystem.File.Exists(dcsBiosFile))
        {
            log.LogError("dcs-bios asset not found at {File}", dcsBiosFile);
            return InstallStatus.DownloadFileNotFound;
        }

        var installLocation = Environment.ExpandEnvironmentVariables(installDcsBiosPath);

        // we want to clear the dcs-bios directory
        // we want to extract to scripts
        // don't overwrite export.lua

        var scriptsPath = ScriptsPath(installDcsBiosPath);

        // create all subdirectories up to installLocation
        fileSystem.Directory.CreateDirectory(scriptsPath);

        // but we don't actually want installLocation, since we're going to move a folder there
        // delete recursively in case there is something in there
        if (fileSystem.Directory.Exists(installLocation))
        {
            fileSystem.Directory.Delete(installLocation, true);
        }

        await using (var zipFile = await fileSystem.ZipFile.OpenReadAsync(dcsBiosFile))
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
                var directory = fileSystem.FileInfo.New(destinationPath).DirectoryName;
                if (directory is not null)
                {
                    fileSystem.Directory.CreateDirectory(directory);
                }
                await e.ExtractToFileAsync(destinationPath);
            }
        }

        var updateExportLuaResult = await UpdateExportLua(scriptsPath);

        if (updateExportLuaResult is UpdateExportLuaResult.Success)
        {
            log.LogInformation("removing temporary download {Path}", dcsBiosFile);
            fileSystem.File.Delete(dcsBiosFile);
        }

        return updateExportLuaResult switch
        {
            UpdateExportLuaResult.Success => InstallStatus.Success,
            UpdateExportLuaResult.InvalidFormat => InstallStatus.InvalidExportLuaFormat,
            _ => throw new ArgumentOutOfRangeException(nameof(updateExportLuaResult)),
        };
    }

    private string ScriptsPath(string dcsBiosPath)
    {
        return fileSystem.DirectoryInfo.New(dcsBiosPath).Parent!.FullName;
    }

    private async Task<UpdateExportLuaResult> UpdateExportLua(
        string scriptsPath,
        bool install = true
    )
    {
        scriptsPath = Environment.ExpandEnvironmentVariables(scriptsPath);

        var exportLuaPath = fileSystem.Path.Combine(scriptsPath, "Export.lua");

        const string exportLuaLine = "dofile(lfs.writedir() .. [[Scripts/DCS-BIOS/BIOS.lua]])";
        const string sentinel = "-- @DCS-BIOS";
        const string sentinelStart = $"{sentinel} start@";
        const string sentinelEnd = $"{sentinel} end@";

        List<string> contents = [sentinelStart, exportLuaLine, sentinelEnd];

        if (!fileSystem.File.Exists(exportLuaPath))
        {
            if (install)
            {
                await fileSystem.File.WriteAllLinesAsync(exportLuaPath, contents);
            }

            return UpdateExportLuaResult.Success;
        }

        var exportLuaContents = await fileSystem.File.ReadAllLinesAsync(exportLuaPath);

        List<string> newExportLuaLines = [];
        var needsAppend = true;

        for (var i = 0; i < exportLuaContents.Length; i++)
        {
            var line = exportLuaContents[i];
            if (line == sentinelStart)
            {
                var end = exportLuaContents.IndexOf(sentinelEnd);
                if (end < i)
                {
                    log.LogError("invalid export.lua format, aborting update");
                    return UpdateExportLuaResult.InvalidFormat;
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

        await fileSystem.File.WriteAllLinesAsync(exportLuaPath, newExportLuaLines);

        return UpdateExportLuaResult.Success;
    }

    public async Task Uninstall(string dcsBiosPath)
    {
        fileSystem.Directory.Delete(dcsBiosPath, true);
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
}
