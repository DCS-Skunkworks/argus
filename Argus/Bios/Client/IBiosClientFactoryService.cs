using Argus.Options.Bios;
using DcsBios.Communicator.Configuration;

namespace Argus.Bios.Client;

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
        in IAircraftBiosConfiguration[] configurations
    );
}

public enum CreateStatus
{
    /// <summary>
    /// The client was created successfully.
    /// </summary>
    Success,

    /// <summary>
    /// The provided IP address was invalid.
    /// </summary>
    InvalidIpAddress,

    /// <summary>
    /// The provided send port was invalid.
    /// </summary>
    InvalidSendPort,

    /// <summary>
    /// The provided receive port was invalid.
    /// </summary>
    InvalidReceivePort,
}
