#nullable enable
namespace LongCentury.Sim;

/// <summary>Culture technology prerequisites (RES2b3 #1451): rows with parents only; roots are left out.</summary>
internal static partial class TechPrereqs
{
    internal static readonly (string Id, string[] Pre)[] Culture =
    [
        ("ideal", ["romantic"]),
        ("empiric", ["ideal"]),
        ("vaccin", ["ideal", "empiric"]),
        ("realism", ["empiric"]),
        ("darwin", ["realism"]),
        ("antisep", ["darwin"]),
        ("mass_school", ["antisep", "telegraph"]),
        ("sociology", ["mass_school"]),
        ("germ", ["sociology", "antisep"]),
        ("modernism", ["germ"]),
        ("psych", ["modernism"]),
        ("antibio", ["psych", "germ"]),
    ];
}
