using System;
using System.Threading.Tasks;
using DcsBios.Communicator;

namespace Services.Bios.Client;

/// <summary>
/// A network client for communicating with DCS-BIOS.
/// </summary>
public interface IBiosClient
{
    /// <summary>
    /// Triggered when string data is received from DCS-BIOS.
    /// </summary>
    event EventHandler<BiosPacket<string>>? OnStringReceive;

    /// <summary>
    /// Triggered when integer data is received from DCS-BIOS.
    /// </summary>
    event EventHandler<BiosPacket<int>>? OnIntegerReceive;

    /// <summary>
    /// Triggered when data is received from DCS-BIOS.
    /// </summary>
    event EventHandler OnDcsBiosConnected;

    /// <summary>
    /// Triggered when no data has been received from DCS-BIOS recently (but no close event has been received either).
    /// </summary>
    event EventHandler? OnDcsBiosNoRecentData;

    /// <summary>
    /// Triggered when data has not been received from DCS-BIOS for a set amount of time.
    /// </summary>
    event EventHandler OnDcsBiosConnectionLost;

    /// <summary>
    /// Triggered when a close event has been received from DCS-BIOS.
    /// </summary>
    event EventHandler OnDcsBiosDisconnected;

    /// <summary>
    /// Triggered when the active aircraft is changed.
    /// </summary>
    event EventHandler<AircraftChangedEventArgs> OnAircraftChanged;

    /// <summary>
    /// Whether the client is currently receiving data from DCS-BIOS.
    /// </summary>
    ConnectionState State { get; }

    /// <summary>
    /// The current aircraft name, if any.
    /// </summary>
    string? AircraftName { get; }

    /// <summary>
    /// Starts the client, opening a connection with DCS-BIOS.
    /// </summary>
    Task Start();

    /// <summary>
    /// Stops the client, closing the connection with DCS-BIOS.
    /// </summary>
    Task Stop();

    /// <summary>
    /// Sends data to DCS-BIOS
    /// </summary>
    /// <param name="id">The control id</param>
    /// <param name="data">The data to send</param>
    Task Send(string id, string data);

    /// <summary>
    /// The connection state.
    /// </summary>
    enum ConnectionState
    {
        /// <summary>
        /// The client is actively receiving data from the server.
        /// </summary>
        Connected,

        /// <summary>
        /// The client has not recently received data from the server, but has not received a disconnect event either.
        /// </summary>
        AwaitingData,

        /// <summary>
        /// The client has not received data for a predetermined period of time.
        /// </summary>
        ConnectionLost,

        /// <summary>
        /// The client has received a disconnect event from the server.
        /// </summary>
        Disconnected,
    }

    /// <summary>
    /// EventArgs used on aircraft changed events.
    /// </summary>
    /// <param name="aircraftName">The name of the new aircraft</param>
    public class AircraftChangedEventArgs(string aircraftName) : EventArgs
    {
        /// <summary>
        /// The name of the new aircraft.
        /// </summary>
        public string AircraftName { get; } = aircraftName;
    }
}
