using System;
using System.IO;
using HidSharp;

namespace Services.Hardware.Devices;

internal abstract class HidSharpDevice : IHidDevice
{
    private readonly HidStream _stream;

    internal HidSharpDevice(HidStream stream)
    {
        _stream = stream;
        stream.Closed += OnConnectionPrematurelyClosed;
    }

    public void CloseConnection()
    {
        _stream.Closed -= OnConnectionPrematurelyClosed; // don't fire disconnected when a user manually closes the stream
        _stream.Close();
    }

    /// <exception cref="ObjectDisposedException">The device has been disposed</exception>
    /// <exception cref="TimeoutException">A timeout has occurred connecting to the device</exception>
    /// <exception cref="IOException">An IO error has occurred</exception>
    protected void SetFeature(in byte[] buffer)
    {
        _stream.SetFeature(buffer);
    }

    public event EventHandler? OnConnectionPrematurelyClosed;

    public void Dispose()
    {
        CloseConnection();
        _stream.Dispose();
        GC.SuppressFinalize(this);
    }
}
