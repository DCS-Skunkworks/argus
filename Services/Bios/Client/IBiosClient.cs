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
    event BiosDataReceived<string>? OnStringReceive;

    /// <summary>
    /// Triggered when integer data is received from DCS-BIOS.
    /// </summary>
    event BiosDataReceived<int>? OnIntegerReceive;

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
    /// Delegate event containing DCS-BIOS data
    /// </summary>
    /// <typeparam name="T">The type of the data received from DCS-BIOS</typeparam>
    delegate void BiosDataReceived<T>(in BiosPacket<T> packet);
}
