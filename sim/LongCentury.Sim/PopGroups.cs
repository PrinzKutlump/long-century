#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>DEM1a (#1464, B353): one pop group stored on a province.</summary>
public sealed record PopGroup(string Type, string Culture, double Size);

/// <summary>DEM1a (#1464, B353): read-only helpers over a province's stored pop groups.</summary>
public static class PopGroups
{
    /// <summary>The groups in stored order, from the typed PopStore copy when one is built (TS1), else province.pops.</summary>
    public static List<PopGroup> Of(JsObject province)
    {
        if (PopStore.TryGet(province, out var snapshot))
        {
            var stored = snapshot!.Groups;
            var cached = new List<PopGroup>(stored.Length);
            foreach (var group in stored)
                cached.Add(new PopGroup(group.Type, group.Culture, group.Size));
            return cached;
        }
        var groups = new List<PopGroup>();
        if (province.Get("pops") is not List<object?> pops) return groups;
        foreach (var item in pops)
        {
            if (item is not JsObject pop) continue;
            groups.Add(new PopGroup(Js.Str(pop.Get("t")), Js.Str(pop.Get("c")), Js.Num(pop.Get("n"))));
        }
        return groups;
    }

    public static int Count(JsObject province) => Of(province).Count;

    /// <summary>Sum of the group sizes n.</summary>
    public static double Total(JsObject province) => Helpers.Sum(Of(province), group => group.Size);

    /// <summary>Type id to the sum of sizes n for groups of that type.</summary>
    public static Dictionary<string, double> ByType(JsObject province)
    {
        var totals = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var group in Of(province))
            totals[group.Type] = totals.TryGetValue(group.Type, out var sum) ? sum + group.Size : group.Size;
        return totals;
    }
}
