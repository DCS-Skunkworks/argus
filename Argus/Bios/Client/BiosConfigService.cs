using System;
using System.Threading.Tasks;
using Argus.Options.Bios;
using DcsBios.Communicator.Configuration;
using Microsoft.Extensions.Logging;
using ReloadConfigurationResult = Argus.Core.Result<
    Argus.Bios.Client.ReloadConfigurationStatus,
    Argus.Bios.Client.BiosConfiguration
>;

namespace Argus.Bios.Client;

public class BiosConfigService(
    IBiosOptionsService optionsService,
    ILogger<AircraftBiosConfiguration> logger
) : IBiosConfigService
{
    public bool ConfigLoaded => _biosConfiguration is not null;

    private BiosConfiguration? _biosConfiguration;

    public BiosConfiguration? GetCachedConfig()
    {
        return _biosConfiguration;
    }

    public async Task<ReloadConfigurationResult> ReloadConfiguration()
    {
        var configPath = optionsService.BiosOptions.DcsBiosConfigurationPath;

        if (configPath is null)
        {
            return ReloadConfigurationResult.Fail(
                ReloadConfigurationStatus.DcsBiosConfigurationPathNotConfigured
            );
        }

        IAircraftBiosConfiguration[] configurations;

        try
        {
            configurations = await AircraftBiosConfiguration.AllConfigurations(
                "AircraftAliases.json",
                logger,
                configPath
            );
        }
        catch (Exception e)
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
