#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;
using static LongCentury.Sim.FreightMatch;

namespace LongCentury.Tests;

/// <summary>
/// GD9c (#776): the C# side of test_b1.js. One coastal supplier, two buyers behind one shared link: capacity spent once,
/// receipts reconcile, home and treaty deliveries are tariff-exempt, a closed link cuts deliveries and exposure, an
/// enemy-held province blocks the shipper. The world is built from the WORLD table (owners as in 1836, no rails or ports).
/// </summary>
public sealed class FreightTests
{
    private static State MakeWorld()
    {
        var g = new JsObject { ["t"] = 0.0, ["seed"] = 7.0, ["player"] = null, ["wars"] = new List<object?>(), ["freightClosed"] = new JsObject() };
        var prov = new JsObject();
        var nations = new JsObject();
        foreach (var row in ((List<object?>)((JsObject)Tables.Get("WORLD"))["provs"]!).Cast<JsObject>())
        {
            var id = (string)row["id"]!;
            prov[id] = new JsObject { ["id"] = id, ["o"] = row["o"], ["ctl"] = row["o"], ["sea"] = row["sea"] };
            if (row["o"] is string o && !nations.ContainsKey(o))
                nations[o] = new JsObject { ["tag"] = o, ["alive"] = true, ["war"] = new List<object?>(), ["tariff"] = 0.0, ["sphere"] = null };
        }
        g["prov"] = prov;
        g["c"] = nations;
        return new State(g);
    }

    private static bool Near(double a, double b) => Math.Abs(a - b) <= 1e-6 * Math.Max(1, Math.Max(Math.Abs(a), Math.Abs(b)));

    [Fact]
    public void MatchingFollowsTheFreightRules()
    {
        var state = MakeWorld();
        var graph = Freight.FreightGraph();
        var f0 = Freight.FreightFrame(state, new JsObject(), 0);
        JsObject? s = null, b1 = null, b2 = null;
        string? e = null;
        foreach (var p in state.PList.Where(p => Js.Truthy(p["sea"]) && Js.Truthy(p["o"])).OrderBy(p => (string)p["id"]!, StringComparer.Ordinal))
        {
            var t = Freight.FreightTree(state, (string)p["id"]!, (string)p["o"]!, f0);
            var byFirst = new Dictionary<string, List<JsObject>>();
            var order = new List<string>();
            foreach (var q in state.PList)
            {
                if (q == p || !Js.Truthy(q["o"]) || t.Dist((string)q["id"]!) == null) continue;
                var path = Freight.FreightPath(t, (string)q["id"]!);
                if (path.Count < 2 || path.Count > 4) continue;
                if (!byFirst.ContainsKey(path[0].Id)) { byFirst[path[0].Id] = new(); order.Add(path[0].Id); }
                byFirst[path[0].Id].Add(q);
            }
            foreach (var first in order)
            {
                var inland = byFirst[first].Where(q => !Js.Truthy(q["sea"]) && !Equals(q["o"], p["o"])).ToList();
                var coast = byFirst[first].Where(q => !Equals(q["o"], p["o"]) && (inland.Count == 0 || q != inland[0])).ToList();
                if (inland.Count > 0 && coast.Count > 0) { (s, e, b1, b2) = (p, first, inland[0], coast[0]); break; }
            }
            if (s != null) break;
        }
        Assert.NotNull(s);
        string Id(JsObject? p) => (string)p!["id"]!;
        string O(JsObject? p) => (string)p!["o"]!;
        ((JsObject)state.Nations[O(b1!)]!)["tariff"] = .2;
        ((JsObject)state.Nations[O(b2!)]!)["tariff"] = .1;
        const double price = 10;
        var sellers = new List<Party> { new() { Id = Id(s!), Tag = O(s!), Qty = 5000 } };
        var buyers = new List<Party> { new() { Id = Id(b1!), Tag = O(b1), Qty = 300 }, new() { Id = Id(b2!), Tag = O(b2!), Qty = 300 } };
        JsObject Others(params string[] extra)
        {
            var o = new JsObject();
            foreach (var id in graph.Nb[Id(s)]) if (id != e) o[id] = 1.0;
            foreach (var id in extra) o[id] = 1.0;
            return o;
        }
        Result Run(JsObject closed) => Match(state, sellers, buyers, new(), new Options { Price = price, Exposure = true, Closed = closed });
        var open = Run(Others());
        var cap = Freight.FreightEdge(state, graph.ById[e!], null, 0).Cap;
        var total = open.Receipts.Sum(r => r.Qty);
        var tot = FreightTotals(open.Receipts);
        Assert.True(Near(open.Frame.Used[e!], cap), "the shared link is exhausted");
        Assert.True(total > 0 && total <= cap + 1e-6 && open.Unmet.Sum(x => x.Qty) > 0, "competing buyers cannot both be filled");
        Assert.All(open.Receipts, r => Assert.Contains(e!, r.Path));
        Assert.True(Near(total, open.Delivered.Sum(x => x.Qty)));
        Assert.True(Near(open.Unsold.Single().Qty, 5000 - total));
        Assert.True(Near(tot.Base, price * total));
        Assert.True(Near(open.Receipts.SelectMany(r => r.Pay).Sum(x => x.Amount), tot.Freight), "freight booked to controllers equals freight charged");
        Assert.All(open.Receipts, r => Assert.True(Near(r.Tariff, r.Base * Js.Num(((JsObject)state.Nations[r.Buyer!]!)["tariff"]))));
        Assert.True(Near(tot.Paid, tot.Base + tot.Freight + tot.Tariff));

        var home = Match(state, new() { new() { Id = Id(s!), Tag = O(b1!), Qty = 50 } }, new() { new() { Id = Id(b1!), Tag = O(b1!), Qty = 50 } }, new(),
            new Options { Price = price });
        Assert.True(home.Receipts.Count > 0 && home.Receipts.All(r => r.Tariff == 0 && r.Exempt), "a home delivery is exempt");

        var cm = Match(state, sellers, buyers, new() { new(O(s), O(b2), 20) }, new Options { Price = price, Closed = Others() });
        var cr = cm.Receipts.Where(r => r.Pass == "commit").ToList();
        Assert.True(cr.Count == 1 && Near(cr[0].Qty, 20) && cr[0].Tariff == 0 && cr[0].To == Id(b2), "a treaty commitment is delivered first, in full, tariff-exempt");
        Assert.Equal("commit", cm.Receipts[0].Pass);

        var shut = Run(Others(e!));
        Assert.Empty(shut.Receipts);
        Assert.Equal(0, shut.Frame.Used[e!]);
        var b1Open = open.ExposureOpen!.Single(x => x.Id == Id(b1)).Cost;
        Assert.True(b1Open > price * 1.2, "the inland buyer pays freight and tariff over the world price");
        Assert.Null(shut.ExposureOpen!.Single(x => x.Id == Id(b1)).Cost);
        Assert.Null(open.ExposureAfter!.Single(x => x.Id == Id(b1)).Cost);
        var again = Run(Others());
        Assert.Equal(open.Receipts.Select(r => (r.From, r.To, r.Qty, r.Freight)), again.Receipts.Select(r => (r.From, r.To, r.Qty, r.Freight)));

        var mid = Freight.FreightPath(Freight.FreightTree(state, Id(s!), O(s!), f0), Id(b1!)).Select(x => x.To).Where(x => x != Id(b1) && x != Id(s)).ToList();
        if (mid.Count == 0) return;
        var other = state.Nations.Keys.First(t => t != O(s) && t != O(b1));
        state.G["wars"] = new List<object?> { new JsObject { ["id"] = 999.0, ["att"] = new List<object?> { O(s) }, ["def"] = new List<object?> { other } } };
        ((JsObject)state.Nations[O(s)]!)["war"] = new List<object?> { 999.0 };
        ((JsObject)state.Nations[other]!)["war"] = new List<object?> { 999.0 };
        Helpers.P(state, mid[0])!["ctl"] = other;
        var blocked = Match(state, sellers, buyers, new(), new Options { Price = price, Closed = Others() });
        Assert.All(blocked.Receipts, r => Assert.DoesNotContain(r.Path, id => id.Split('|').Contains(mid[0])));
    }

    [Fact]
    public void HypotMatchesV8()
    {
        // Answers from node: Math.hypot(3,4), Math.hypot(1e200,1e200), Math.hypot(0.1,0.2), Math.hypot(-1445-1410, 435-480).
        Assert.Equal(5, World.Hypot(3, 4));
        Assert.Equal(1.414213562373095e200, World.Hypot(1e200, 1e200));   // a plain sqrt(x*x+y*y) overflows here
        Assert.Equal(0.223606797749979, World.Hypot(0.1, 0.2));
        Assert.Equal(2855.354618957162, World.Hypot(-1445 - 1410, 435 - 480));
    }
}
