using System;
using System.Threading;
using System.Threading.Tasks;
using DcsBios.Communicator;
using Microsoft.Extensions.Logging;

namespace Services.Bios.Client;

internal class BiosClient(
    DcsBios.Communicator.IBiosClient client,
    BiosListener listener,
    ILogger<BiosClient> log
) : IBiosClient, IDisposable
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

        try
        {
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
        catch (TaskCanceledException e)
        {
            log.LogWarning(e, "debounce task canceled");
        }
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
        CancelDebounceToken();
        OnDcsBiosDisconnected?.Invoke(this, EventArgs.Empty);
    }

    private void CancelDebounceToken()
    {
        try
        {
            _statusDebounceCts?.Cancel();
        }
        catch (Exception e)
        {
            log.LogWarning(e, "error while canceling debounce token");
        }
    }

    /// <exception cref="TaskCanceledException"></exception>
    private void DebounceBiosStatusEvents(in TimeSpan window, Action onSuccess)
    {
        // debounce status calls, so that we only trigger status change events when no event has been received
        CancelDebounceToken();
        _statusDebounceCts = new CancellationTokenSource();

        try
        {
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
        catch (Exception e)
        {
            // swallow, doesn't matter
            log.LogWarning(e, "exception while debouncing bios status event");
        }
    }
}
