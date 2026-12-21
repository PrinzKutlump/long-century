#nullable enable
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("LongCentury.Tests")]

namespace LongCentury.Sim;

/// <summary>Commerce technology prerequisites (RES2b2, B339); roots banking and mercantile are left out.</summary>
internal static partial class TechPrereqs
{
    internal static readonly (string Id, string[] Pre)[] Commerce =
    {
        ("exchange", new[] { "banking" }),
        ("telegraph", new[] { "exchange" }),
        ("joint", new[] { "telegraph" }),
        ("central", new[] { "joint", "banking" }),
        ("colonial", new[] { "joint", "steamer" }),
        ("freight", new[] { "central", "rail2" }),
        ("stats", new[] { "freight", "telegraph" }),
        ("limited", new[] { "stats", "joint" }),
        ("telephone", new[] { "limited", "telegraph" }),
        ("assembly", new[] { "telephone", "assembly_line" }),
        ("keynes", new[] { "assembly" }),
    };
}
