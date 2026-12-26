using System.Collections.Generic;
using System.Net;
using DcsBios.Communicator.Configuration;

namespace Services.Bios.Client;

public record Server(
    Server.ServerType Type,
    IPAddress IpAddress,
    ushort SendPort,
    ushort ReceivePort
)
{
    public enum ServerType
    {
        Udp,
    }
};

/// <summary>
/// A factory service for constructing <see cref="IBiosClient"/>s.
/// </summary>
public interface IBiosClientFactoryService
{
    /// <summary>
    /// Creates a new DCS-BIOS client.
    /// </summary>
    /// <param name="server">The server configuration to use</param>
    /// <param name="configurations">The DCS-BIOS aircraft configurations</param>
    Core.Result<CreateStatus, IBiosClient> Create(
        in Server server,
        in IEnumerable<IAircraftBiosConfiguration> configurations
    );
}

public enum CreateStatus
{
    /// <summary>
    /// The client was created successfully.
    /// </summary>
    Success,
}
