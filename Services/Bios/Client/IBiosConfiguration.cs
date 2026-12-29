using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using DcsBios.Communicator.Configuration;

namespace Services.Bios.Client;

/// <summary>
/// A DCS-BIOS configuration.
/// </summary>
public interface IBiosConfiguration
{
    /// <summary>
    /// All parent module configurations.
    /// </summary>
    IReadOnlyList<IAircraftBiosConfiguration> Configurations { get; }

    /// <summary>
    /// Gets all parent modules.
    /// </summary>
    List<string> GetModules();

    /// <summary>
    /// Attempts to get a list of parent modules for a given alias.
    /// </summary>
    /// <param name="alias">The alias to fetch</param>
    /// <param name="exportedModules">The exported modules, or null if the alias was not found</param>
    /// <returns><c>true</c> if the alias exists, otherwise <c>false</c></returns>
    bool TryGetExportedModules(
        string alias,
        [NotNullWhen(true)] out IReadOnlySet<string>? exportedModules
    );
}
