using System;
using HidSharp;
using Microsoft.Extensions.Logging;

namespace Services.Hardware.Devices;

internal abstract class HidSharpDevice : IHidDevice
{
    private readonly HidStream _stream;
    private readonly ILogger _log;

    internal HidSharpDevice(HidStream stream, ILogger log)
    {
        _stream = stream;
        _log = log;
        stream.Closed += OnConnectionPrematurelyClosed;
    }

    public void CloseConnection()
    {
        _stream.Closed -= OnConnectionPrematurelyClosed; // don't fire disconnected when a user manually closes the stream
        _stream.Close();
    }

    protected SetFeatureStatus SetFeature(in byte[] buffer)
    {
        try
        {
            _stream.SetFeature(buffer);
        }
        catch (ObjectDisposedException e)
        {
            _log.LogWarning(e, "device connection closed, unable to set feature");
            return SetFeatureStatus.DeviceClosed;
        }
        catch (Exception e) // ioexception, timeoutexception
        {
            _log.LogError(e, "unknown error occurred attempting to set feature");
            return SetFeatureStatus.UnknownError;
        }

        return SetFeatureStatus.Success;
    }

    public event EventHandler? OnConnectionPrematurelyClosed;

    public void Dispose()
    {
        CloseConnection();
        _stream.Dispose();
        GC.SuppressFinalize(this);
    }

    internal enum SetFeatureStatus
    {
        Success,
        DeviceClosed,
        UnknownError,
    }
}
