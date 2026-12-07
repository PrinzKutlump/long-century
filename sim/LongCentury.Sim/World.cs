#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// The map's static links (src/state.js buildAdj and fillLanes): land neighbours ADJ, sea lanes SEAADJ (drawn lanes
/// plus filled-in links for thinly connected ports) and rail neighbours RAIL_ADJ. Built once from the WORLD table; in
/// JS they live outside G, so they are rebuilt here, never read from a dump.
/// </summary>
public sealed class World
{
    private static readonly Lazy<World> Shared = new(() => Build(Tables.Data));

    public static World Map => Shared.Value;

    /// <summary>ADJ: province id to its land neighbours, in WORLD order.</summary>
    public Dictionary<string, List<string>> Adj { get; } = new(StringComparer.Ordinal);

    /// <summary>SEAADJ: province id to (port, lane length in months) pairs.</summary>
    public Dictionary<string, List<(string To, double M)>> SeaAdj { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, List<string>> RailAdj { get; } = new(StringComparer.Ordinal);

    /// <summary>Province ids in WORLD order (the key order of ADJ and SEAADJ in JS).</summary>
    public List<string> Order { get; } = new();

    public static World Build(Data data)
    {
        var w = new World();
        var world = (JsObject)data["WORLD"]!;
        var provs = ((List<object?>)world["provs"]!).Cast<JsObject>().ToList();
        var gaps = (JsSet)data["RAIL_GAPS"]!;
        foreach (var p in provs)
        {
            var id = (string)p["id"]!;
            var adj = ((List<object?>)p["adj"]!).Cast<string>().ToList();
            w.Order.Add(id);
            w.Adj[id] = adj;
            w.SeaAdj[id] = new();
            w.RailAdj[id] = adj.Where(b => !gaps.Contains(string.CompareOrdinal(id, b) < 0 ? id + "|" + b : b + "|" + id)).ToList();
        }
        var sea = ((List<object?>)world["sea"]!).Cast<List<object?>>().ToList();
        foreach (var lane in sea)
        {
            var (a, b, m) = ((string)lane[0]!, (string)lane[1]!, Js.Num(lane[2]));
            w.SeaAdj[a].Add((b, m));
            w.SeaAdj[b].Add((a, m));
        }
        w.FillLanes(provs, sea);
        return w;
    }

    /// <summary>fillLanes: link every port with fewer than 3 lanes to its nearest ports, at the speed of the drawn lanes.</summary>
    private void FillLanes(List<JsObject> provs, List<List<object?>> sea)
    {
        var pv = provs.ToDictionary(p => (string)p["id"]!, StringComparer.Ordinal);
        double D(string a, string b) => Hypot(Js.Num(pv[a]["x"]) - Js.Num(pv[b]["x"]), Js.Num(pv[a]["y"]) - Js.Num(pv[b]["y"]));
        var r = sea.Select(l => D((string)l[0]!, (string)l[1]!) / Js.Num(l[2])).ToList();
        JsSort(r, (x, y) => x - y);
        var k = r.Count > 0 && Js.Truthy(r[r.Count >> 1]) ? r[r.Count >> 1] : 60;
        var ports = provs.Where(p => Js.Truthy(p["sea"])).Select(p => (string)p["id"]!).ToList();
        foreach (var a in ports)
        {
            var need = 3 - SeaAdj[a].Count;
            if (need <= 0) continue;
            var near = ports.Where(b => b != a && !SeaAdj[a].Any(e => e.To == b)).ToList();
            JsSort(near, (x, y) => D(a, x) - D(a, y));
            foreach (var b in near)
            {
                if (need <= 0) break;
                var d = D(a, b);
                if (d > k * 4.5) break;
                var m = Js.Max(1, Helpers.Round(d / k));
                SeaAdj[a].Add((b, m));
                SeaAdj[b].Add((a, m));
                need--;
            }
        }
    }

    /// <summary>
    /// Math.hypot as V8 computes it for two arguments (builtins/math.tq): scaled by the larger magnitude, Kahan sum,
    /// sqrt, times the scale. Not Math.Sqrt(x*x+y*y), which can differ in the last digit.
    /// </summary>
    public static double Hypot(double x, double y)
    {
        double a = Math.Abs(x), b = Math.Abs(y);
        if (double.IsInfinity(a) || double.IsInfinity(b)) return double.PositiveInfinity;
        if (double.IsNaN(a) || double.IsNaN(b)) return double.NaN;
        var max = Math.Max(a, b);
        if (max == 0) return 0;
        double sum = 0, compensation = 0;
        foreach (var v in new[] { a, b })
        {
            var n = v / max;
            var summand = n * n - compensation;
            var preliminary = sum + summand;
            compensation = preliminary - sum - summand;
            sum = preliminary;
        }
        return Math.Sqrt(sum) * max;
    }

    /// <summary>Array.prototype.sort with a numeric comparator: stable, and a NaN result counts as equal (V8 TimSort).</summary>
    public static void JsSort<T>(List<T> items, Func<T, T, double> compare)
    {
        var indexed = items.Select((item, i) => (item, i)).ToList();
        indexed.Sort((p, q) =>
        {
            var c = compare(p.item, q.item);
            return c < 0 ? -1 : c > 0 ? 1 : p.i.CompareTo(q.i);
        });
        for (var i = 0; i < items.Count; i++) items[i] = indexed[i].item;
    }

}
