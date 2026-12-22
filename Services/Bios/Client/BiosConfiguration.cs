using System.Collections.Frozen;
using System.Collections.Generic;
using System.Linq;
using DcsBios.Communicator.Configuration;
using BuildResult = Services.Core.Result<
    Services.Bios.Client.BuildStatus,
    Services.Bios.Client.BiosConfiguration
>;

namespace Services.Bios.Client;

public class BiosConfiguration
{
    public IAircraftBiosConfiguration[] Configurations { get; }

    private readonly FrozenDictionary<ControlKey, BiosControl> _controls;
    private readonly FrozenDictionary<string, HashSet<string>> _aliases;

    private BiosConfiguration(
        IAircraftBiosConfiguration[] configurations,
        FrozenDictionary<ControlKey, BiosControl> controls,
        FrozenDictionary<string, HashSet<string>> aliases
    )
    {
        Configurations = configurations;
        _controls = controls;
        _aliases = aliases;
    }

    internal static BuildResult Build(IAircraftBiosConfiguration[] configurations)
    {
        Dictionary<ControlKey, BiosControl> controls = [];
        Dictionary<string, HashSet<string>> aliases = [];

        foreach (var module in configurations)
        {
            foreach (var alias in module.Aliases)
            {
                aliases.TryAdd(alias, []);
                aliases[alias].Add(module.AircraftName);
            }

            var moduleControls = module.Values.SelectMany(category =>
                category.Values.Select(control => new KeyValuePair<ControlKey, BiosControl>(
                    new ControlKey(module.AircraftName, control.Identifier),
                    control
                ))
            );

            foreach (var (key, value) in moduleControls)
            {
                controls[key] = value;
            }
        }

        if (controls.Count == 0)
        {
            return BuildResult.Fail(BuildStatus.ControlsNotFound);
        }

        if (aliases.Count == 0)
        {
            return BuildResult.Fail(BuildStatus.AliasesNotFound);
        }

        return BuildResult.Success(
            new BiosConfiguration(
                configurations,
                controls.ToFrozenDictionary(),
                aliases.ToFrozenDictionary()
            )
        );
    }

    public List<string> GetModules()
    {
        return [.. Configurations.Select(c => c.AircraftName)];
    }
}

public enum BuildStatus
{
    /// <summary>
    /// The configuration was build successfully.
    /// </summary>
    Success,

    /// <summary>
    /// No module controls or module.json were found when attempting to build the configuration.
    /// </summary>
    ControlsNotFound,

    /// <summary>
    /// No AircraftAliases.json file was found when attempting to build the configuration.
    /// </summary>
    AliasesNotFound,
}
