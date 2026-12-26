#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static LongCentury.Sim.Projects;

namespace LongCentury.Sim;

/// <summary>
/// Investment (GD9d #777): investMonth of src/econ.js (lines 286-349): every nation pays its projects within what the payer
/// holds, completes them, then its capitalists modernize a mill, start a factory or invest abroad. Port first: the rng
/// draws come in the JS order, so a slip shows first in G.seed.
/// </summary>
public static class Investment
{
    public const double Fc = 17000, FacLit = .04;

    /// <summary>PIPE and LVG: per-thread caches outside G, rebuilt at the start of investMonth (H4b: parallel states).</summary>
    [ThreadStatic]
    private static Dictionary<string, double>? _pipe;
    [ThreadStatic]
    private static Dictionary<string, double>? _lvg;

    static Investment()
    {
        Steps.Ported["investMonth"] = (state, _) => InvestMonth(state);
    }

    public static void Register() { }

    /// <summary>UPSTREAM: goods that are inputs of another factory good.</summary>
    public static readonly Lazy<HashSet<string>> Upstream = new(() =>
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        var recipe = (JsObject)Tables.Get("RECIPE");
        foreach (var (_, r) in recipe)
            foreach (var (x, _) in (JsObject)((JsObject)r!)["I"]!)
                if (recipe.ContainsKey(x)) set.Add(x);
        return set;
    });

    private static double Get(Dictionary<string, double>? d, string k) =>
        d != null && d.TryGetValue(k, out var v) && v != 0 && !double.IsNaN(v) ? v : 0;

    private static void Add(Dictionary<string, double> d, string k, double v) => d[k] = Get(d, k) + v;

    private static JsObject Obj(JsObject o, string key) => (JsObject)o[key]!;

    /// <summary>(G.tight&amp;&amp;G.tight[g])||1.</summary>
    private static double Tight(State state, string g) =>
        Js.Truthy(state.G.Get("tight")) ? Or(Obj(state.G, "tight").Get(g), 1) : 1;

    public static void InvestMonth(State state)
    {
        var g = state.G;
        var pipe = new Dictionary<string, double>(StringComparer.Ordinal);
        var lvg = new Dictionary<string, double>(StringComparer.Ordinal);
        _pipe = pipe;
        _lvg = lvg;
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o"))) continue;
            foreach (var f in Items(p, "factories").Cast<JsObject>()) Add(lvg, (string)f["g"]!, N(f, "lv"));
            foreach (var b in Items(p, "build").Cast<JsObject>()) if (b["k"] as string == "fac") Add(pipe, (string)b["g"]!, 1);
        }
        var nations = state.Nations;
        foreach (var tag in nations.Keys.ToList())
        {
            var c = (JsObject)nations[tag]!;
            if (!Js.Truthy(c.Get("alive"))) continue;
            foreach (var p in Helpers.ProvsOf(state, tag))
                foreach (var b in Items(p, "build").Cast<JsObject>().ToList())
                    PayProject(state, tag, c, p, b);
            foreach (var p in Helpers.ProvsOf(state, tag))
                p["build"] = Items(p, "build").Where(b => !Js.Truthy(((JsObject)b!).Get("done"))).ToList();
            if (!Js.Truthy(c.Get("civ"))) continue;
            var provs = Helpers.ProvsOf(state, tag);
            var lv = Helpers.Sum(provs, p => Helpers.Sum(Items(p, "factories").Cast<JsObject>(), f => N(f, "lv")));
            var busy = Helpers.Sum(provs, p => Items(p, "build").Cast<JsObject>().Count(b => b["k"] as string == "fac" && !Js.Truthy(b.Get("fo"))));
            var slots = Js.Min(7, 1 + Math.Floor(Math.Sqrt(lv) / 1.8));
            var home = false;
            var upgd = TryUpgrade(state, c, lv);
            if (!upgd && busy < slots && (CivRamp(state, c) >= 1 || Helpers.Rng(state) < CivRamp(state, c))
                && N(c, "inv") > Fc * 1.2 * (1 + Helpers.Clamp((.4 - Or(Obj(c, "stat").Get("lit"), 0)) * 2.5, 0, 1))
                && N(Row("ECON", (string)c["econ"]!), "cap") > 0)
            {
                var good = BestGood(state, c);
                if (good != null && (busy < slots || (Upstream.Value.Contains(good) && Tight(state, good) > 1.06)))
                {
                    var pr = BestSite(state, c, good);
                    if (pr != null) { StartFactory(state, c, pr, good, false); home = true; }
                }
            }
            if (N(c, "inv") > Fc * (home ? 8 : 4)) ForeignInvest(state, c);
        }
    }

    private static void PayProject(State state, string tag, JsObject c, JsObject p, JsObject b)
    {
        var k = b["k"] as string;
        if (k != "fac" && k != "rail" && k != "bld" && k != "upg" || MoneyRules.Paused(state, c, b)) return;
        var g = state.G;
        var recipe = CostOf(b);
        var left = Obj(b, "left");
        double leftPos = 0, recipeSum = 0;
        foreach (var (_, x) in left) leftPos += Js.Max(0, Js.Num(x));
        foreach (var (_, x) in recipe) recipeSum += Js.Num(x);
        var finish = leftPos <= recipeSum * .005;
        var fill = Obj(c, "fill");
        var bp = Obj(c, "bp");
        var materials = new List<(string G, double Quantity, double Value)>();
        foreach (var gd in recipe.Keys)
        {
            var order = Js.Min(N(left, gd), MonthlyOrder(b, gd));
            var fg = fill.Get(gd);
            var delivered = order * Helpers.Clamp(fg is null or JsUndefined ? 1 : Js.Num(fg), 0, 1);
            var local = finish ? order - delivered : 0;
            materials.Add((gd, delivered + local, (delivered + 2 * local) * N(bp, gd)));
        }
        var payer = ProjectPayer(state, c, b);
        var balance = Js.Truthy(b.Get("state")) ? "tr" : "inv";
        double bill = 0;
        foreach (var m in materials) bill += m.Value;
        var funds = Js.Max(0, N(payer, balance));
        var fraction = bill > 0 ? Js.Min(1, funds / bill) : 1;
        var cost = fraction < 1 ? funds : bill;
        if (b.Get("pid") is null or JsUndefined) b["pid"] = NewPid(state);
        foreach (var m in materials) left[m.G] = N(left, m.G) - m.Quantity * fraction;
        double need = 0;
        foreach (var (_, x) in left) need += Js.Max(0, Js.Num(x));
        var complete = finish ? need < 1e-7 : need <= 1;
        payer[balance] = N(payer, balance) - cost;
        b["paid"] = Or(b.Get("paid"), 0) + cost;
        var player = g["player"];
        JsObject? ledger = Js.StrictEquals(tag, player) || Js.StrictEquals(payer.Get("tag"), player) ? ConstructionAccount(state, p, b) : null;
        if (ledger != null)
        {
            b["lastProgress"] = new JsObject { ["month"] = g["t"], ["paid"] = cost, ["payer"] = payer["tag"], ["delayed"] = fraction < 1 };
            ledger["paid"] = b["paid"];
            ledger["remaining"] = need;
            ledger["status"] = complete ? "Completed" : fraction < 1 ? "Funding delayed" : cost == 0 ? "Awaiting materials" : "Under construction";
            if (cost > 0) RecordPayment(state, ledger, payer["tag"], balance, cost, materials, fraction);
        }
        if (complete) CompleteProject(state, c, p, b, payer);
    }

    /// <summary>civRamp(c): a newly westernized nation's mills come slowly for about seventy years.</summary>
    public static double CivRamp(State state, JsObject c)
    {
        if (c.Get("civT") is null or JsUndefined) return 1;
        return Helpers.Clamp(Js.Pow((state.T - N(c, "civT")) / 840, 3), .02, 1);
    }

    /// <summary>facMargin(c,g).</summary>
    public static double FacMargin(State state, JsObject c, string g)
    {
        if (!Js.Truthy(c.Get("bp"))) return 0;
        var bp = Obj(c, "bp");
        var r = Row("RECIPE", g);
        double ci = 0;
        foreach (var (x, q) in Obj(r, "I")) ci += Js.Num(q) * N(bp, x);
        return (N(r, "O") * Js.Max(N(Obj(state.G, "price"), g), N(bp, g) * .97) - ci) / ci;
    }

    /// <summary>tryUpgrade(c,lv): capitalists modernize their best-earning mill before they raise a new one.</summary>
    public static bool TryUpgrade(State state, JsObject c, double lv)
    {
        if (state.T % 3 != 0 || !Js.Truthy(c.Get("civ")) || N(Row("ECON", (string)c["econ"]!), "cap") <= 0) return false;
        var fill = Obj(c, "fill");
        var mach = fill.Get("machinery");
        if ((mach is not (null or JsUndefined) && Js.Num(mach) < .9) || Tight(state, "machinery") > 1.08) return false;
        var tag = (string)c["tag"]!;
        var provs = Helpers.ProvsOf(state, tag);
        var nu = 0;
        foreach (var p in provs) foreach (var b in Items(p, "build").Cast<JsObject>()) if (b["k"] as string == "upg") nu++;
        if (nu >= 1 + Math.Floor(lv / 80)) return false;
        JsObject? bestP = null, bestF = null;
        double bv = 0;
        foreach (var p in provs)
        {
            if (!Js.StrictEquals(p.Get("ctl"), p.Get("o"))) continue;
            foreach (var f in Items(p, "factories").Cast<JsObject>())
            {
                if (f.Get("own") as string == "state" || N(f, "loss") > 0 || !UpgCan(c, p, f)) continue;
                var o = c;
                if (Js.Truthy(f.Get("fo")) && Helpers.C(state, (string)f["fo"]!) is JsObject fc && Js.Truthy(fc.Get("alive"))) o = fc;
                if (N(o, "inv") < 12000) continue;
                var m = FacMargin(state, c, (string)f["g"]!);
                if (m < .1) continue;
                var v = N(f, "lv") * (1 + m) / (1 + Or(f.Get("m"), 0));
                if (v > bv) { bv = v; bestP = p; bestF = f; }
            }
        }
        if (bestP == null) return false;
        StartUpgrade(state, c, bestP, bestF!, false);
        return true;
    }

    /// <summary>goodOK(c,g): a good that needs a technology is open once c holds one of its unlocks.</summary>
    public static bool GoodOk(JsObject c, string g)
    {
        if (!Js.Truthy(Row("GOODS", g).Get("y"))) return true;
        var tech = Obj(c, "tech");
        foreach (var id in (List<object?>)((JsObject)Tables.Get("GOOD_TECHS"))[g]!) if (tech.ContainsKey((string)id!)) return true;
        return false;
    }

    /// <summary>bestGood(c,state): a weighted draw among the goods worth a new mill; a good the world is short of jumps the queue.</summary>
    public static string? BestGood(State state, JsObject c, bool stateOwned = false)
    {
        if (!Js.Truthy(c.Get("bp"))) return null;
        var bp = Obj(c, "bp");
        var fill = Obj(c, "fill");
        var price = Obj(state.G, "price");
        var list = new List<(string G, double V)>();
        var bv = stateOwned ? .3 : .15;
        (string G, double T)? worst = null;
        foreach (var (g, rObj) in (JsObject)Tables.Get("RECIPE"))
        {
            var r = (JsObject)rObj!;
            if (!GoodOk(c, g)) continue;
            if (N(bp, g) < N(Row("GOODS", g), "p") * .8) continue;
            if (Js.Truthy(c.Get("sold")) && N(Obj(c, "sold"), g) < .9) continue;
            var sc = false;
            foreach (var (x, _) in Obj(r, "I"))
            {
                var fx = fill.Get(x);
                if (fx is not (null or JsUndefined) && Js.Num(fx) < .85) sc = true;
            }
            if (sc) continue;
            var m = FacMargin(state, c, g);
            var shortage = Js.Truthy(c.Get("impSh")) ? Or(Obj(c, "impSh").Get(g), 0) : 0;
            double ip = 1;
            foreach (var (x, _) in Obj(r, "I")) ip = Js.Max(ip, N(price, x) / N(Row("GOODS", x), "p"));
            var pi = N(price, g) / N(Row("GOODS", g), "p");
            var up = Upstream.Value.Contains(g);
            var pull = up ? 1 + Js.Min(3, Js.Max(0, pi - 1.1) * 3 + Js.Max(0, Tight(state, g) - 1.02) * 12) : 1;
            var v = Js.Min(2.5, m + shortage * .4) * pull * Js.Min(1, 1.5 / ip) / (1 + Get(_pipe, g) / (2 + Get(_lvg, g) * .15));
            if (v > bv)
            {
                list.Add((g, v));
                var tg = Tight(state, g);
                if (tg > 1.06 && up && Get(_pipe, g) < 1 + Get(_lvg, g) * .08 && (worst == null || tg > worst.Value.T)) worst = (g, tg);
            }
        }
        if (list.Count == 0) return null;
        if (worst != null && Helpers.Rng(state) < Js.Min(.8, (worst.Value.T - 1.04) * 4)) return worst.Value.G;
        double tw = 0;
        foreach (var x in list) tw += x.V * x.V;
        var rr = Helpers.Rng(state) * tw;
        foreach (var x in list)
        {
            rr -= x.V * x.V;
            if (rr <= 0) return x.G;
        }
        return list[^1].G;
    }

    /// <summary>counts(p): people by type (PTK order).</summary>
    public static JsObject Counts(JsObject p)
    {
        var n = new JsObject();
        foreach (var k in (List<object?>)Tables.Get("PTK")) n[(string)k!] = 0.0;
        foreach (var q in Items(p, "pops").Cast<JsObject>())
        {
            var t = Js.Str(q.Get("t"));
            n[t] = Js.Num(n.Get(t)) + N(q, "n");
        }
        return n;
    }

    /// <summary>accepted(c,cul).</summary>
    public static bool Accepted(JsObject c, object? cul) =>
        Js.StrictEquals(cul, c.Get("cul")) || Items(c, "acc").Any(a => Js.StrictEquals(a, cul));

    /// <summary>ruleShare(c,p): capital comes slower where most people are of a culture the state does not accept.</summary>
    public static double RuleShare(JsObject c, JsObject p)
    {
        double a = 0, n = 0;
        foreach (var q in Items(p, "pops").Cast<JsObject>())
        {
            n += N(q, "n");
            if (Accepted(c, q.Get("c"))) a += N(q, "n");
        }
        return n > 0 ? .4 + .6 * a / n : 1;
    }

    /// <summary>litCap(p): factory levels a province can staff from its literate people.</summary>
    public static double LitCap(JsObject p)
    {
        double l = 0, n = 0;
        foreach (var q in Items(p, "pops").Cast<JsObject>())
        {
            l += N(q, "lit") * N(q, "n");
            n += N(q, "n");
        }
        return n > 0 ? (n > 12000 ? 12000 * Math.Sqrt(n / 12000) : n) * (l / n) * Math.Sqrt(l / n / .7) * FacLit / FacWork : 0;
    }

    /// <summary>bestSite(c,g): the province with the most free craftsmen, rails and a mill of the same good.</summary>
    public static JsObject? BestSite(State state, JsObject c, string g)
    {
        JsObject? best = null;
        double bv = -1e9, l = 0, e = 0;
        var provs = Helpers.ProvsOf(state, (string)c["tag"]!);
        foreach (var p in provs)
            foreach (var f in Items(p, "factories").Cast<JsObject>())
            {
                l += N(f, "lv");
                var staff = p.Get("_staff");
                e += N(f, "lv") * (staff is null or JsUndefined ? 1 : Js.Num(staff));
            }
        if (l > 0 && e / l < .65) return null;
        foreach (var p in provs)
        {
            if (!Js.StrictEquals(p.Get("ctl"), p.Get("o")) || Js.StrictEquals(p.Get("col"), 0.0)) continue;
            var n = Js.Truthy(p.Get("_n")) ? Obj(p, "_n") : Counts(p);
            var lv = Helpers.Sum(Items(p, "factories").Cast<JsObject>(), f => N(f, "lv")) + Items(p, "build").Cast<JsObject>().Count(b => b["k"] as string == "fac");
            if (lv >= LitCap(p) * RuleShare(c, p)) continue;
            var free = N(n, "CRA") - lv * FacWork * .9 + (N(n, "FAR") + N(n, "LAB")) * .012;
            if (free < FacWork * .6) continue;
            var same = Items(p, "factories").Cast<JsObject>().Any(f => Js.StrictEquals(f.Get("g"), g));
            var v = free / 100 + N(p, "rail") * 3 + (same ? 2 : 0) - N(p, "un") / 10;
            if (v > bv) { bv = v; best = p; }
        }
        return best;
    }

    /// <summary>atWarWith(a,b): a and b share a war.</summary>
    public static bool AtWarWith(JsObject a, JsObject b)
    {
        var bw = Items(b, "war");
        return Items(a, "war").Any(w => bw.Any(x => Js.StrictEquals(x, w)));
    }

    /// <summary>foreignInvest(c): idle capital builds a mill in a friendly, capital-poor country, its sphere first.</summary>
    public static void ForeignInvest(State state, JsObject c)
    {
        if (!Js.Truthy(c.Get("civ")) || state.T % 3 != 0) return;
        var ctag = (string)c["tag"]!;
        double oi = 0;
        foreach (var p in Helpers.ProvsOf(state, ctag))
            foreach (var f in Items(p, "factories").Cast<JsObject>()) if (!Js.Truthy(f.Get("fo"))) oi += N(f, "lv");
        if (oi < 30) return;
        JsObject? best = null;
        double bv = 0;
        var nations = state.Nations;
        foreach (var tag in nations.Keys.ToList())
        {
            var t = (JsObject)nations[tag]!;
            if (tag == ctag || !Js.Truthy(t.Get("alive")) || !Js.Truthy(t.Get("civ")) || !Js.Truthy(t.Get("bp"))
                || N(Row("ECON", (string)t["econ"]!), "cap") <= 0 || AtWarWith(c, t)) continue;
            if (CivRamp(state, t) < 1 && Helpers.Rng(state) > CivRamp(state, t)) continue;
            var rel = Or(Obj(t, "rel").Get(ctag), 0);
            var sph = Js.StrictEquals(t.Get("sphere"), ctag);
            if (!sph && rel < -10) continue;
            if (Js.Truthy(t.Get("sphere")) && !sph) continue;
            double own = 0, fl = 0, bf = 0;
            foreach (var p in Helpers.ProvsOf(state, tag))
            {
                foreach (var f in Items(p, "factories").Cast<JsObject>())
                {
                    if (Js.Truthy(f.Get("fo"))) fl += N(f, "lv");
                    else own += N(f, "lv");
                }
                foreach (var b in Items(p, "build").Cast<JsObject>())
                    if (b["k"] as string == "fac")
                    {
                        bf++;
                        if (Js.Truthy(b.Get("fo"))) fl += 1;
                    }
            }
            if (own > oi * .5 || fl > 10 + own * 1.2 || bf >= 1 + Math.Floor(own / 25)) continue;
            var stat = Obj(t, "stat");
            var v = (sph ? 1.5 : 0) + (rel > 20 ? .3 : 0) + (N(t, "inv") < Fc ? .6 : 0) + Js.Min(1, Or(stat.Get("lit"), 0) * 2)
                + Js.Min(1, Or(stat.Get("pop"), 0) / 60000);
            if (v > bv) { bv = v; best = t; }
        }
        if (best == null) return;
        var g = BestGood(state, best);
        if (g == null) return;
        var pr = BestSite(state, best, g);
        if (pr == null) return;
        var nb = StartFactory(state, best, pr, g, false);
        nb["fo"] = ctag;
    }
}
