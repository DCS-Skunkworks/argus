using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using HidSharp;
using Microsoft.Extensions.Logging;
using Services.Hardware.Devices;

namespace Services.Hardware;

/// <inheritdoc/>
public class HidService : IHidService
{
    /// <inheritdoc/>
    public IHidDeviceFactory DeviceFactory { get; }

    /// <inheritdoc/>
    public event EventHandler<HidDeviceConnectedEventArgs>? OnHidDeviceConnected;

    /// <inheritdoc/>
    public event EventHandler<HidDeviceDisconnectedEventArgs>? OnHidDeviceDisconnected;

    private readonly Dictionary<HidDiscriminator, HidDevice> _devices = [];
    private readonly ILogger<HidService> _log;

    /// <summary>
    /// Constructs a new HID service.
    /// </summary>
    /// <param name="loggerFactory"></param>
    public HidService(ILoggerFactory loggerFactory)
    {
        _log = loggerFactory.CreateLogger<HidService>();
        DeviceFactory = new HidDeviceFactory(this, loggerFactory);
    }

    /// <inheritdoc/>
    public void Monitor()
    {
        _devices.Clear();
        DeviceList.Local.Changed += OnDeviceListChanged;
        DeviceList.Local.RaiseChanged();
    }

    internal bool TryGetConnectedDevice(
        in HidDiscriminator discriminator,
        [NotNullWhen(true)] out HidDevice? device
    )
    {
        return _devices.TryGetValue(discriminator, out device);
    }

    /// <inheritdoc/>
    public List<HidDiscriminator> Devices(
        ushort? vendorId = null,
        ushort? productId = null,
        string? serialNumber = null
    )
    {
        return
        [
            .. DeviceList
                .Local.GetHidDevices(vendorId, productId, serialNumber: serialNumber)
                .Where(d => d.GetMaxFeatureReportLength() > 0)
                .Select(d => d.Discriminator()),
        ];
    }

    private void OnDeviceListChanged(object? sender, DeviceListChangedEventArgs e)
    {
        HashSet<HidDiscriminator> currentDevices = [];

        foreach (
            var device in DeviceList
                .Local.GetHidDevices()
                .Where(d => d.GetMaxFeatureReportLength() > 0)
        )
        {
            var discriminator = device.Discriminator();
            currentDevices.Add(discriminator);

            if (!_devices.ContainsKey(discriminator))
            {
                _log.LogInformation(
                    "Detected new device {DevicePid:x4} [{Name}]",
                    discriminator.ProductId,
                    discriminator.Name
                );

                _devices[discriminator] = device;

                OnHidDeviceConnected?.Invoke(this, new HidDeviceConnectedEventArgs(discriminator));
            }
        }

        var toRemove = _devices.Keys.Except(currentDevices);

        foreach (var discriminator in toRemove)
        {
            _log.LogInformation(
                "Device removed {DevicePid:x4} [{Name}]",
                discriminator.ProductId,
                discriminator.Name
            );

            _devices.Remove(discriminator);

            OnHidDeviceDisconnected?.Invoke(
                this,
                new HidDeviceDisconnectedEventArgs(discriminator)
            );
        }
    }
}

internal static class HidDeviceExtensions
{
    internal static HidDiscriminator Discriminator(this HidDevice device)
    {
        return new HidDiscriminator(
            (ushort)device.VendorID,
            (ushort)device.ProductID,
            TryGetProperty(device.GetFriendlyName),
            TryGetProperty(device.GetSerialNumber)
        );
    }

    private static string? TryGetProperty(Func<string> func)
    {
        try
        {
            return func();
        }
        catch
        {
            return null;
        }
    }
}
