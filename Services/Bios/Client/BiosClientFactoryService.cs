using System;
using System.Threading;
using System.Threading.Tasks;
using DcsBios.Communicator;
using DcsBios.Communicator.Configuration;
using Microsoft.Extensions.Logging;
using CreateResult = Services.Core.Result<
    Services.Bios.Client.CreateStatus,
    Services.Bios.Client.IBiosClient
>;

namespace Services.Bios.Client;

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
        var client = new BiosUdpClient(
            configuration.IpAddress,
            configuration.SendPort,
            configuration.ReceivePort,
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

    private class PassthroughTranslator : IBiosTranslator
    {
        public event EventHandler<BiosPacket<string>>? OnStringReceive;
        public event EventHandler<BiosPacket<int>>? OnIntegerReceive;

        public void HandleStringData(in BiosPacket<string> data)
        {
            OnStringReceive?.Invoke(this, data);
        }

        public void HandleIntegerData(in BiosPacket<int> data)
        {
            OnIntegerReceive?.Invoke(this, data);
        }
    }

    private class BiosClient(DcsBios.Communicator.IBiosClient client, BiosListener listener)
        : IBiosClient,
            IDisposable
    {
        public event EventHandler<BiosPacket<string>>? OnStringReceive;
        public event EventHandler<BiosPacket<int>>? OnIntegerReceive;
        public event EventHandler? OnDcsBiosConnected;
        public event EventHandler? OnDcsBiosDisconnected;

        public bool Connected { get; private set; }

        private CancellationTokenSource? _disconnectDebounceCts;
        private readonly TimeSpan _disconnectWindow = TimeSpan.FromMilliseconds(5000);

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

        public void ReceiveStringData(object? sender, BiosPacket<string> data) =>
            OnStringReceive?.Invoke(sender, data);

        public void ReceiveIntegerData(object? sender, BiosPacket<int> data)
        {
            if (data.Identifier == "_UPDATE_COUNTER")
            {
                DebounceDataReceived();
            }
            OnIntegerReceive?.Invoke(sender, data);
        }

        private void DebounceDataReceived()
        {
            if (!Connected)
            {
                Connected = true;
                OnDcsBiosConnected?.Invoke(this, EventArgs.Empty);
            }

            // debounce disconnect calls, so that we only trigger disconnect when no event has been received
            _disconnectDebounceCts?.Cancel();
            _disconnectDebounceCts = new CancellationTokenSource();
            Task.Delay(_disconnectWindow, _disconnectDebounceCts.Token)
                .ContinueWith(
                    t =>
                    {
                        if (t.IsCompletedSuccessfully)
                        {
                            Connected = false;
                            OnDcsBiosDisconnected?.Invoke(this, EventArgs.Empty);
                        }
                    },
                    TaskScheduler.Default
                );
        }
    }
}
