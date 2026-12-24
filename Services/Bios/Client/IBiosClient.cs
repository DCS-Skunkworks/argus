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
    /// Triggered when data is no longer being received from DCS-BIOS.
    /// </summary>
    event EventHandler OnDcsBiosDisconnected;

    /// <summary>
    /// Whether the client is currently receiving data from DCS-BIOS.
    /// </summary>
    bool Connected { get; }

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
}
