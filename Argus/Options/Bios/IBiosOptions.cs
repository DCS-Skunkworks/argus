using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Argus.Options.Bios;

public interface IBiosOptions
{
    [JsonIgnore]
    string? DcsScriptsPath { get; }

    [JsonIgnore]
    string? DcsBiosPath { get; }

    [JsonIgnore]
    string? DcsBiosConfigurationPath { get; }

    string? DcsPath { get; set; }
    List<Server> ListenerServers { get; set; }
}
