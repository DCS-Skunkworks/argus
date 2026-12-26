using System.Threading.Tasks;
using Services.Core;

namespace Services.Bios.Client;

public interface IBiosConfigService
{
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
