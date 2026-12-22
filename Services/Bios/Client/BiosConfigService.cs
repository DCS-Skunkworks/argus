using System;
using System.Text.Json;
using System.Threading.Tasks;
using DcsBios.Communicator.Configuration;
using Microsoft.Extensions.Logging;
using ReloadConfigurationResult = Services.Core.Result<
    Services.Bios.Client.ReloadConfigurationStatus,
    Services.Bios.Client.BiosConfiguration
>;

namespace Services.Bios.Client;

public class BiosConfigService(ILogger<AircraftBiosConfiguration> logger) : IBiosConfigService
{
    public bool ConfigLoaded => _biosConfiguration is not null;

    private BiosConfiguration? _biosConfiguration;

    public BiosConfiguration? GetCachedConfig()
    {
        return _biosConfiguration;
    }

    public async Task<ReloadConfigurationResult> ReloadConfiguration(
        string dcsBiosConfigurationPath
    )
    {
        IAircraftBiosConfiguration[] configurations;

        try
        {
            configurations = await AircraftBiosConfiguration.AllConfigurations(
                "AircraftAliases.json",
                logger,
                dcsBiosConfigurationPath
            );
        }
        catch (JsonException e)
        {
            logger.LogError(e, "Exception occurred while reading dcs-bios configuration");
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
