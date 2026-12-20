using System.Collections.Generic;
using System.IO;
using System.Text.Json.Serialization;

namespace Argus.Options.Bios;

public class BiosOptions : IBiosOptions
{
    private const string ScriptsFolderName = "Scripts";
    private const string DcsBiosFolderName = "DCS-BIOS";
    private const string DocFolderName = "doc";
    private const string JsonFolderName = "json";

    [JsonIgnore]
    public string? DcsScriptsPath =>
        DcsPath is not null ? Path.Combine(DcsPath, ScriptsFolderName) : null;

    [JsonIgnore]
    public string? DcsBiosPath =>
        DcsPath is not null ? Path.Combine(DcsPath, ScriptsFolderName, DcsBiosFolderName) : null;

    [JsonIgnore]
    public string? DcsBiosConfigurationPath =>
        DcsPath is not null
            ? Path.Combine(
                DcsPath,
                ScriptsFolderName,
                DcsBiosFolderName,
                DocFolderName,
                JsonFolderName
            )
            : null;

    public string? DcsPath { get; set; }

    public List<Server> ListenerServers { get; set; } =
    [
        new Server
        {
            Type = Server.ServerType.Udp,
            IpAddress = "239.255.50.10",
            SendPort = 7778,
            ReceivePort = 5010,
        },
    ];
}
