using System;
using System.Collections.Generic;
using System.IO.Abstractions;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Argus.Bios.Installer.Github;
using Argus.Options.Bios;
using Microsoft.Extensions.Logging;
using CurrentVersionResult = Argus.Core.Result<
    Argus.Bios.Installer.CurrentVersionStatus,
    Argus.Bios.Installer.BiosVersion
>;
using DownloadResult = Argus.Core.Result<Argus.Bios.Installer.DownloadStatus, string>;

namespace Argus.Bios.Installer;

public class BiosInstallerService(
    IGithubClient githubClient,
    IBiosOptionsService options,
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

    public async Task<CurrentVersionResult> GetCurrentVersion()
    {
        var dcsBiosPath = options.BiosOptions.DcsBiosPath;

        if (dcsBiosPath is null)
        {
            return CurrentVersionResult.Fail(CurrentVersionStatus.DcsBiosPathNotConfigured);
        }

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

        Version version;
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

        var downloadSuccess = await githubClient.DownloadRelease(
            asset.BrowserDownloadUrl,
            location.FullName
        );

        if (!downloadSuccess)
        {
            fileSystem.Directory.Delete(location.FullName, true);

            return DownloadResult.Fail(DownloadStatus.DownloadFailed);
        }

        log.LogInformation("downloaded dcs-bios to {Path}", location.FullName);

        return DownloadResult.Success(location.FullName);
    }

    public async Task<InstallStatus> Install(string downloadPath)
    {
        var biosPath = options.BiosOptions.DcsBiosPath;

        if (biosPath is null)
        {
            log.LogWarning("unable to download dcs-bios without valid path");
            return InstallStatus.DcsBiosPathNotConfigured;
        }

        var temporaryInstallLocation = fileSystem.Path.Combine(downloadPath, "DCS-BIOS");

        if (!fileSystem.Directory.Exists(temporaryInstallLocation))
        {
            log.LogError("temporary download directory empty {Directory}", downloadPath);
            return InstallStatus.DownloadDirectoryEmpty;
        }

        var installLocation = Environment.ExpandEnvironmentVariables(biosPath);

        if (!fileSystem.Directory.Exists(installLocation))
        {
            // create all subdirectories up to installLocation
            fileSystem.Directory.CreateDirectory(installLocation);
        }

        // but we don't actually want installLocation, since we're going to move a folder there
        // delete recursively in case there is something in there
        fileSystem.Directory.Delete(installLocation, true);

        fileSystem.Directory.Move(temporaryInstallLocation, installLocation);

        var updateExportLuaResult = await UpdateExportLua();

        if (updateExportLuaResult is UpdateExportLuaResult.Success)
        {
            log.LogInformation("removing temporary directory {Path}", downloadPath);
            fileSystem.Directory.Delete(downloadPath, true);
        }

        return updateExportLuaResult switch
        {
            UpdateExportLuaResult.Success => InstallStatus.Success,
            UpdateExportLuaResult.NoDcsBiosScriptsPath => InstallStatus.DcsBiosPathNotConfigured,
            UpdateExportLuaResult.InvalidFormat => InstallStatus.InvalidExportLuaFormat,
            _ => throw new ArgumentOutOfRangeException(nameof(updateExportLuaResult)),
        };
    }

    private async Task<UpdateExportLuaResult> UpdateExportLua()
    {
        var scriptsPath = options.BiosOptions.DcsScriptsPath;
        if (scriptsPath is null)
        {
            // this shouldn't be reachable if called from Install where DcsPath is already checked
            log.LogWarning("no scripts path present, unable to update export.lua");
            return UpdateExportLuaResult.NoDcsBiosScriptsPath;
        }

        scriptsPath = Environment.ExpandEnvironmentVariables(scriptsPath);

        var exportLuaPath = fileSystem.Path.Combine(scriptsPath, "Export.lua");

        const string exportLuaLine = "dofile(lfs.writedir() .. [[Scripts/DCS-BIOS/BIOS.lua]])";
        const string sentinel = "-- @DCS-BIOS";
        const string sentinelStart = $"{sentinel} start@";
        const string sentinelEnd = $"{sentinel} end@";

        List<string> contents = [sentinelStart, exportLuaLine, sentinelEnd];

        if (!fileSystem.File.Exists(exportLuaPath))
        {
            await fileSystem.File.WriteAllLinesAsync(exportLuaPath, contents);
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

                newExportLuaLines.AddRange(contents);
                needsAppend = false;
                continue;
            }

            if (line.Contains("DCS-BIOS") && !line.StartsWith("--"))
            {
                // if we're here, it's likely a legacy export (which isn't commented out)
                // add the new export instead
                newExportLuaLines.AddRange(contents);
                needsAppend = false;
                continue;
            }

            newExportLuaLines.Add(line);
        }

        if (needsAppend)
        {
            newExportLuaLines.AddRange(contents);
        }

        await fileSystem.File.WriteAllLinesAsync(exportLuaPath, newExportLuaLines);

        return UpdateExportLuaResult.Success;
    }
}

internal static partial class Regexer
{
    [GeneratedRegex(
        """
        ^\s*version\s*=\s*"((?:0|[1-9]\d*)\.(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)(?:-(?:(?:0|[1-9]\d*|\d*[a-zA-Z-][0-9a-zA-Z-]*)(?:\.(?:0|[1-9]\d*|\d*[a-zA-Z-][0-9a-zA-Z-]*))*))?(?:\+([0-9a-zA-Z-]+(?:\.[0-9a-zA-Z-]+)*))?)"
        """
    )]
    internal static partial Regex BiosConfigVersionRegex();
}

internal enum UpdateExportLuaResult
{
    Success,

    /// <summary>
    /// The DCS-BIOS path has not been configured.
    /// </summary>
    NoDcsBiosScriptsPath,

    /// <summary>
    /// The Export.lua file contained a sentinel start string, but no sentinel end string.
    /// </summary>
    InvalidFormat,
}
