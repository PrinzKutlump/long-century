#nullable enable
namespace LongCentury.Sim;

/// <summary>
/// Tech prerequisite table, industry field (RES2b4 #1452, B341): rows from docs/specs/TECH_PREREQUISITES.md.
/// Roots are left out; TechPrereqs.Of joins the five field arrays in RES2c.
/// </summary>
internal static partial class TechPrereqs
{
    internal static readonly (string Id, string[] Pre)[] Industry =
    [
        ("rail1", new[] { "water" }),
        ("steam_eng", new[] { "rail1" }),
        ("canning", new[] { "rail1" }),
        ("bessemer", new[] { "steam_eng" }),
        ("rail2", new[] { "bessemer" }),
        ("mech_farm", new[] { "bessemer" }),
        ("refine", new[] { "rail2", "steam_eng" }),
        ("dynamo", new[] { "steam_eng" }),
        ("rail3", new[] { "rail2" }),
        ("chem", new[] { "mech_farm", "bessemer" }),
        ("combust", new[] { "chem", "refine" }),
        ("electrify", new[] { "combust", "dynamo" }),
        ("assembly_line", new[] { "electrify" }),
        ("tractor", new[] { "chem", "combust" }),
        ("synth", new[] { "chem", "electrify" }),
    ];
}
