using System;

namespace Services.Exceptions;

/// <summary>
/// Exception thrown when a file's expected contents are invalid.
/// </summary>
/// <param name="fileName">The name of the file</param>
/// <param name="message">The error message</param>
/// <param name="innerException">The inner exception, if any</param>
public class FileFormatException(
    string fileName,
    string? message = null,
    Exception? innerException = null
) : Exception(message, innerException)
{
    /// <summary>
    /// The name of the file.
    /// </summary>
    public string FileName { get; } = fileName;
}
