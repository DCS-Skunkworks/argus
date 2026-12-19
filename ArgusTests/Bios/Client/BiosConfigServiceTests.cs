using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using Argus.Bios.Client;
using Argus.Options;
using DcsBios.Communicator.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArgusTests.Bios.Client;

public class BiosConfigServiceTests
{
    #region ReloadConfiguration

    [Fact]
    public async Task ReloadConfiguration_Success()
    {
        var fs = new MockFileSystem();
        var os = await NewOptionsService(fs);
        await os.Save(o =>
            o.Bios.DcsPath = Path.Combine(
                Environment.CurrentDirectory,
                "Bios/Client/Resources/ReloadConfiguration_Success"
            )
        );

        var reader = new BiosConfigService(os, NullLogger<AircraftBiosConfiguration>.Instance);

        var (status, data) = await reader.ReloadConfiguration();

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
    }

    [Fact]
    public async Task ReloadConfiguration_Success_InvalidConfigsSkipped()
    {
        var fs = new MockFileSystem();
        var os = await NewOptionsService(fs);
        await os.Save(o =>
            o.Bios.DcsPath = Path.Combine(
                Environment.CurrentDirectory,
                "Bios/Client/Resources/ReloadConfiguration_Success_InvalidConfigsSkipped"
            )
        );

        var reader = new BiosConfigService(os, NullLogger<AircraftBiosConfiguration>.Instance);

        var (status, data) = await reader.ReloadConfiguration();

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
    }

    [Fact]
    public async Task ReloadConfiguration_Fail_DcsBiosConfigurationPathNotConfigured()
    {
        var fs = new MockFileSystem();
        var os = await NewOptionsService(fs);
        await os.Save(o => o.Bios.DcsPath = null);

        var reader = new BiosConfigService(os, NullLogger<AircraftBiosConfiguration>.Instance);

        var (status, data) = await reader.ReloadConfiguration();

        Assert.Equal(ReloadConfigurationStatus.DcsBiosConfigurationPathNotConfigured, status);
    }

    [Fact]
    public async Task ReloadConfiguration_Fail_AircraftAliasesNotFound()
    {
        var fs = new MockFileSystem();
        var os = await NewOptionsService(fs);
        await os.Save(o =>
            o.Bios.DcsPath = Path.Combine(
                Environment.CurrentDirectory,
                "Bios/Client/Resources/ReloadConfiguration_Fail_AircraftAliasesNotFound" // there is no aircraftaliases.json file here
            )
        );

        var reader = new BiosConfigService(os, NullLogger<AircraftBiosConfiguration>.Instance);

        var (status, data) = await reader.ReloadConfiguration();

        Assert.Equal(ReloadConfigurationStatus.AircraftAliasesNotFound, status);
    }

    [Fact]
    public async Task ReloadConfiguration_Fail_AircraftAliasesFormatInvalid()
    {
        var fs = new MockFileSystem();
        var os = await NewOptionsService(fs);
        await os.Save(o =>
            o.Bios.DcsPath = Path.Combine(
                Environment.CurrentDirectory,
                "Bios/Client/Resources/ReloadConfiguration_Fail_AircraftAliasesFormatInvalid"
            )
        );

        var reader = new BiosConfigService(os, NullLogger<AircraftBiosConfiguration>.Instance);

        var (status, data) = await reader.ReloadConfiguration();

        Assert.Equal(ReloadConfigurationStatus.Exception, status);
    }

    [Fact]
    public async Task ReloadConfiguration_Fail_ModulesNotFound()
    {
        var fs = new MockFileSystem();
        var os = await NewOptionsService(fs);
        await os.Save(o =>
            o.Bios.DcsPath = Path.Combine(Environment.CurrentDirectory, "Bios/Client/Resources/") // no modules here
        );

        var reader = new BiosConfigService(os, NullLogger<AircraftBiosConfiguration>.Instance);

        var (status, data) = await reader.ReloadConfiguration();

        Assert.Equal(ReloadConfigurationStatus.ModulesNotFound, status);
    }

    #endregion

    #region GetCachedConfig

    [Fact]
    public async Task GetCachedConfig_Success()
    {
        var fs = new MockFileSystem();
        var os = await NewOptionsService(fs);
        await os.Save(o =>
            o.Bios.DcsPath = Path.Combine(
                Environment.CurrentDirectory,
                "Bios/Client/Resources/ReloadConfiguration_Success" // reuse success config directory
            )
        );

        var reader = new BiosConfigService(os, NullLogger<AircraftBiosConfiguration>.Instance);

        Assert.False(reader.ConfigLoaded);
        Assert.Null(reader.GetCachedConfig());

        await reader.ReloadConfiguration();

        Assert.True(reader.ConfigLoaded);
        Assert.NotNull(reader.GetCachedConfig());
    }

    #endregion

    private static async Task<OptionsService> NewOptionsService(IFileSystem? fs = null)
    {
        fs ??= new MockFileSystem();
        var os = new OptionsService(fs, "dir");
        await os.Load();
        return os;
    }
}
