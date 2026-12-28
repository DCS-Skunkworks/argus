using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Threading;
using System.Threading.Tasks;
using Services.Core;
using Testably.Abstractions;

namespace Services.Bios.Installer;

internal static class CheckedFileSystem
{
    extension(IFile file)
    {
        internal async Task<Result<FileReadAllLinesStatus, string[]>> ReadAllLinesCheckedAsync(
            string path
        )
        {
            try
            {
                var lines = await file.ReadAllLinesAsync(path);
                return Result<FileReadAllLinesStatus, string[]>.Success(lines);
            }
            catch (DirectoryNotFoundException)
            {
                return Result<FileReadAllLinesStatus, string[]>.Fail(
                    FileReadAllLinesStatus.DirectoryNotFound
                );
            }
            catch (FileNotFoundException)
            {
                return Result<FileReadAllLinesStatus, string[]>.Fail(
                    FileReadAllLinesStatus.FileNotFound
                );
            }
            catch (UnauthorizedAccessException)
            {
                return Result<FileReadAllLinesStatus, string[]>.Fail(
                    FileReadAllLinesStatus.UnauthorizedAccess
                );
            }
        }

        internal async Task<FileWriteAllLinesStatus> WriteAllLinesCheckedAsync(
            string path,
            IEnumerable<string> contents
        )
        {
            try
            {
                await file.WriteAllLinesAsync(path, contents);
            }
            catch (DirectoryNotFoundException)
            {
                return FileWriteAllLinesStatus.DirectoryNotFound;
            }
            catch (UnauthorizedAccessException)
            {
                return FileWriteAllLinesStatus.UnauthorizedAccess;
            }

            return FileWriteAllLinesStatus.Success;
        }

        internal FileDeleteStatus DeleteChecked(string path)
        {
            try
            {
                file.Delete(path);
            }
            catch (DirectoryNotFoundException)
            {
                return FileDeleteStatus.DirectoryNotFound;
            }
            catch (Exception e) when (e is UnauthorizedAccessException or IOException)
            {
                return FileDeleteStatus.UnauthorizedAccess;
            }

            return FileDeleteStatus.Success;
        }
    }

    extension(IDirectory directory)
    {
        internal DirectoryCreateStatus CreateDirectoryChecked(string path)
        {
            try
            {
                directory.CreateDirectory(path);
            }
            catch (DirectoryNotFoundException)
            {
                return DirectoryCreateStatus.DirectoryNotFound;
            }
            catch (UnauthorizedAccessException)
            {
                return DirectoryCreateStatus.UnauthorizedAccess;
            }

            return DirectoryCreateStatus.Success;
        }

        internal DirectoryDeleteStatus DeleteChecked(string path, bool recursive)
        {
            try
            {
                directory.Delete(path, recursive);
            }
            catch (DirectoryNotFoundException)
            {
                return DirectoryDeleteStatus.DirectoryNotFound;
            }
            catch (Exception e) when (e is UnauthorizedAccessException or IOException)
            {
                return DirectoryDeleteStatus.UnauthorizedAccess;
            }

            return DirectoryDeleteStatus.Success;
        }
    }

    extension(IZipFile zipFile)
    {
        internal async Task<Result<ZipFileOpenReadStatus, IZipArchive>> OpenReadCheckedAsync(
            string path,
            CancellationToken ctx = default
        )
        {
            try
            {
                var archive = await zipFile.OpenReadAsync(path, ctx);
                return Result<ZipFileOpenReadStatus, IZipArchive>.Success(archive);
            }
            catch (UnauthorizedAccessException)
            {
                return Result<ZipFileOpenReadStatus, IZipArchive>.Fail(
                    ZipFileOpenReadStatus.UnauthorizedAccess
                );
            }
            catch (DirectoryNotFoundException)
            {
                return Result<ZipFileOpenReadStatus, IZipArchive>.Fail(
                    ZipFileOpenReadStatus.DirectoryNotFound
                );
            }
            catch (FileNotFoundException)
            {
                return Result<ZipFileOpenReadStatus, IZipArchive>.Fail(
                    ZipFileOpenReadStatus.FileNotFound
                );
            }
        }
    }

    extension(IZipArchiveEntry zipArchiveEntry)
    {
        internal async Task<ZipArchiveEntryExtractToFileStatus> ExtractToFileCheckedAsync(
            string destinationPath
        )
        {
            try
            {
                await zipArchiveEntry.ExtractToFileAsync(destinationPath);
            }
            catch (UnauthorizedAccessException)
            {
                return ZipArchiveEntryExtractToFileStatus.UnauthorizedAccess;
            }
            catch (DirectoryNotFoundException)
            {
                return ZipArchiveEntryExtractToFileStatus.DirectoryNotFound;
            }

            return ZipArchiveEntryExtractToFileStatus.Success;
        }
    }

    internal enum FileWriteAllLinesStatus
    {
        Success,
        DirectoryNotFound,
        UnauthorizedAccess,
    }

    internal enum FileReadAllLinesStatus
    {
        Success,
        DirectoryNotFound,
        FileNotFound,
        UnauthorizedAccess,
    }

    internal enum FileDeleteStatus
    {
        Success,
        DirectoryNotFound,
        UnauthorizedAccess,
    }

    internal enum DirectoryCreateStatus
    {
        Success,
        DirectoryNotFound,
        UnauthorizedAccess,
    }

    internal enum DirectoryDeleteStatus
    {
        Success,
        DirectoryNotFound,
        UnauthorizedAccess,
    }

    internal enum ZipFileOpenReadStatus
    {
        Success,
        UnauthorizedAccess,
        DirectoryNotFound,
        FileNotFound,
    }

    internal enum ZipArchiveEntryExtractToFileStatus
    {
        Success,
        UnauthorizedAccess,
        DirectoryNotFound,
    }
}
