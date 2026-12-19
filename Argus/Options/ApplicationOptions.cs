using Argus.Options.Bios;

namespace Argus.Options;

public class ApplicationOptions
{
    public required BiosOptions Bios { get; set; }
    public required Theme Theme { get; set; }

    public static ApplicationOptions Default() =>
        new()
        {
            Bios = new BiosOptions
            {
                DcsPath = null,
                ListenerServers =
                [
                    new Server
                    {
                        Type = Server.ServerType.Udp,
                        IpAddress = "239.255.50.10",
                        SendPort = 7778,
                        ReceivePort = 5010,
                    },
                ],
            },
            Theme = Theme.System,
        };
}
