using System;
using System.Text.Json;
using System.Threading.Tasks;
using DcsBios.Communicator.Configuration;
using Microsoft.Extensions.Logging;
using ReloadConfigurationResult = Services.Core.Result<
    Services.Bios.Client.ReloadConfigurationStatus,
    Services.Bios.Client.IBiosConfiguration
>;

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
    public async Task<ReloadConfigurationResult> ReloadConfiguration(
        string dcsBiosConfigurationPath
    )
    {
        IAircraftBiosConfiguration[] configurations;

        try
        {
            configurations = await AircraftBiosConfiguration.AllConfigurations(
                "AircraftAliases.json",
                loggerFactory.CreateLogger<AircraftBiosConfiguration>(),
                dcsBiosConfigurationPath
            );
        }
        catch (JsonException e)
        {
            _log.LogError(e, "Exception occurred while reading dcs-bios configuration");
            return ReloadConfigurationResult.Fail(ReloadConfigurationStatus.Exception);
        }

        var buildResult = BiosConfiguration.Build(configurations);

        return buildResult switch
        {
            (BuildStatus.Success, { } data) => ReloadConfigurationResult.Success(
                _biosConfiguration = data
            ),
            (BuildStatus.ControlsNotFound, _) => ReloadConfigurationResult.Fail(
                ReloadConfigurationStatus.ModulesNotFound
            ),
            (BuildStatus.AliasesNotFound, _) => ReloadConfigurationResult.Fail(
                ReloadConfigurationStatus.AircraftAliasesNotFound
            ),
            _ => throw new Exception("Invalid switch result"),
        };
    }
}
