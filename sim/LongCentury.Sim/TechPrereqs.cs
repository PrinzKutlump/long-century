#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>Joined technology prerequisites (RES2c, B342): all five field arrays in one lookup.</summary>
internal static partial class TechPrereqs
{
    private static readonly Lazy<Dictionary<string, string[]>> All = new(Join);

    internal static string[] Of(string id) =>
        All.Value.TryGetValue(id, out var parents) ? parents : Array.Empty<string>();

    private static Dictionary<string, string[]> Join()
    {
        var joined = new Dictionary<string, string[]>(StringComparer.Ordinal);
        Add(joined, Army);
        Add(joined, Navy);
        Add(joined, Commerce);
        Add(joined, Culture);
        Add(joined, Industry);
        return joined;
    }

    private static void Add(Dictionary<string, string[]> joined, (string Id, string[] Pre)[] rows)
    {
        foreach (var (id, parents) in rows) joined[id] = parents;
    }
}
