#nullable enable
namespace LongCentury.Sim;

/// <summary>
/// Tech prerequisite table, navy field (RES2b1 #1449, B338): rows from docs/specs/TECH_PREREQUISITES.md.
/// Roots are left out; TechPrereqs.Of joins the five field arrays in RES2c.
/// </summary>
internal static partial class TechPrereqs
{
    internal static readonly (string Id, string[] Pre)[] Navy =
    [
        ("steamer", new[] { "clipper", "steam_eng" }),
        ("shell", new[] { "steamer" }),
        ("ironclad", new[] { "shell", "steam_eng" }),
        ("turret", new[] { "ironclad" }),
        ("cruiser", new[] { "turret", "bessemer" }),
        ("torpedo", new[] { "cruiser" }),
        ("dread", new[] { "torpedo", "turret" }),
        ("radio", new[] { "dread", "telegraph" }),
        ("plane", new[] { "radio", "combust" }),
        ("carrier", new[] { "plane" }),
    ];
}
