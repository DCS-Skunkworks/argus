using System;
using System.Net;
using System.Threading.Tasks;
using Argus.Options.Bios;
using DcsBios.Communicator;
using DcsBios.Communicator.Configuration;
using Microsoft.Extensions.Logging;
using CreateResult = Argus.Core.Result<
    Argus.Bios.Client.CreateStatus,
    Argus.Bios.Client.IBiosClient
>;

namespace Argus.Bios.Client;

public class BiosClientFactoryService(ILoggerFactory loggerFactory) : IBiosClientFactoryService
{
    public CreateResult Create(in Server server, in IAircraftBiosConfiguration[] configurations)
    {
        return server.Type switch
        {
            Server.ServerType.Udp => MakeUdpClient(server, configurations),
            _ => throw new ArgumentOutOfRangeException(),
        };
    }

    private CreateResult MakeUdpClient(
        in Server configuration,
        in IAircraftBiosConfiguration[] configs
    )
    {
        if (!IPAddress.TryParse(configuration.IpAddress, out var ip))
        {
            return CreateResult.Fail(CreateStatus.InvalidIpAddress);
        }

        if (!ValidatePort(configuration.SendPort, out var sendPort))
        {
            return CreateResult.Fail(CreateStatus.InvalidSendPort);
        }

        if (!ValidatePort(configuration.ReceivePort, out var receivePort))
        {
            return CreateResult.Fail(CreateStatus.InvalidReceivePort);
        }

        var client = new BiosUdpClient(
            ip,
            sendPort,
            receivePort,
            loggerFactory.CreateLogger<BiosUdpClient>()
        );

        var translator = new PassthroughTranslator();

        var listener = new BiosListener(
            client,
            translator,
            loggerFactory.CreateLogger<BiosListener>()
        );

        foreach (var config in configs)
        {
            listener.RegisterConfiguration(config);
        }

        var udpClient = new BiosClient(client, listener);

        translator.OnStringReceive += udpClient.ReceiveStringData;
        translator.OnIntegerReceive += udpClient.ReceiveIntegerData;

        return CreateResult.Success(udpClient);
    }

    private static bool ValidatePort(in int port, out int safePort)
    {
        safePort = port;

        return port is > 0 and < 65536;
    }

    private class PassthroughTranslator : IBiosTranslator
    {
        public event IBiosClient.BiosDataReceived<string>? OnStringReceive;
        public event IBiosClient.BiosDataReceived<int>? OnIntegerReceive;

        public void HandleStringData(in BiosPacket<string> data)
        {
            OnStringReceive?.Invoke(data);
        }

        public void HandleIntegerData(in BiosPacket<int> data)
        {
            OnIntegerReceive?.Invoke(data);
        }
    }

    private class BiosClient(DcsBios.Communicator.IBiosClient client, BiosListener listener)
        : IBiosClient,
            IDisposable
    {
        public event IBiosClient.BiosDataReceived<string>? OnStringReceive;
        public event IBiosClient.BiosDataReceived<int>? OnIntegerReceive;

        public Task Start()
        {
            client.OpenConnection();
            listener.Start();
            return Task.CompletedTask;
        }

        public Task Stop()
        {
            listener.Stop();
            client.Close();
            return Task.CompletedTask;
        }

        public Task Send(string id, string data)
        {
            return client.Send(id, data);
        }

        public void Dispose()
        {
            GC.SuppressFinalize(this);
            listener.Dispose();
        }

        public void ReceiveStringData(in BiosPacket<string> data) => OnStringReceive?.Invoke(data);

        public void ReceiveIntegerData(in BiosPacket<int> data) => OnIntegerReceive?.Invoke(data);
    }
}
