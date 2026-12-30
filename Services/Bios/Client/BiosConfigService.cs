using System.Text.Json;
using System.Threading.Tasks;
using DcsBios.Communicator.Configuration;
using Microsoft.Extensions.Logging;

namespace Services.Bios.Client;

/// <inheritdoc/>
public class BiosConfigService(ILoggerFactory loggerFactory) : IBiosConfigService
{
    /// <inheritdoc/>
    public bool ConfigLoaded => _biosConfiguration is not null;

    private readonly ILogger<BiosConfigService> _log =
        loggerFactory.CreateLogger<BiosConfigService>();
    private BiosConfiguration? _biosConfiguration;

    /// <inheritdoc/>
    public IBiosConfiguration? GetCachedConfig()
    {
        return _biosConfiguration;
    }

    /// <inheritdoc/>
    public async Task<IBiosConfiguration> ReloadConfiguration(string dcsBiosConfigurationPath)
    {
        IAircraftBiosConfiguration[] configurations =
            await AircraftBiosConfiguration.AllConfigurations(
                "AircraftAliases.json",
                loggerFactory.CreateLogger<AircraftBiosConfiguration>(),
                dcsBiosConfigurationPath
            );

        _biosConfiguration = BiosConfiguration.Build(configurations);
        return _biosConfiguration;
    }
}
