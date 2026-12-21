#nullable enable
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("LongCentury.Tests")]

namespace LongCentury.Sim;

/// <summary>Army technology prerequisites (RES2a, B337); roots mil_drill and army_mass are left out.</summary>
internal static partial class TechPrereqs
{
    internal static readonly (string Id, string[] Pre)[] Army =
    {
        ("percussion", new[] { "mil_drill" }),
        ("mil_eng", new[] { "percussion" }),
        ("staff", new[] { "mil_eng" }),
        ("rifled", new[] { "staff" }),
        ("breech", new[] { "rifled" }),
        ("rail_mil", new[] { "breech", "rail2" }),
        ("mg", new[] { "rail_mil", "bessemer" }),
        ("smokeless", new[] { "mg" }),
        ("howitzer", new[] { "smokeless" }),
        ("trench", new[] { "howitzer" }),
        ("infiltration", new[] { "trench" }),
        ("tank", new[] { "trench", "combust" }),
        ("mech", new[] { "infiltration", "tank" }),
    };
}
