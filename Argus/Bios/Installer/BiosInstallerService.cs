using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Argus.Bios.Installer.Github;
using Argus.Options.Bios;
using Microsoft.Extensions.Logging;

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

    public async Task<UpdateResponse> CheckForUpdates()
    {
        var latestRelease = await githubClient.GetLatestRelease();
        var currentVersion = await GetCurrentVersion();

        return new UpdateResponse(currentVersion, latestRelease);
    }

    private async Task<Version?> GetCurrentVersion()
    {
        var dcsBiosPath = options.BiosOptions.DcsBiosPath;

        if (dcsBiosPath is null)
        {
            return null;
        }

        var configFilePath = Environment.ExpandEnvironmentVariables(
            fileSystem.Path.Combine(dcsBiosPath, BiosConfigFileName)
        );

        if (!fileSystem.File.Exists(configFilePath))
        {
            return null;
        }

        var biosConfigLines = fileSystem.File.ReadLinesAsync(configFilePath);
        var configLine = await biosConfigLines
            .Select(l => l.Trim())
            .Select(l => BiosConfigVersionMatcher.Match(l))
            .FirstOrDefaultAsync(m => m.Success);

        if (configLine is null)
        {
            return null;
        }

        var currentVersion = configLine.Groups[1].Value;
        var currentVersionAsVersion = Version.TryParse(currentVersion, out var v) ? v : null;

        return currentVersionAsVersion;
    }

    public async Task DownloadAndInstall(GithubReleaseResponse release)
    {
        var location = await Download(release);

        if (location is null)
        {
            log.LogError("Error downloading new dcs-bios version");
            return;
        }

        log.LogInformation("downloaded dcs-bios to {Path}", location.FullName);

        try
        {
            await Install(location);
        }
        finally
        {
            log.LogInformation("removing temporary directory {Path}", location.FullName);
            fileSystem.Directory.Delete(location.FullName, true);
        }
    }

    private async Task<IDirectoryInfo?> Download(GithubReleaseResponse release)
    {
        return await githubClient.DownloadRelease(release);
    }

    private async Task Install(IDirectoryInfo downloadLocation)
    {
        var biosPath = options.BiosOptions.DcsBiosPath;

        if (biosPath is null)
        {
            log.LogWarning("unable to download dcs-bios without valid path");
            return;
        }

        var temporaryInstallLocation = fileSystem.Path.Combine(
            downloadLocation.FullName,
            "DCS-BIOS"
        );

        if (!fileSystem.Directory.Exists(temporaryInstallLocation))
        {
            log.LogError(
                "temporary download directory empty {Directory}",
                downloadLocation.FullName
            );
            return;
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

        await UpdateExportLua();
    }

    private async Task UpdateExportLua()
    {
        var scriptsPath = options.BiosOptions.DcsScriptsPath;
        if (scriptsPath is null)
        {
            log.LogWarning("no scripts path present, unable to update export.lua");
            return;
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
            return;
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
                    return;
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
    }
}

internal static partial class Regexer
{
    [GeneratedRegex(
        """
        ^\s*version\s*=\s*"([\d\.]+)"
        """
    )]
    internal static partial Regex BiosConfigVersionRegex();
}
