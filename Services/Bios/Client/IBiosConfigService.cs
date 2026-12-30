using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace Services.Bios.Client;

/// <summary>
/// Service for loading DCS-BIOS configuration.
/// </summary>
public interface IBiosConfigService
{
    /// <summary>
    /// Whether the config has been loaded.
    /// </summary>
    bool ConfigLoaded { get; }

    /// <summary>
    /// Gets the bios config.
    /// </summary>
    IBiosConfiguration? GetCachedConfig();

    /// <summary>
    /// Reloads the bios configuration from disk.
    /// </summary>
    /// <exception cref="ModulesNotFoundException">No controls were found</exception>
    /// <exception cref="AircraftAliasesNotFoundException">AircraftAliases.json was not found</exception>
    /// <exception cref="JsonException">An exception occurred while deserializing json</exception>
    Task<IBiosConfiguration> ReloadConfiguration(string dcsBiosConfigurationPath);
}

/// <summary>
/// No modules were found in the configured directory.
/// </summary>
/// <param name="message">The error message</param>
/// <param name="innerException">The inner exception, if any</param>
public class ModulesNotFoundException(string? message = null, Exception? innerException = null)
    : Exception(message, innerException);

/// <summary>
/// No AircraftAliases.json file was found in the configured directory.
/// </summary>
/// <param name="message">The error message</param>
/// <param name="innerException">The inner exception, if any</param>
public class AircraftAliasesNotFoundException(
    string? message = null,
    Exception? innerException = null
) : Exception(message, innerException);
