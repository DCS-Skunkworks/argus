using System.Threading.Tasks;
using Services.Core;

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
    Task<Result<ReloadConfigurationStatus, IBiosConfiguration>> ReloadConfiguration(
        string dcsBiosConfigurationPath
    );
}

/// <summary>
/// Status of reloading the configuration.
/// </summary>
public enum ReloadConfigurationStatus
{
    /// <summary>
    /// The configuration was read successfully.
    /// </summary>
    Success,

    /// <summary>
    /// No modules were found in the configured directory.
    /// </summary>
    ModulesNotFound,

    /// <summary>
    /// No AircraftAliases.json file was found in the configured directory.
    /// </summary>
    AircraftAliasesNotFound,

    /// <summary>
    /// An exception occurred while reading the configuration.
    /// </summary>
    /// <remarks>
    /// A JSON Processing Exception can occur if the format of the AircraftAliases.json file is invalid.
    /// </remarks>
    Exception,
}
