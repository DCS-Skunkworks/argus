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

        var listener = new BiosListener(client, loggerFactory);

        foreach (var config in configs)
        {
            listener.RegisterConfiguration(config);
        }

        var udpClient = new BiosClient(client, listener);

        listener.OnStringDataReceived += udpClient.ReceiveStringData;
        listener.OnIntDataReceived += udpClient.ReceiveIntegerData;
        listener.OnFrameSyncReceived += udpClient.ReceiveFrameSyncEvent;
        listener.OnAircraftChanged += udpClient.ReceiveAircraftChangedEvent;
        listener.OnMissionEnd += udpClient.ReceiveMissionEndEvent;

        return CreateResult.Success(udpClient);
    }

    private class BiosClient(DcsBios.Communicator.IBiosClient client, BiosListener listener)
        : IBiosClient,
            IDisposable
    {
        public event EventHandler<BiosPacket<string>>? OnStringReceive;
        public event EventHandler<BiosPacket<int>>? OnIntegerReceive;
        public event EventHandler? OnDcsBiosConnected;
        public event EventHandler? OnDcsBiosNoRecentData;
        public event EventHandler? OnDcsBiosConnectionLost;
        public event EventHandler? OnDcsBiosDisconnected;
        public event EventHandler<IBiosClient.AircraftChangedEventArgs>? OnAircraftChanged;

        public IBiosClient.ConnectionState State { get; private set; } =
            IBiosClient.ConnectionState.Disconnected;

        public string? AircraftName { get; private set; }

        private CancellationTokenSource? _statusDebounceCts;
        private readonly TimeSpan _noRecentDataWindow = TimeSpan.FromMilliseconds(100); // we should be getting data at 30hz (every 33ms)
        private readonly TimeSpan _lostConnectionWindow = TimeSpan.FromMinutes(1); // if we haven't gotten anything for a minute, we'll call it lost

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

        public void ReceiveStringData(object? sender, BiosPacket<string> data)
        {
            OnStringReceive?.Invoke(sender, data);
        }

        public void ReceiveIntegerData(object? sender, BiosPacket<int> data)
        {
            OnIntegerReceive?.Invoke(sender, data);
        }

        public void ReceiveFrameSyncEvent(object? sender, EventArgs args)
        {
            if (State is not IBiosClient.ConnectionState.Connected)
            {
                State = IBiosClient.ConnectionState.Connected;
                OnDcsBiosConnected?.Invoke(this, EventArgs.Empty);
            }

            DebounceBiosStatusEvents(_noRecentDataWindow, () =>
            {
                State = IBiosClient.ConnectionState.AwaitingData;
                OnDcsBiosNoRecentData?.Invoke(this, EventArgs.Empty);

                DebounceBiosStatusEvents(_lostConnectionWindow, () =>
                {
                    State = IBiosClient.ConnectionState.ConnectionLost;
                    OnDcsBiosConnectionLost?.Invoke(this, EventArgs.Empty);
                });
            });
        }

        public void ReceiveAircraftChangedEvent(
            object? sender,
            IBiosListener.AircraftChangedEventArgs args
        )
        {
            AircraftName = args.AircraftName;
            OnAircraftChanged?.Invoke(
                this,
                new IBiosClient.AircraftChangedEventArgs(args.AircraftName)
            );
        }

        public void ReceiveMissionEndEvent(object? sender, EventArgs args)
        {
            State = IBiosClient.ConnectionState.Disconnected;
            _statusDebounceCts?.Cancel();
            OnDcsBiosDisconnected?.Invoke(this, EventArgs.Empty);
        }

        private void DebounceBiosStatusEvents(in TimeSpan window, Action onSuccess)
        {
            // debounce status calls, so that we only trigger status change events when no event has been received
            _statusDebounceCts?.Cancel();
            _statusDebounceCts = new CancellationTokenSource();
            Task.Delay(window, _statusDebounceCts.Token)
                .ContinueWith(
                    t =>
                    {
                        if (t.IsCompletedSuccessfully)
                        {
                            onSuccess();
                        }
                    },
                    TaskScheduler.Default
                );
        }
    }
}
