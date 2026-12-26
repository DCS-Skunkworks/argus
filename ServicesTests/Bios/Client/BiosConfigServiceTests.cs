using DcsBios.Communicator.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Services.Bios.Client;

namespace ArgusTests.Bios.Client;

public class BiosConfigServiceTests
{
    #region ReloadConfiguration

    [Fact]
    public async Task ReloadConfiguration_Success()
    {
        var configPath = Path.Combine(
            Environment.CurrentDirectory,
            "Bios/Client/Resources/ReloadConfiguration_Success"
        );

        var reader = new BiosConfigService(NullLoggerFactory.Instance);

        var (status, data) = await reader.ReloadConfiguration(configPath);

        Assert.Equal(ReloadConfigurationStatus.Success, status);
        Assert.NotNull(data);
        // collection order can vary
        Assert.Equal(new List<string> { "A-10C", "CommonData" }.Order(), data.GetModules().Order());
        Assert.Equal(
            "ALT_MSL_FT",
            data.Configurations.Single(m => m.AircraftName == "CommonData")["Altitude"][
                "ALT_MSL_FT"
            ].Identifier
        );
        Assert.Equal(
            "AAP_CDUPWR",
            data.Configurations.Single(m => m.AircraftName == "A-10C")["AAP"][
                "AAP_CDUPWR"
            ].Identifier
        );

        Assert.True(data.TryGetExportedModules("A-10C", out var exportedModules));
        Assert.Equal(new List<string> { "A-10C", "CommonData" }.Order(), exportedModules.Order());
    }

    [Fact]
    public async Task ReloadConfiguration_Success_InvalidConfigsSkipped()
    {
        var configPath = Path.Combine(
            Environment.CurrentDirectory,
            "Bios/Client/Resources/ReloadConfiguration_Success_InvalidConfigsSkipped"
        );

        var reader = new BiosConfigService(NullLoggerFactory.Instance);

        var (status, data) = await reader.ReloadConfiguration(configPath);

        // commondata is invalid

        Assert.Equal(ReloadConfigurationStatus.Success, status);
        Assert.NotNull(data);
        Assert.Equal(["A-10C"], data.GetModules());
        Assert.Equal(
            "AAP_CDUPWR",
            data.Configurations.Single(m => m.AircraftName == "A-10C")["AAP"][
                "AAP_CDUPWR"
            ].Identifier
        );

        Assert.True(data.TryGetExportedModules("A-10C", out var exportedModules));
        Assert.Equal(["A-10C"], exportedModules);
    }

    [Fact]
    public async Task ReloadConfiguration_Fail_AircraftAliasesNotFound()
    {
        var configPath = Path.Combine(
            Environment.CurrentDirectory,
            "Bios/Client/Resources/ReloadConfiguration_Fail_AircraftAliasesNotFound" // there is no aircraftaliases.json file here
        );

        var reader = new BiosConfigService(NullLoggerFactory.Instance);

        var (status, data) = await reader.ReloadConfiguration(configPath);

        Assert.Equal(ReloadConfigurationStatus.AircraftAliasesNotFound, status);
    }

    [Fact]
    public async Task ReloadConfiguration_Fail_AircraftAliasesFormatInvalid()
    {
        var configPath = Path.Combine(
            Environment.CurrentDirectory,
            "Bios/Client/Resources/ReloadConfiguration_Fail_AircraftAliasesFormatInvalid"
        );

        var reader = new BiosConfigService(NullLoggerFactory.Instance);

        var (status, data) = await reader.ReloadConfiguration(configPath);

        Assert.Equal(ReloadConfigurationStatus.ModulesNotFound, status);
    }

    [Fact]
    public async Task ReloadConfiguration_Fail_ModulesNotFound()
    {
        var configPath = Path.Combine(
            Environment.CurrentDirectory,
            "Bios/Client/Resources/ReloadConfiguration_Fail_ModulesNotFound"
        ); // no modules here

        var reader = new BiosConfigService(NullLoggerFactory.Instance);

        var (status, data) = await reader.ReloadConfiguration(configPath);

        Assert.Equal(ReloadConfigurationStatus.ModulesNotFound, status);
    }

    #endregion

    #region GetCachedConfig

    [Fact]
    public async Task GetCachedConfig_Success()
    {
        var configPath = Path.Combine(
            Environment.CurrentDirectory,
            "Bios/Client/Resources/ReloadConfiguration_Success" // reuse success config directory
        );

        var reader = new BiosConfigService(NullLoggerFactory.Instance);

        Assert.False(reader.ConfigLoaded);
        Assert.Null(reader.GetCachedConfig());

        await reader.ReloadConfiguration(configPath);

        Assert.True(reader.ConfigLoaded);
        Assert.NotNull(reader.GetCachedConfig());
    }

    #endregion
}
