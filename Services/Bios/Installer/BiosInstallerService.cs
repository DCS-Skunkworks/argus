using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Services.Bios.Installer.Github;
using Testably.Abstractions;
using CurrentVersionResult = Services.Core.Result<
    Services.Bios.Installer.CurrentVersionStatus,
    Services.Bios.Installer.BiosVersion
>;
using DownloadResult = Services.Core.Result<Services.Bios.Installer.DownloadStatus, string>;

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
    public async Task<DownloadResult> Download(GithubReleaseResponse release)
    {
        log.LogInformation("downloading latest version of dcs-bios");

        var asset = release.Assets.FirstOrDefault(a => a.Name == $"DCS-BIOS_{release.TagName}.zip");

        if (asset is null)
        {
            log.LogWarning("unable to find release asset");
            return DownloadResult.Fail(DownloadStatus.AssetNotFound);
        }

        await using var assetStream = await githubClient.DownloadRelease(asset.BrowserDownloadUrl);

        if (assetStream is null)
        {
            return DownloadResult.Fail(DownloadStatus.DownloadFailed);
        }

        var location = fileSystem.Directory.CreateTempSubdirectory();

        var path = fileSystem.Path.Combine(location.FullName, asset.Name);
        await using var fileStream = fileSystem.File.OpenWrite(path); // if writing to a temp directory fails, eep
        await assetStream.CopyToAsync(fileStream);

        log.LogInformation("downloaded dcs-bios");

        return DownloadResult.Success(path);
    }

    /// <inheritdoc/>
    public async Task<InstallStatus> Install(string dcsBiosFile, string installDcsBiosPath)
    {
        if (!fileSystem.File.Exists(dcsBiosFile))
        {
            log.LogError("dcs-bios asset not found");
            return InstallStatus.DownloadFileNotFound;
        }

        var installLocation = Environment.ExpandEnvironmentVariables(installDcsBiosPath);

        // we want to clear the dcs-bios directory
        // we want to extract to scripts
        // don't overwrite export.lua

        var scriptsPath = ScriptsPath(installDcsBiosPath);

        // create all subdirectories up to installLocation
        var createScriptsDirectoryStatus = fileSystem.Directory.CreateDirectoryChecked(scriptsPath);

        if (createScriptsDirectoryStatus is not CheckedFileSystem.DirectoryCreateStatus.Success)
        {
            log.LogError(
                "unable to create scripts directory with status {}",
                createScriptsDirectoryStatus
            );

            return createScriptsDirectoryStatus switch
            {
                CheckedFileSystem.DirectoryCreateStatus.DirectoryNotFound =>
                    InstallStatus.DirectoryNotFound,
                CheckedFileSystem.DirectoryCreateStatus.UnauthorizedAccess =>
                    InstallStatus.UnauthorizedAccess,
                _ => throw new ArgumentOutOfRangeException(),
            };
        }

        log.LogInformation("created scripts directory");

        // but we don't actually want installLocation, since we're going to move a folder there
        // delete recursively in case there is something in there
        if (fileSystem.Directory.Exists(installLocation))
        {
            var installLocationDeleteStatus = fileSystem.Directory.DeleteChecked(
                installLocation,
                true
            );

            if (installLocationDeleteStatus is not CheckedFileSystem.DirectoryDeleteStatus.Success)
            {
                log.LogError(
                    "unable to clear installation directory with status {}",
                    installLocationDeleteStatus
                );

                return installLocationDeleteStatus switch
                {
                    CheckedFileSystem.DirectoryDeleteStatus.DirectoryNotFound =>
                        InstallStatus.DirectoryNotFound,
                    CheckedFileSystem.DirectoryDeleteStatus.UnauthorizedAccess =>
                        InstallStatus.UnauthorizedAccess,
                    _ => throw new ArgumentOutOfRangeException(),
                };
            }

            log.LogInformation("cleared install location directory");
        }

        var zipReadResult = await fileSystem.ZipFile.OpenReadCheckedAsync(dcsBiosFile);

        if (
            zipReadResult
            is not { Status: CheckedFileSystem.ZipFileOpenReadStatus.Success, Data: { } zipFile }
        )
        {
            log.LogError(
                "error reading downloaded dcs-bios zip file with status {Status}",
                zipReadResult.Status
            );

            return zipReadResult.Status switch
            {
                CheckedFileSystem.ZipFileOpenReadStatus.UnauthorizedAccess =>
                    InstallStatus.UnauthorizedAccess,
                CheckedFileSystem.ZipFileOpenReadStatus.DirectoryNotFound =>
                    InstallStatus.DirectoryNotFound,
                CheckedFileSystem.ZipFileOpenReadStatus.FileNotFound =>
                    InstallStatus.DownloadFileNotFound,
                _ => throw new ArgumentOutOfRangeException(),
            };
        }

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
                var directory = fileSystem.FileInfo.New(destinationPath).DirectoryName;
                if (directory is not null)
                {
                    var createSubZipDirStatus = fileSystem.Directory.CreateDirectoryChecked(
                        directory
                    );

                    if (
                        createSubZipDirStatus is not CheckedFileSystem.DirectoryCreateStatus.Success
                    )
                    {
                        log.LogError(
                            "unable to create directory from zip with status {}",
                            createSubZipDirStatus
                        );

                        return createSubZipDirStatus switch
                        {
                            CheckedFileSystem.DirectoryCreateStatus.DirectoryNotFound =>
                                InstallStatus.DirectoryNotFound,
                            CheckedFileSystem.DirectoryCreateStatus.UnauthorizedAccess =>
                                InstallStatus.UnauthorizedAccess,
                            _ => throw new ArgumentOutOfRangeException(),
                        };
                    }
                }

                var extractStatus = await e.ExtractToFileCheckedAsync(destinationPath);

                if (
                    extractStatus
                    is not CheckedFileSystem.ZipArchiveEntryExtractToFileStatus.Success
                )
                {
                    return extractStatus switch
                    {
                        CheckedFileSystem.ZipArchiveEntryExtractToFileStatus.UnauthorizedAccess =>
                            InstallStatus.UnauthorizedAccess,
                        CheckedFileSystem.ZipArchiveEntryExtractToFileStatus.DirectoryNotFound =>
                            InstallStatus.DirectoryNotFound, // this shouldn't be possible
                        _ => throw new ArgumentOutOfRangeException(),
                    };
                }
            }
        }

        var updateExportLuaResult = await UpdateExportLua(scriptsPath);

        if (updateExportLuaResult is UpdateExportLuaResult.Success)
        {
            log.LogInformation("removing temporary download file");

            var deleteTemporaryDownloadStatus = fileSystem.File.DeleteChecked(dcsBiosFile);

            if (deleteTemporaryDownloadStatus is CheckedFileSystem.FileDeleteStatus.Success)
            {
                log.LogInformation("temporary download file deleted");
            }
            else
            {
                // this is fine, it'll get cleaned up on restart anyway
                log.LogWarning("unable to delete temporary download");
            }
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
            log.LogInformation("No Export.lua file found");

            if (install)
            {
                var createExportLuaStatus = await fileSystem.File.WriteAllLinesCheckedAsync(
                    exportLuaPath,
                    contents
                );

                if (createExportLuaStatus is not CheckedFileSystem.FileWriteAllLinesStatus.Success)
                {
                    log.LogError(
                        "unable to create Export.lua with status {}",
                        createExportLuaStatus
                    );

                    return createExportLuaStatus switch
                    {
                        CheckedFileSystem.FileWriteAllLinesStatus.DirectoryNotFound =>
                            UpdateExportLuaResult.DirectoryNotFound,
                        CheckedFileSystem.FileWriteAllLinesStatus.UnauthorizedAccess =>
                            UpdateExportLuaResult.UnauthorizedAccess,
                        _ => throw new ArgumentOutOfRangeException(),
                    };
                }

                log.LogInformation("created new Export.lua file");
            }

            return UpdateExportLuaResult.Success;
        }

        var readResult = await fileSystem.File.ReadAllLinesCheckedAsync(exportLuaPath);

        if (
            readResult
            is not {
                Status: CheckedFileSystem.FileReadAllLinesStatus.Success,
                Data: { } exportLuaContents,
            }
        )
        {
            log.LogError("error reading Export.lua with status {}", readResult.Status);

            return readResult.Status switch
            {
                CheckedFileSystem.FileReadAllLinesStatus.DirectoryNotFound =>
                    UpdateExportLuaResult.DirectoryNotFound,
                CheckedFileSystem.FileReadAllLinesStatus.FileNotFound =>
                    throw new FileNotFoundException("unable to locate Export.lua"), // we just checked this exists
                CheckedFileSystem.FileReadAllLinesStatus.UnauthorizedAccess =>
                    UpdateExportLuaResult.UnauthorizedAccess,
                _ => throw new ArgumentOutOfRangeException(),
            };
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

        var updateExportLuaStatus = await fileSystem.File.WriteAllLinesCheckedAsync(
            exportLuaPath,
            newExportLuaLines
        );

        if (updateExportLuaStatus is not CheckedFileSystem.FileWriteAllLinesStatus.Success)
        {
            log.LogError("error updating Export.lua with status {}", updateExportLuaStatus);

            return updateExportLuaStatus switch
            {
                CheckedFileSystem.FileWriteAllLinesStatus.DirectoryNotFound =>
                    UpdateExportLuaResult.DirectoryNotFound,
                CheckedFileSystem.FileWriteAllLinesStatus.UnauthorizedAccess =>
                    UpdateExportLuaResult.UnauthorizedAccess,
                _ => throw new ArgumentOutOfRangeException(),
            };
        }

        log.LogInformation("updated Export.lua");

        return UpdateExportLuaResult.Success;
    }

    /// <inheritdoc/>
    public async Task<UninstallStatus> Uninstall(string dcsBiosPath)
    {
        var deleteStatus = fileSystem.Directory.DeleteChecked(dcsBiosPath, true);

        if (
            deleteStatus
            is not CheckedFileSystem.DirectoryDeleteStatus.Success
                and not CheckedFileSystem.DirectoryDeleteStatus.DirectoryNotFound
        )
        {
            log.LogError("error deleting dcs-bios install with status {}", deleteStatus);

            return deleteStatus switch
            {
                CheckedFileSystem.DirectoryDeleteStatus.UnauthorizedAccess =>
                    UninstallStatus.UnauthorizedAccess,
                _ => throw new ArgumentOutOfRangeException(),
            };
        }

        log.LogInformation("dcs-bios deleted");

        var status = await UpdateExportLua(ScriptsPath(dcsBiosPath), false);

        return status switch
        {
            UpdateExportLuaResult.Success or UpdateExportLuaResult.DirectoryNotFound =>
                UninstallStatus.Success,
            UpdateExportLuaResult.InvalidFormat => UninstallStatus.InvalidExportLuaFormat,
            UpdateExportLuaResult.UnauthorizedAccess => UninstallStatus.UnauthorizedAccess,
            _ => throw new ArgumentOutOfRangeException(),
        };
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
