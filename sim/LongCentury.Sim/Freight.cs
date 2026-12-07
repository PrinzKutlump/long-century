#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// Grain freight (src/freight.js, GD9c #776): a sparse graph over land neighbours and sea lanes, cheapest-path trees,
/// and the three-pass matching (home demand, commitments, residual exchange). Port first: same order, same ties,
/// same 1e-9 and 1e-12 margins. freightMonth only writes G.grainFreight (a cache, not saved).
/// </summary>
public static class Freight
{
    public const double LandCap = 400, RailCap = 600, SeaCap = 800, PortCap = 800, LandCost = .03, SeaCost = .012, SeaMonth = .01,
        PortFee = .01, Reach = .25;
    public const int Every = 6;

    static Freight()
    {
        Steps.Ported["freightMonth"] = (state, args) => FreightMatch.FreightMonth(state, (JsObject)args[0]!, (JsObject)args[1]!);
    }

    public static void Register() { }

    public sealed record Edge(string Id, string A, string B, string Kind, double M);

    /// <summary>freightGraph: edges in creation order, sorted neighbour lists, node names in code-unit order.</summary>
    public sealed class Graph
    {
        public List<Edge> Edges { get; } = new();
        public Dictionary<string, Edge> ById { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, List<string>> Nb { get; } = new(StringComparer.Ordinal);
        public List<string> NbOrder { get; } = new();
        public List<string> Names { get; } = new();
        public Dictionary<string, int> Ix { get; } = new(StringComparer.Ordinal);
    }

    private static readonly Lazy<Graph> SharedGraph = new(() => BuildGraph(World.Map));

    public static Graph FreightGraph() => SharedGraph.Value;

    public static string EdgeId(string a, string b) => string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;

    public static Graph BuildGraph(World world)
    {
        var g = new Graph();
        void Add(string a, string b, string kind, double m)
        {
            var id = EdgeId(a, b);
            if (g.ById.ContainsKey(id)) return;
            var lo = string.CompareOrdinal(a, b) < 0;
            var e = new Edge(id, lo ? a : b, lo ? b : a, kind, Js.Truthy(m) ? m : 1);
            g.Edges.Add(e);
            g.ById[id] = e;
            foreach (var n in new[] { a, b })
            {
                if (!g.Nb.TryGetValue(n, out var list)) { g.Nb[n] = list = new(); g.NbOrder.Add(n); }
                list.Add(id);
            }
        }
        foreach (var a in world.Order) foreach (var b in world.Adj[a]) Add(a, b, "land", 1);
        foreach (var a in world.Order) foreach (var (b, m) in world.SeaAdj[a]) Add(a, b, "sea", m);
        foreach (var list in g.Nb.Values) list.Sort(string.CompareOrdinal);
        g.Names.AddRange(g.Nb.Keys.OrderBy(n => n, StringComparer.Ordinal));
        for (var i = 0; i < g.Names.Count; i++) g.Ix[g.Names[i]] = i;
        return g;
    }

    public sealed record EdgeState(double Cap, double Cost, bool Open);

    /// <summary>freightEdge: this month's capacity, cost (share of price) and whether it is open. Same for every nation.</summary>
    public static EdgeState FreightEdge(State state, Edge e, JsObject? closed, double months)
    {
        var a = Helpers.P(state, e.A)!;
        var b = Helpers.P(state, e.B)!;
        var mo = Js.Truthy(months) ? months : 1;
        var shut = Js.Truthy((closed ?? (Js.Truthy(state.G["freightClosed"]) ? (JsObject)state.G["freightClosed"]! : new JsObject()))[e.Id]);
        if (e.Kind == "land")
        {
            var r = Js.Min(Js.Or0(a["rail"]), Js.Or0(b["rail"]));
            return new(shut ? 0 : mo * (LandCap + RailCap * r), LandCost / (1 + r), !shut && !Js.Truthy(a["waste"]) && !Js.Truthy(b["waste"]));
        }
        var port = Js.Min(Js.Or0(a["port"]), Js.Or0(b["port"]));
        return new(shut ? 0 : mo * (SeaCap + PortCap * port), SeaCost * e.M + SeaMonth + PortFee * 2 / (1 + port),
            !shut && Js.Truthy(a["sea"]) && Js.Truthy(b["sea"]));
    }

    /// <summary>freightCtl: who controls travel into a node: its occupier, else its owner, else null.</summary>
    public static string? FreightCtl(State state, string id)
    {
        var p = Helpers.P(state, id)!;
        return Js.Truthy(p["ctl"]) ? (string)p["ctl"]! : Js.Truthy(p["o"]) ? (string)p["o"]! : null;
    }

    public static bool FreightBlocked(State state, string? shipper, string node)
    {
        var c = FreightCtl(state, node);
        return !string.IsNullOrEmpty(shipper) && c != null && c != shipper && War.Hostile(state, shipper, c);
    }

    /// <summary>freightFrame: this month's state of every edge; the used-capacity ledger starts empty.</summary>
    public sealed class Frame
    {
        public Dictionary<string, EdgeState> St { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, double> Used { get; } = new(StringComparer.Ordinal);
        public List<string> UsedOrder { get; } = new();
        public Dictionary<int, List<(string Id, int V, EdgeState S)>> Adj { get; } = new();
        public Dictionary<string, Dictionary<int, bool>> Block { get; } = new(StringComparer.Ordinal);
        public List<string> Names { get; init; } = new();
        public Dictionary<string, int> Ix { get; init; } = new();
    }

    public static Frame FreightFrame(State state, JsObject? closed, double months)
    {
        var g = FreightGraph();
        var f = new Frame { Names = g.Names, Ix = g.Ix };
        foreach (var e in g.Edges)
        {
            f.St[e.Id] = FreightEdge(state, e, closed, months);
            f.Used[e.Id] = 0;
            f.UsedOrder.Add(e.Id);
        }
        foreach (var u in g.NbOrder)
            f.Adj[g.Ix[u]] = g.Nb[u].Select(id => (id, g.Ix[g.ById[id].A == u ? g.ById[id].B : g.ById[id].A], f.St[id])).ToList();
        return f;
    }

    /// <summary>A cheapest-path tree from one source (freightTree).</summary>
    public sealed class Tree(double[] dist, int[] pn, string?[] pe, Frame f)
    {
        public int Stamp;
        public int[] Pn { get; } = pn;
        public string?[] Pe { get; } = pe;
        public Frame F { get; } = f;

        /// <summary>Path cost to a node, or null when it cannot be reached (or is not on the graph).</summary>
        public double? Dist(string id) => F.Ix.TryGetValue(id, out var v) && !double.IsPositiveInfinity(dist[v]) ? dist[v] : null;
    }

    /// <summary>freightTree: Dijkstra over open edges with capacity left, not held by an enemy of the shipper; ties by node index.</summary>
    public static Tree FreightTree(State state, string from, string? shipper, Frame f)
    {
        var n = f.Names.Count;
        var dist = Enumerable.Repeat(double.PositiveInfinity, n).ToArray();
        var pn = Enumerable.Repeat(-1, n).ToArray();
        var pe = new string?[n];
        var done = new bool[n];
        var key = shipper ?? "undefined";
        if (!f.Block.TryGetValue(key, out var blk)) f.Block[key] = blk = new();
        var hd = new List<double>();
        var hv = new List<int>();
        bool Lt(int i, int j) => hd[i] < hd[j] || (hd[i] == hd[j] && hv[i] < hv[j]);
        void Sw(int i, int j)
        {
            (hd[i], hd[j]) = (hd[j], hd[i]);
            (hv[i], hv[j]) = (hv[j], hv[i]);
        }
        void Push(double d, int v)
        {
            hd.Add(d);
            hv.Add(v);
            var i = hd.Count - 1;
            while (i > 0)
            {
                var p = (i - 1) >> 1;
                if (!Lt(i, p)) break;
                Sw(i, p);
                i = p;
            }
        }
        (double, int) Pop()
        {
            var d = hd[0];
            var v = hv[0];
            var ld = hd[^1];
            var lv = hv[^1];
            hd.RemoveAt(hd.Count - 1);
            hv.RemoveAt(hv.Count - 1);
            if (hd.Count > 0)
            {
                hd[0] = ld;
                hv[0] = lv;
                var i = 0;
                for (;;)
                {
                    var m = i;
                    int l = 2 * i + 1, r = l + 1;
                    if (l < hd.Count && Lt(l, m)) m = l;
                    if (r < hd.Count && Lt(r, m)) m = r;
                    if (m == i) break;
                    Sw(i, m);
                    i = m;
                }
            }
            return (d, v);
        }
        var s0 = f.Ix[from];
        dist[s0] = 0;
        Push(0, s0);
        while (hd.Count > 0)
        {
            var (d, u) = Pop();
            if (done[u]) continue;
            done[u] = true;
            foreach (var (id, v, s) in f.Adj[u])
            {
                if (done[v] || !s.Open || f.Used[id] >= s.Cap - 1e-9) continue;
                if (!blk.TryGetValue(v, out var b)) blk[v] = b = FreightBlocked(state, shipper, f.Names[v]);
                if (b) continue;
                var nd = d + s.Cost;
                if (nd <= Reach && nd < dist[v] - 1e-12)
                {
                    dist[v] = nd;
                    pn[v] = u;
                    pe[v] = id;
                    Push(nd, v);
                }
            }
        }
        return new Tree(dist, pn, pe, f);
    }

    /// <summary>freightPath: [edge, from, to] from the source to the node.</summary>
    public static List<(string Id, string From, string To)> FreightPath(Tree tree, string to)
    {
        var ids = new List<(string, string, string)>();
        var f = tree.F;
        var v = f.Ix[to];
        while (tree.Pn[v] >= 0)
        {
            ids.Add((tree.Pe[v]!, f.Names[tree.Pn[v]], f.Names[v]));
            v = tree.Pn[v];
        }
        ids.Reverse();
        return ids;
    }

    /// <summary>freightExempt: no tariff inside a nation, a sphere or an overlord's realm.</summary>
    public static bool FreightExempt(State state, string? a, string? b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
        if (a == b) return true;
        if (state.Nations[a] is not JsObject ca || state.Nations[b] is not JsObject cb) return false;
        return Js.StrictEquals(ca.Get("sphere"), b) || Js.StrictEquals(cb.Get("sphere"), a) || Js.StrictEquals(ca.Get("overlord"), b)
               || Js.StrictEquals(cb.Get("overlord"), a)
               || (Js.Truthy(ca["sphere"]) && Js.StrictEquals(ca.Get("sphere"), cb.Get("sphere")) && Js.Truthy(ca["civ"]) && Js.Truthy(cb["civ"]));
    }
}
