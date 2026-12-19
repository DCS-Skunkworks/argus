using System.Threading.Tasks;
using Argus.Core;

namespace Argus.Bios.Client;

public interface IBiosConfigService
{
    bool ConfigLoaded { get; }

    /// <summary>
    /// Gets the bios config.
    /// </summary>
    BiosConfiguration? GetCachedConfig();

    /// <summary>
    /// Reloads the bios configuration from disk.
    /// </summary>
    Task<Result<ReloadConfigurationStatus, BiosConfiguration>> ReloadConfiguration();
}

public enum ReloadConfigurationStatus
{
    /// <summary>
    /// The configuration was read successfully.
    /// </summary>
    Success,

    /// <summary>
    /// The dcs-bios path was not configured.
    /// </summary>
    DcsBiosConfigurationPathNotConfigured,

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
