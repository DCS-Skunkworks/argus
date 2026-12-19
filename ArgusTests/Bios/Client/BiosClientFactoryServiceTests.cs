using Argus.Bios.Client;
using Argus.Options.Bios;
using DcsBios.Communicator.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace ArgusTests.Bios.Client;

public class BiosClientFactoryServiceTests
{
    #region ReloadConfiguration

    [Fact]
    public void Create_Success()
    {
        var server = new Server
        {
            IpAddress = "239.255.50.10",
            SendPort = 7778,
            ReceivePort = 5010,
            Type = Server.ServerType.Udp,
        };

        var factory = new BiosClientFactoryService(NullLoggerFactory.Instance);

        var (status, data) = factory.Create(server, Configurations());

        Assert.Equal(CreateStatus.Success, status);
        Assert.NotNull(data);
    }

    [Fact]
    public void Create_Fail_InvalidIpAddress()
    {
        var server = new Server
        {
            IpAddress = "foo",
            SendPort = 7778,
            ReceivePort = 5010,
            Type = Server.ServerType.Udp,
        };

        var factory = new BiosClientFactoryService(NullLoggerFactory.Instance);

        var (status, data) = factory.Create(server, Configurations());

        Assert.Equal(CreateStatus.InvalidIpAddress, status);
        Assert.Null(data);
    }

    [Fact]
    public void Create_Fail_InvalidSendPort()
    {
        var server = new Server
        {
            IpAddress = "239.255.50.10",
            SendPort = 99999,
            ReceivePort = 5010,
            Type = Server.ServerType.Udp,
        };

        var factory = new BiosClientFactoryService(NullLoggerFactory.Instance);

        var (status, data) = factory.Create(server, Configurations());

        Assert.Equal(CreateStatus.InvalidSendPort, status);
        Assert.Null(data);
    }

    [Fact]
    public void Create_Fail_InvalidReceivePort()
    {
        var server = new Server
        {
            IpAddress = "239.255.50.10",
            SendPort = 7778,
            ReceivePort = 99999,
            Type = Server.ServerType.Udp,
        };

        var factory = new BiosClientFactoryService(NullLoggerFactory.Instance);

        var (status, data) = factory.Create(server, Configurations());

        Assert.Equal(CreateStatus.InvalidReceivePort, status);
        Assert.Null(data);
    }

    #endregion

    private static IAircraftBiosConfiguration[] Configurations()
    {
        return
        [
            new FakeAircraftBiosConfiguration("CommonData", ["", "A-10C"])
            {
                ["Altitude"] = new BiosCategory
                {
                    ["ALT_MSL_FT"] = new BiosControl(
                        "Altitude",
                        "metadata",
                        "ALT_MSL_FT",
                        "Altitude MSL (ft)",
                        [],
                        [
                            new OutputInteger
                            {
                                Address = 1076,
                                Mask = 65535,
                                MaxValue = 65535,
                                ShiftBy = 0,
                                Suffix = "",
                                Type = "integer",
                            },
                        ],
                        null,
                        null,
                        null
                    ),
                },
            },
            new FakeAircraftBiosConfiguration("A-10C", ["A-10C"])
            {
                ["AAP"] = new BiosCategory
                {
                    ["AAP_CDUPWR"] = new BiosControl(
                        "AAP",
                        "selector",
                        "AAP_CDUPWR",
                        "CDU Power",
                        [
                            new InputFixedStep(),
                            new InputSetState { MaxValue = 1 },
                            new InputAction(),
                        ],
                        [
                            new OutputInteger
                            {
                                Address = 4346,
                                Mask = 16384,
                                MaxValue = 1,
                                ShiftBy = 14,
                                Suffix = "",
                                Type = "integer",
                            },
                        ],
                        null,
                        null,
                        null
                    ),
                },
            },
        ];
    }
}

internal class FakeAircraftBiosConfiguration(string aircraftName, HashSet<string> aliases)
    : Dictionary<string, BiosCategory>,
        IAircraftBiosConfiguration
{
    public string AircraftName { get; } = aircraftName;
    public HashSet<string> Aliases { get; } = aliases;
}
