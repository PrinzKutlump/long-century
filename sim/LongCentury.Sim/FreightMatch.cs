#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>freightMatch, freightTotals and freightMonth (src/freight.js lines 65-136).</summary>
public static class FreightMatch
{
    public static void Register() => Freight.Register();

    public sealed class Party
    {
        public required string Id;
        public required string? Tag;
        public double Qty, Rem, Got, Paid;
    }

    public sealed record Commitment(string? Seller, string? Buyer, double Qty);

    public sealed record Receipt(string Pass, string From, string To, string? Seller, string? Buyer, double Qty, double Base, double Freight,
        double Tariff, bool Exempt, List<string> Path, List<(string Ctl, double Amount)> Pay);

    public sealed class Options
    {
        public double Price;
        public Func<string?, double>? Tariff;
        public JsObject? Closed;
        public double Months;
        public bool Exposure;
    }

    public sealed class Result
    {
        public List<Receipt> Receipts { get; } = new();
        public List<(string Id, double Qty)> Delivered { get; } = new();
        public List<(string Id, double Qty)> Unmet { get; } = new();
        public List<(string Id, double Qty)> Unsold { get; } = new();
        public List<(string Id, double? Cost)>? ExposureOpen, ExposureAfter;
        public Freight.Frame Frame { get; init; } = null!;
        public List<(string Id, double Util)> Util { get; } = new();
        public List<(string Ctl, double Amount)> Carrier { get; } = new();
        public int Saturated;
    }

    private sealed record Choice(Party S, Party B, Freight.Tree T, double Land, bool Ex);

    private static int Ord(string a, string b) => string.CompareOrdinal(a, b);

    private static void AddTo(List<(string, double)> list, string key, double amount)
    {
        var i = list.FindIndex(x => x.Item1 == key);
        if (i < 0) list.Add((key, amount));
        else list[i] = (key, list[i].Item2 + amount);
    }

    /// <summary>The matching. Sellers and buyers are provinces; commitments are between nations.</summary>
    public static Result Match(State state, List<Party> sellers, List<Party> buyers, List<Commitment>? commitments, Options opt)
    {
        var price = opt.Price;
        double TariffOf(string? t) => opt.Tariff != null ? opt.Tariff(t)
            : t != null && state.Nations[t] is JsObject c && Js.Truthy(c["tariff"]) ? Js.Num(c["tariff"]) : 0;
        var f = Freight.FreightFrame(state, opt.Closed, opt.Months);
        var res = new Result { Frame = f };
        // Array.sort with x.id<y.id?-1:1 on distinct ids is a plain ordinal sort.
        var s = sellers.Where(x => x.Qty > 1e-9).Select(x => new Party { Id = x.Id, Tag = x.Tag, Qty = x.Qty, Rem = x.Qty }).ToList();
        s.Sort((x, y) => Ord(x.Id, y.Id));
        var b = buyers.Where(x => x.Qty > 1e-9).Select(x => new Party { Id = x.Id, Tag = x.Tag, Qty = x.Qty, Rem = x.Qty }).ToList();
        b.Sort((x, y) => Ord(x.Id, y.Id));
        var trees = new Dictionary<string, Freight.Tree>(StringComparer.Ordinal);
        var flows = 0;
        Freight.Tree TreeOf(Party p)
        {
            if (!trees.TryGetValue(p.Id, out var t))
            {
                trees[p.Id] = t = Freight.FreightTree(state, p.Id, p.Tag, f);
                t.Stamp = flows;
            }
            return t;
        }
        List<(string, double?)> ExposureNow()
        {
            var x = new List<(string, double?)>();
            foreach (var by in b)
            {
                double? m = null;
                foreach (var se in s)
                {
                    if (se.Rem <= 1e-9) continue;
                    var t = TreeOf(se);
                    if (t.Dist(by.Id) == null) continue;
                    var l = price * (1 + t.Dist(by.Id)!.Value) * (1 + (Freight.FreightExempt(state, se.Tag, by.Tag) ? 0 : TariffOf(by.Tag)));
                    if (m == null || l < m) m = l;
                }
                x.Add((by.Id, m));
            }
            return x;
        }
        if (opt.Exposure) res.ExposureOpen = ExposureNow();

        void Pass(string name, Func<Party, Party, bool> allow, (Func<Party, Party, double> Room, Action<Party, Party, double> Book)? take)
        {
            var cand = new Dictionary<Party, Choice?>(ReferenceEqualityComparer.Instance);
            Choice? Pick(Party se)
            {
                var t = TreeOf(se);
                Choice? best = null;
                foreach (var by in b)
                {
                    if (by.Rem <= 1e-9 || t.Dist(by.Id) == null || !allow(se, by)) continue;
                    var ex = Freight.FreightExempt(state, se.Tag, by.Tag) || name == "commit";
                    var land = price * (1 + t.Dist(by.Id)!.Value) * (1 + (ex ? 0 : TariffOf(by.Tag)));
                    if (best == null || land < best.Land - 1e-12 || (Math.Abs(land - best.Land) <= 1e-12 && Ord(by.Id, best.B.Id) < 0))
                        best = new Choice(se, by, t, land, ex);
                }
                return best;
            }
            for (;;)
            {
                Choice? best = null;
                foreach (var se in s)
                {
                    if (se.Rem <= 1e-9) continue;
                    var known = cand.TryGetValue(se, out var c);
                    if (!known || (c != null && (c.B.Rem <= 1e-9 || !allow(se, c.B))))
                    {
                        c = Pick(se);
                        cand[se] = c;
                    }
                    if (c != null && (best == null || c.Land < best.Land - 1e-12
                                      || (Math.Abs(c.Land - best.Land) <= 1e-12 && Ord(se.Id + c.B.Id, best.S.Id + best.B.Id) < 0)))
                        best = c;
                }
                if (best == null) break;
                var (sel, buy, tree, _, exempt) = best;
                var path = Freight.FreightPath(tree, buy.Id);
                var q = Js.Min(Js.Min(sel.Rem, buy.Rem), take != null ? take.Value.Room(sel, buy) : 1e18);
                foreach (var (id, _, _) in path) q = Js.Min(q, f.St[id].Cap - f.Used[id]);
                if (q <= 1e-9)
                {
                    if (tree.Stamp == flows) break;
                    trees.Remove(sel.Id);
                    cand.Remove(sel);
                    continue;
                }
                flows++;
                var pay = new List<(string, double)>();
                double unit = 0;
                foreach (var (id, _, v) in path)
                {
                    f.Used[id] += q;
                    if (f.Used[id] >= f.St[id].Cap - 1e-9) res.Saturated++;
                    var ctl = Freight.FreightCtl(state, v) ?? "carrier";
                    unit += f.St[id].Cost;
                    AddTo(pay, ctl, price * f.St[id].Cost * q);
                }
                sel.Rem -= q;
                buy.Rem -= q;
                buy.Got += q;
                take?.Book(sel, buy, q);
                var bas = q * price;
                var freight = bas * unit;
                var tariff = exempt ? 0 : bas * TariffOf(buy.Tag);
                buy.Paid += bas + freight + tariff;
                res.Receipts.Add(new Receipt(name, sel.Id, buy.Id, sel.Tag, buy.Tag, q, bas, freight, tariff, exempt, path.Select(x => x.Id).ToList(), pay));
                foreach (var (k, amount) in pay) AddTo(res.Carrier, k, amount);
            }
        }

        Pass("home", (se, by) => se.Tag == by.Tag, null);
        var cl = (commitments ?? new()).Select(c => new Commitment(c.Seller, c.Buyer, c.Qty)).Select(c => (c, left: new double[] { c.Qty })).ToList();
        double[]? OfPair(Party se, Party by) => cl.FirstOrDefault(x => x.left[0] > 1e-9 && x.c.Seller == se.Tag && x.c.Buyer == by.Tag).left;
        Pass("commit", (se, by) => OfPair(se, by) != null, ((se, by) => OfPair(se, by)![0], (se, by, q) => OfPair(se, by)![0] -= q));
        Pass("exchange", (_, _) => true, null);
        trees.Clear();
        if (opt.Exposure) res.ExposureAfter = ExposureNow();
        foreach (var id in f.UsedOrder) if (f.Used[id] > 0) res.Util.Add((id, f.Used[id] / f.St[id].Cap));
        foreach (var by in b)
        {
            res.Delivered.Add((by.Id, by.Got));
            res.Unmet.Add((by.Id, by.Rem));
        }
        foreach (var se in s) res.Unsold.Add((se.Id, se.Rem));
        return res;
    }

    public sealed class Totals
    {
        public double Qty, Base, Freight, Tariff, Paid;
    }

    /// <summary>freightTotals: what buyers paid, summed in receipt order.</summary>
    public static Totals FreightTotals(List<Receipt> rs)
    {
        var t = new Totals();
        foreach (var r in rs)
        {
            t.Qty += r.Qty;
            t.Base += r.Base;
            t.Freight += r.Freight;
            t.Tariff += r.Tariff;
        }
        t.Paid = t.Base + t.Freight + t.Tariff;
        return t;
    }

    /// <summary>freightMonth(supply, demand): every sixth month, grain surpluses offered to shortfalls; result in G.grainFreight.</summary>
    public static void FreightMonth(State state, JsObject supply, JsObject demand)
    {
        var g = state.G;
        var t = Js.Num(g["t"]);
        if (t % Freight.Every != 0) return;
        double mo = Freight.Every;
        var sellers = new List<Party>();
        var buyers = new List<Party>();
        foreach (var p in state.PList)
        {
            var id = (string)p["id"]!;
            if (!Js.Truthy(p["o"]) || Js.Truthy(p["waste"]) || state.Nations[(string)p["o"]!] is not JsObject owner || !Js.Truthy(owner["alive"])
                || !Js.Truthy(supply[id]) || !Js.Truthy(demand[id])) continue;
            var sv = Js.Or0(((JsObject)supply[id]!)["grain"]);
            var dm = Js.Or0(((JsObject)demand[id]!)["grain"]);
            var o = (string)p["o"]!;
            if (sv > dm && Js.StrictEquals(p.Get("ctl"), p.Get("o"))) sellers.Add(new Party { Id = id, Tag = o, Qty = (sv - dm) * mo });
            else if (dm > sv) buyers.Add(new Party { Id = id, Tag = o, Qty = (dm - sv) * mo });
        }
        var commits = new List<Commitment>();
        foreach (var (tag, value) in state.Nations)
        {
            var c = (JsObject)value!;
            if (!Js.Truthy(c["alive"]) || c["commercialRoute"] is not JsObject r) continue;
            if (!Js.StrictEquals(r.Get("good"), "grain") || !(Js.Num(r.Get("until")) > t)) continue;
            if (r["seller"] is not string seller || state.Nations[seller] is not JsObject sc || !Js.Truthy(sc["alive"])) continue;
            commits.Add(new Commitment(seller, tag, 20 * mo * (c["access"] == null ? 1 : Js.Num(c["access"]))));
        }
        var prev = Js.Or0(((JsObject)g["pricePrev"]!)["grain"]);
        var price = Js.Truthy(prev) ? prev : Js.Num(((JsObject)g["price"]!).Get("grain"));
        var m = Match(state, sellers, buyers, commits, new Options { Price = price, Months = mo });
        var tot = FreightTotals(m.Receipts);
        var top = m.Util.ToList();
        World.JsSort(top, (a, b2) => Js.Truthy(b2.Util - a.Util) ? b2.Util - a.Util : (Ord(a.Id, b2.Id) < 0 ? -1 : 1));
        double unmet = 0;
        foreach (var (_, q) in m.Unmet) unmet += q;
        g["grainFreight"] = new JsObject
        {
            ["t"] = t, ["months"] = mo, ["good"] = "grain", ["qty"] = tot.Qty, ["base"] = tot.Base, ["freight"] = tot.Freight, ["tariff"] = tot.Tariff,
            ["unmet"] = unmet, ["saturated"] = (double)m.Saturated,
            ["busiest"] = top.Take(5).Select(x => (object?)new List<object?> { x.Id, x.Util }).ToList(),
        };
    }
}
