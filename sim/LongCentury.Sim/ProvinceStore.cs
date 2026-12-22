#nullable enable
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

/// <summary>TS2 (B488): typed per-province arrays for population and owner id, copied from the JsObjects at month start.</summary>
public static class ProvinceStore
{
    /// <summary>The typed arrays in state.PList order, plus the province to index lookup.</summary>
    public sealed class Snapshot
    {
        private readonly Dictionary<JsObject, int> _index;

        internal Snapshot(JsObject[] provinces, double[] population, string?[] ownerId)
        {
            Provinces = provinces;
            Population = population;
            OwnerId = ownerId;
            _index = new Dictionary<JsObject, int>(provinces.Length, ReferenceEqualityComparer.Instance);
            for (var i = 0; i < provinces.Length; i++) _index[provinces[i]] = i;
        }

        public JsObject[] Provinces { get; }
        public double[] Population { get; }
        public string?[] OwnerId { get; }
        public int Count => Provinces.Length;

        /// <summary>The PList position of a captured province.</summary>
        public bool TryIndexOf(JsObject province, out int index) => _index.TryGetValue(province, out index);
    }

    private static readonly ConditionalWeakTable<State, Snapshot> Snapshots = new();
    private static readonly object Gate = new();

    /// <summary>Builds the typed arrays for every province in the state at month start.</summary>
    public static void Build(State state)
    {
        var list = state.PList;
        var provinces = new JsObject[list.Count];
        var population = new double[list.Count];
        var ownerId = new string?[list.Count];
        for (var i = 0; i < list.Count; i++)
        {
            var province = list[i];
            provinces[i] = province;
            population[i] = Js.Num(province.Get("pop"));
            ownerId[i] = province.Get("o") as string;
        }
        var snapshot = new Snapshot(provinces, population, ownerId);
        lock (Gate)
        {
            Snapshots.Remove(state);
            Snapshots.Add(state, snapshot);
        }
    }

    /// <summary>True when the state has a typed copy; <paramref name="snapshot"/> is then that copy.</summary>
    public static bool TryGet(State state, out Snapshot? snapshot) =>
        Snapshots.TryGetValue(state, out snapshot);
}
