using System;
using HidSharp;
using Microsoft.Extensions.Logging;

namespace Services.Hardware.Devices.Virpil;

internal class VirpilDevice(HidStream stream, ILogger<VirpilDevice> log)
    : HidSharpDevice(stream, log),
        IVirpilDevice
{
    private const byte OpenByte = 0x02;
    private const byte CloseByte = 0xf0;

    public IVirpilDevice.SendCommandStatus SetLed(
        BoardType boardType,
        int ledNumber,
        LedPower red,
        LedPower green,
        LedPower blue
    )
    {
        if (ledNumber is < 1 or > 20)
        {
            return IVirpilDevice.SendCommandStatus.LedNumberOutOfRange;
        }

        var packet = PacketForCommand(boardType, ledNumber, red, green, blue);
        log.LogDebug(
            "Sending {Red}, {Green}, {Blue} to {BoardType} #{LedNumber}",
            red,
            green,
            blue,
            boardType,
            ledNumber
        );

        var result = SetFeature(packet);

        return result switch
        {
            SetFeatureStatus.Success => IVirpilDevice.SendCommandStatus.Success,
            SetFeatureStatus.DeviceClosed => IVirpilDevice.SendCommandStatus.DeviceClosed,
            SetFeatureStatus.UnknownError => IVirpilDevice.SendCommandStatus.UnknownError,
            _ => throw new ArgumentOutOfRangeException(),
        };
    }

    public IVirpilDevice.SetDefaultStatus SetDefault()
    {
        var packet = PacketForSetDefault();
        log.LogDebug("Sending default");

        var result = SetFeature(packet);

        return result switch
        {
            SetFeatureStatus.Success => IVirpilDevice.SetDefaultStatus.Success,
            SetFeatureStatus.DeviceClosed => IVirpilDevice.SetDefaultStatus.DeviceClosed,
            SetFeatureStatus.UnknownError => IVirpilDevice.SetDefaultStatus.UnknownError,
            _ => throw new ArgumentOutOfRangeException(),
        };
    }

    private static byte[] PacketForSetDefault()
    {
        var data = new byte[38];
        data[0] = OpenByte;
        data[1] = 0x64;
        data[37] = CloseByte;

        return data;
    }

    private static byte[] PacketForCommand(
        BoardType boardType,
        int ledNumber,
        LedPower red,
        LedPower green,
        LedPower blue
    )
    {
        var data = new byte[38];
        data[0] = OpenByte;
        data[1] = boardType.Byte();
        data[2] = CommandIdForCommand(boardType, ledNumber);
        data[ledNumber + 4] = ByteForColors(red, green, blue);
        data[37] = CloseByte;

        return data;
    }

    private static byte ByteForColors(LedPower red, LedPower green, LedPower blue)
    {
        byte b = 0b_1000_0000;
        b |= red.Byte();
        b |= (byte)(green.Byte() << 2);
        b |= (byte)(blue.Byte() << 4);
        return b;
    }

    private static byte CommandIdForCommand(BoardType boardType, int ledNumber)
    {
        return boardType switch
        {
            BoardType.AddBoard => (byte)ledNumber,
            BoardType.OnBoard => (byte)(4 + ledNumber),
            BoardType.SlaveBoard => (byte)(24 + ledNumber),
            BoardType.ExtraBoard => (byte)(44 + ledNumber),
            _ => throw new ArgumentOutOfRangeException(nameof(boardType), boardType, null),
        };
    }
}

internal static class EnumExtensions
{
    internal static byte Byte(this BoardType boardType)
    {
        return boardType switch
        {
            BoardType.AddBoard => 0x65,
            BoardType.OnBoard => 0x66,
            BoardType.SlaveBoard => 0x67,
            BoardType.ExtraBoard => 0x68,
            _ => throw new ArgumentOutOfRangeException(nameof(boardType), boardType, null),
        };
    }

    internal static byte Byte(this LedPower ledPower)
    {
        return ledPower switch
        {
            LedPower.Zero => 0,
            LedPower.Thirty => 1,
            LedPower.Sixty => 2,
            LedPower.Full => 3,
            _ => throw new ArgumentOutOfRangeException(nameof(ledPower), ledPower, null),
        };
    }
}
