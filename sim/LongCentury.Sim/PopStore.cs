#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

/// <summary>TS1 (B487): typed per-province copy of the pop groups (type, culture, size).</summary>
public static class PopStore
{
    /// <summary>One pop group in the typed snapshot.</summary>
    public readonly struct Entry
    {
        public Entry(string type, string culture, double size)
        {
            Type = type;
            Culture = culture;
            Size = size;
        }

        public string Type { get; }
        public string Culture { get; }
        public double Size { get; }
    }

    /// <summary>The groups of one province, in stored order.</summary>
    public sealed class Snapshot
    {
        public Snapshot(Entry[] groups) => Groups = groups;

        public Entry[] Groups { get; }
    }

    private static readonly ConditionalWeakTable<JsObject, Snapshot> Snapshots = new();
    private static readonly object Gate = new();

    /// <summary>Builds the typed copy for every province in the state at month start.</summary>
    public static void Build(State state)
    {
        foreach (var province in state.PList) Build(province);
    }

    /// <summary>Builds the typed copy of one province from its JsObject pop list.</summary>
    public static void Build(JsObject province)
    {
        var groups = new List<Entry>();
        if (province.Get("pops") is List<object?> pops)
        {
            foreach (var item in pops)
            {
                if (item is not JsObject pop) continue;
                groups.Add(new Entry(Js.Str(pop.Get("t")), Js.Str(pop.Get("c")), Js.Num(pop.Get("n"))));
            }
        }
        var snapshot = new Snapshot(groups.ToArray());
        lock (Gate)
        {
            Snapshots.Remove(province);
            Snapshots.Add(province, snapshot);
        }
    }

    /// <summary>True when the province has a typed copy; <paramref name="snapshot"/> is then that copy.</summary>
    public static bool TryGet(JsObject province, out Snapshot? snapshot) =>
        Snapshots.TryGetValue(province, out snapshot);
}
