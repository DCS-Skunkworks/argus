namespace Argus.Options.Bios;

public class Server
{
    public required ServerType Type { get; set; }
    public required string IpAddress { get; set; }
    public required int SendPort { get; set; }
    public required int ReceivePort { get; set; }

    public enum ServerType
    {
        Tcp,
        Udp,
    }
}
