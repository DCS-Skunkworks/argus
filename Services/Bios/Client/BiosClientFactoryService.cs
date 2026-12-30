using System;
using System.Collections.Generic;
using DcsBios.Communicator;
using DcsBios.Communicator.Configuration;
using Microsoft.Extensions.Logging;
using CreateResult = Services.Core.Result<
    Services.Bios.Client.CreateStatus,
    Services.Bios.Client.IBiosClient
>;

namespace Services.Bios.Client;

/// <inheritdoc/>
public class BiosClientFactoryService(ILoggerFactory loggerFactory) : IBiosClientFactoryService
{
    /// <inheritdoc/>
    public CreateResult Create(
        in Server server,
        in IEnumerable<IAircraftBiosConfiguration> configurations
    )
    {
        return server.Type switch
        {
            Server.ServerType.Udp => MakeUdpClient(server, configurations),
            _ => throw new ArgumentOutOfRangeException(
                nameof(server),
                $"{nameof(Server.ServerType)} not supported"
            ),
        };
    }

    private CreateResult MakeUdpClient(
        in Server configuration,
        in IEnumerable<IAircraftBiosConfiguration> configs
    )
    {
        var client = new BiosUdpClient(
            configuration.IpAddress,
            configuration.SendPort,
            configuration.ReceivePort,
            loggerFactory.CreateLogger<BiosUdpClient>()
        );

        var listener = new BiosListener(client, loggerFactory);

        foreach (var config in configs)
        {
            listener.RegisterConfiguration(config);
        }

        var udpClient = new BiosClient(client, listener, loggerFactory.CreateLogger<BiosClient>());

        listener.OnStringDataReceived += udpClient.ReceiveStringData;
        listener.OnIntDataReceived += udpClient.ReceiveIntegerData;
        listener.OnFrameSyncReceived += udpClient.ReceiveFrameSyncEvent;
        listener.OnAircraftChanged += udpClient.ReceiveAircraftChangedEvent;
        listener.OnMissionEnd += udpClient.ReceiveMissionEndEvent;

        return CreateResult.Success(udpClient);
    }
}
