using System;
using System.Collections.Generic;
using System.Net;
using DcsBios.Communicator.Configuration;

namespace Services.Bios.Client;

/// <summary>
/// A DCS-BIOS server configuration.
/// </summary>
/// <param name="Type">The server type</param>
/// <param name="IpAddress">The server IP address</param>
/// <param name="SendPort">The port to use when sending from the application to the server</param>
/// <param name="ReceivePort">The port to use when receiving from the server</param>
public record Server(
    Server.ServerType Type,
    IPAddress IpAddress,
    ushort SendPort,
    ushort ReceivePort
)
{
    /// <summary>
    /// The server connection type.
    /// </summary>
    public enum ServerType
    {
        /// <summary>
        /// A UDP connection.
        /// </summary>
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
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the server type is unsupported</exception>
    Core.Result<CreateStatus, IBiosClient> Create(
        in Server server,
        in IEnumerable<IAircraftBiosConfiguration> configurations
    );
}

/// <summary>
/// The client creation result.
/// </summary>
public enum CreateStatus
{
    /// <summary>
    /// The client was created successfully.
    /// </summary>
    Success,
}
