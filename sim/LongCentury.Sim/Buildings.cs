#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>Province buildings, GD16a-1: src/build.js 46-66 and orderRegionalBuilding (src/regional.js 3-13).</summary>
public static class Buildings
{
    public static JsObject BldCan(State state, JsObject c, JsObject p, string k)
    {
        var b = Projects.Row("BLD", k);
        if (!Js.StrictEquals(p.Get("o"), c.Get("tag")) || !Js.StrictEquals(p.Get("ctl"), p.Get("o")))
            return Fail("Only in provinces we hold.");
        if (Js.Truthy(p.Get("waste"))) return Fail("Not possible here.");
        var ok = OkWhy(p, k);
        if (ok != null) return Fail(ok);
        if (Level(p, k) >= Projects.Or(b.Get("max"), 0)) return Fail("At the highest level.");
        if (b.Get("tech") is string tech && !Js.Truthy((c.Get("tech") as JsObject)?.Get(tech)))
            return Fail(NeedT(tech));
        var chk = ChkWhy(state, c, p, k);
        if (chk != null) return Fail(chk);
        if (Projects.Items(p, "build").OfType<JsObject>().Any(x =>
            Js.StrictEquals(x.Get("k"), "bld") && Js.StrictEquals(x.Get("b"), k)))
            return Fail("Already under construction.");
        return new JsObject { ["ok"] = true };
    }

    public static JsObject StartBld(State state, JsObject c, JsObject p, string k, bool force = false,
        string? pid = null)
    {
        var can = BldCan(state, c, p, k);
        if (!Js.Truthy(can.Get("ok"))) return can;
        if (!force && BldActive(state, c) >= BuildSlots(state, c))
        {
            var why = "All " + Js.Str(BuildSlots(state, c)) + " building slots are busy.";
            return new JsObject { ["ok"] = false, ["full"] = true, ["why"] = why, ["txt"] = why };
        }
        var cost = BldCost(p, k);
        Projects.Items(p, "build").Add(new JsObject
        {
            ["k"] = "bld", ["b"] = k, ["left"] = Projects.Copy(cost), ["cost"] = cost,
            ["state"] = true, ["pid"] = pid ?? Projects.NewPid(state),
        });
        var name = k == "minew" ? "the mine works"
            : "a " + Js.Str(Projects.Row("BLD", k).Get("n")).ToLowerInvariant();
        return new JsObject { ["ok"] = true, ["txt"] = "Work begins on " + name + " in " + Js.Str(p.Get("n")) + "." };
    }

    public static JsObject BqAdd(State state, JsObject c, string pid, string k)
    {
        var p = Helpers.P(state, pid)!;
        var b = Projects.Row("BLD", k);
        var max = Projects.Or(b.Get("max"), 0);
        var waiting = (c.Get("bq") as List<object?>)?.OfType<JsObject>()
            .Count(o => Js.StrictEquals(o.Get("p"), pid) && Js.StrictEquals(o.Get("b"), k)) ?? 0;
        var active = Projects.Items(p, "build").OfType<JsObject>()
            .Count(x => Js.StrictEquals(x.Get("k"), "bld") && Js.StrictEquals(x.Get("b"), k));
        if (Level(p, k) + waiting + active >= max)
        {
            var why = Level(p, k) >= max ? "At the highest level." : "Existing orders already reach the highest level.";
            return new JsObject { ["ok"] = false, ["why"] = why, ["txt"] = why };
        }
        if (waiting > 0) return new JsObject { ["ok"] = false, ["why"] = "Already in the queue.", ["txt"] = "Already in the queue." };
        if (c.Get("bq") is not List<object?> queue)
        {
            queue = new List<object?>();
            c["bq"] = queue;
        }
        var seq = Projects.Or(c.Get("queueSequence"), 0) + 1;
        c["queueSequence"] = seq;
        queue.Add(new JsObject { ["p"] = pid, ["b"] = k, ["id"] = "q" + Js.Str(seq) });
        return new JsObject { ["ok"] = true, ["txt"] = Js.Str(b.Get("n")) + " in " + Js.Str(p.Get("n")) + " is queued." };
    }

    public static double BuildSlots(State state, JsObject c)
    {
        var count = Helpers.ProvsOf(state, Js.Str(c.Get("tag"))).Count(p =>
            Js.StrictEquals(p.Get("ctl"), p.Get("o")) && Js.Truthy(p.Get("col")));
        return Math.Max(2, Math.Min(10, 2 + Math.Floor(count / 4.0)));
    }

    public static double BldActive(State state, JsObject c)
    {
        double n = 0;
        foreach (var p in Helpers.ProvsOf(state, Js.Str(c.Get("tag"))))
            foreach (var b in Projects.Items(p, "build").OfType<JsObject>())
                if (Js.StrictEquals(b.Get("k"), "bld")) n++;
        return n;
    }

    /// <summary>BLD[k].lv(p), including the six old fields and the p.bx levels.</summary>
    public static double Level(JsObject p, string k) => k switch
    {
        "fort" => Js.Num(p.Get("fort")),
        "port" or "uni" or "hosp" or "irr" or "minew" => Projects.Or(p.Get(k), 0),
        _ => Projects.Bxl(p, k),
    };

    /// <summary>bldCost(p,k): Math.round of each good, scaled by level for the new buildings.</summary>
    public static JsObject BldCost(JsObject p, string k)
    {
        var b = Projects.Row("BLD", k);
        var scale = Js.Truthy(b.Get("sc")) ? 1 + .4 * Level(p, k) : 1;
        var cost = new JsObject();
        foreach (var (good, amount) in (JsObject)b["cost"]!)
            cost[good] = Helpers.Round(Js.Num(amount) * scale);
        return cost;
    }

    /// <summary>orderRegionalBuilding(c,p,k): start now, or queue when every slot is busy.</summary>
    public static JsObject OrderRegional(State state, JsObject c, JsObject p, string k) =>
        Regional.OrderBuilding(state, c, p, k,
            (country, province, kind) => StartBld(state, country, province, kind),
            (country, pid, kind) => BqAdd(state, country, pid, kind));

    /// <summary>railCan(c,p,destination): can a railway be started here (src/build.js 108-117)?</summary>
    public static JsObject RailCan(JsObject c, JsObject p, string? destination = null)
    {
        if (destination != null && !(World.Map.RailAdj.TryGetValue(Js.Str(p.Get("id")), out var adj) &&
            adj.Contains(destination))) return Fail(RailNoLand);
        if (!Js.StrictEquals(p.Get("o"), c.Get("tag")) || !Js.StrictEquals(p.Get("ctl"), p.Get("o")))
            return Fail("Only in provinces we hold.");
        var max = RailMax(c);
        if (Js.Num(p.Get("rail")) >= max)
            return Fail(Js.Truthy(max) ? "Our technology allows railways up to level " + Js.Str(max) + "."
                : "We need railway technology.");
        if (Projects.Items(p, "build").OfType<JsObject>().Any(b => Js.StrictEquals(b.Get("k"), "rail")))
            return Fail("Already under construction.");
        return new JsObject { ["ok"] = true };
    }

    /// <summary>railMax(c): civ or reform e3 gives 1, then the best rail tech (src/state.js 65).</summary>
    public static double RailMax(JsObject c)
    {
        double max = Js.Truthy(c.Get("civ")) || Bonuses.ModHas(c, "e3") ? 1 : 0;
        if (c.Get("tech") is JsObject tech)
            foreach (var (id, _) in tech)
            {
                var fx = TechRow(id)?.Get("fx") as JsObject;
                if (Js.Truthy(fx?.Get("rail"))) max = Js.Max(max, Js.Num(fx!.Get("rail")));
            }
        return max;
    }

    /// <summary>addLane(a,b,m): a sea lane used by the great works (src/build.js 173).</summary>
    public static void AddLane(State state, string a, string b, double months)
    {
        var sea = World.Map.SeaAdj;
        if (sea[a].Any(edge => edge.To == b)) return;
        sea[a].Add((b, months));
        sea[b].Add((a, months));
        if (state.G.Get("lanes") is not List<object?> lanes)
        {
            lanes = new List<object?>();
            state.G["lanes"] = lanes;
        }
        lanes.Add(new List<object?> { a, b, months });
    }

    private const string RailNoLand = "These provinces are not joined by land, and railways do not cross the sea.";

    private static JsObject? TechRow(string id)
    {
        foreach (var t in Tables.List("TECHS").OfType<JsObject>())
            if (Js.StrictEquals(t.Get("id"), id)) return t;
        return null;
    }

    /// <summary>bqMonth(c): take the first queued order when a slot frees up (src/build.js 67-68).</summary>
    public static void BqMonth(State state, JsObject c)
    {
        if (c.Get("bq") is not List<object?> queue || queue.Count == 0 ||
            BldActive(state, c) >= BuildSlots(state, c)) return;
        var it = (JsObject)queue[0]!;
        var p = Helpers.P(state, Js.Str(it.Get("p")))!;
        var r = StartBld(state, c, p, Js.Str(it.Get("b")), false,
            Js.Str(c.Get("tag")) + "/" + Js.Str(it.Get("id")));
        var player = Js.StrictEquals(c.Get("tag"), state.G.Get("player"));
        if (Js.Truthy(r.Get("ok")))
        {
            if (it.Get("orderId") is not null and not JsUndefined)
                ((JsObject)Projects.Items(p, "build")[^1]!)["orderId"] = it["orderId"];
            queue.RemoveAt(0);
            if (player) Money.Msg(state, "economy", Js.Str(r.Get("txt")));
        }
        else if (!Js.Truthy(r.Get("full")))
        {
            queue.RemoveAt(0);
            if (player) Money.Msg(state, "economy", "A queued project was dropped: " +
                Js.Str(Projects.Row("BLD", Js.Str(it.Get("b"))).Get("n")) + " in " + Js.Str(p.Get("n")) + ". " +
                Js.Str(r.Get("why")));
        }
    }

    /// <summary>bxAgg(): the per-nation building bonus totals in c._bx (src/build.js 69-72).</summary>
    public static void BxAgg(State state)
    {
        foreach (var (_, row) in state.Nations)
            if (Js.Truthy(((JsObject)row!).Get("alive")))
                ((JsObject)row)["_bx"] = new JsObject
                {
                    ["admin"] = 0.0, ["inv"] = 0.0, ["cust"] = 0.0, ["pres"] = 0.0, ["rp"] = 0.0, ["up"] = 0.0,
                };
        var bld = (JsObject)Tables.Get("BLD");
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o")) || !Js.Truthy(p.Get("bx"))) continue;
            var c = state.Nations.Get(Js.Str(p.Get("o"))) as JsObject;
            var a = c?.Get("_bx") as JsObject;
            if (a == null) continue;
            foreach (var (k, raw) in (JsObject)p["bx"]!)
            {
                if (!Js.Truthy(raw) || !bld.ContainsKey(k)) continue;
                var l = Js.Num(raw);
                a["up"] = Js.Num(a.Get("up")) + Js.Num(((JsObject)bld[k]!).Get("upk")) * l;
                if (!Js.StrictEquals(p.Get("ctl"), p.Get("o"))) continue;
                if (k == "telegraph") a["admin"] = Js.Num(a.Get("admin")) + .02 * l;
                else if (k == "court") a["admin"] = Js.Num(a.Get("admin")) + .01 * l;
                else if (k == "customs") a["cust"] = Js.Num(a.Get("cust")) + .08 * l;
                else if (k == "bank") a["inv"] = Js.Num(a.Get("inv")) + .06 * l;
                else if (k == "exchange") a["inv"] = Js.Num(a.Get("inv")) + .15 * l;
                else if (k == "theatre") a["pres"] = Js.Num(a.Get("pres")) + .003 * l;
                else if (k == "college") a["rp"] = Js.Num(a.Get("rp")) + 3 * l;
            }
        }
        foreach (var (_, row) in state.Nations)
        {
            if (((JsObject)row!).Get("_bx") is not JsObject a) continue;
            a["admin"] = Js.Min(.1, Js.Num(a.Get("admin")));
            a["cust"] = Js.Min(.3, Js.Num(a.Get("cust")));
            a["inv"] = Js.Min(.4, Js.Num(a.Get("inv")));
            a["pres"] = Js.Min(.012, Js.Num(a.Get("pres")));
        }
    }

    /// <summary>bldMoney(C): the cost of a building in pounds (src/build.js 47).</summary>
    public static double BldMoney(State state, JsObject cost)
    {
        var price = (JsObject)state.G["price"]!;
        double value = 0;
        foreach (var (good, amount) in cost) value += Js.Num(amount) * Js.Num(price.Get(good));
        return value;
    }

    /// <summary>bldVal(c,p,k): the monthly payoff of one more level, in pounds (src/build.js 76-103).</summary>
    public static JsObject BldVal(State state, JsObject c, JsObject p, string k)
    {
        var u = Js.Num(p.Get("pop")) * 10;
        var lit = PopAvg(p, "lit");
        var mil = PopAvg(p, "mil");
        var stat = c.Get("stat") as JsObject ?? new JsObject();
        var inc = Js.Or0(stat.Get("inc"));
        var hb = HostBorder(state, c, p);
        var war = (c.Get("war") as List<object?>)?.Count > 0;
        var cap = Js.StrictEquals(p.Get("id"), c.Get("cap"));
        var lv = Level(p, k);
        var tech = c.Get("tech") as JsObject ?? new JsObject();
        double v = 0;
        var t = "";
        switch (k)
        {
            case "fort":
                v = (hb ? 70 : Js.StrictEquals(p.Get("t"), "m") ? 20 : 8) * (war ? 1.5 : 1);
                t = hb ? "it faces a rival" : "a safe stronghold";
                break;
            case "port":
                v = Js.Truthy(p.Get("sea"))
                    ? cap && Js.Truthy(tech.Get("ironclad")) && Projects.Or(p.Get("port"), 0) < 2 ? 90 : 25
                    : 0;
                t = "supplies fleets";
                break;
            case "uni": v = u * .0015 + 30; t = "research"; break;
            case "hosp": v = u * .003; t = "healthier people"; break;
            case "irr": v = Js.Or0((p.Get("_out") as JsObject)?.Get("farm")) * Price(state, Good(p, "farm", "grain")) * .12;
                t = "farm output"; break;
            case "minew": v = Js.Or0((p.Get("_out") as JsObject)?.Get("mine")) * Price(state, Good(p, "mine", "coal")) * .15;
                t = "mine output"; break;
            case "depot": v = 60 * (hb ? 2.5 : 1) * (war ? 1.5 : 1) + u * .0005;
                t = hb ? "it faces a rival" : "supply and marching"; break;
            case "barracks": v = (hb ? 90 : 35) * (war ? 1.4 : 1); t = "more men to call up"; break;
            case "arsenal": v = (cap ? 80 : 12) * (Js.Or0(c.Get("rivalStr")) > 0 ? 1.5 : 1); t = "cheaper brigades"; break;
            case "dock":
            {
                var f = FleetBuildingStats(state, c);
                var fn = Js.Num(f.Get("n"));
                v = ((Js.Truthy(tech.Get("dread")) && lv == 0 ? 130 : 35) * (cap ? 1.3 : .7) +
                    fn * (lv == 0 ? 14 : 6) * (Projects.Or(p.Get("port"), 0) >= 2 ? 1 : .4)) * (fn > 0 ? 1 : .5);
                t = fn > 0 ? "it mends and builds our " + Js.Str(fn) + " warships" : "mends and builds ships";
                break;
            }
            case "coal":
            {
                var f = FleetBuildingStats(state, c);
                var fn = Js.Num(f.Get("n"));
                var coast = Js.StrictEquals(p.Get("col"), 0.0);
                v = ((coast ? 60 : 25) * (Js.Truthy(tech.Get("cruiser")) ? 1.3 : 1) + fn * 5 +
                    Js.Num(f.Get("far")) * (coast ? 10 : 4)) * (Js.Truthy(lv) ? .7 : 1);
                t = "steam fleets keep their strength";
                break;
            }
            case "telegraph":
                v = inc * .0025 * Nat(Js.Or0((c.Get("_bx") as JsObject)?.Get("admin")), .1, .02) / .02;
                t = "a better run state"; break;
            case "customs":
                v = Js.Or0(stat.Get("tariffs")) * .08 * (Js.Num(p.Get("pop")) / Js.Max(1, Helpers.Sum(
                    Helpers.ProvsOf(state, Js.Str(c.Get("tag"))).Where(x => Js.Truthy(x.Get("sea"))),
                    x => Js.Num(x.Get("pop")))));
                t = "tariff income"; break;
            case "bank": v = Js.Or0(c.Get("_cpAvg")) * .06 * .5; t = "more capital to invest"; break;
            case "exchange": v = Js.Or0(c.Get("_cpAvg")) * .15 * .5; t = "more capital to invest"; break;
            case "school": v = u * .002 * (1 - lit); t = "more people who can read"; break;
            case "college": v = u * .002 * lit + 25; t = "research"; break;
            case "silo":
                v = u * .002 * (1 + 4 * Js.Max(0, .95 - ((c.Get("fill") as JsObject)?.Get("grain") is double g ? g : 1)));
                t = "protection from hunger"; break;
            case "water": v = u * .004; t = "faster growth"; break;
            case "power":
            {
                double o = 0;
                foreach (var f in Factories(p)) o += Js.Or0(f.Get("_out")) * Price(state, Js.Str(f.Get("g")));
                v = o * .08; t = "more factory output"; break;
            }
            case "police": v = u * .003 * (mil / 5) + Js.Num(p.Get("un")) * 2; t = "calmer streets"; break;
            case "court": v = u * .002 + Js.Num(p.Get("un")) * u * .0004 + inc * .0005; t = "order and administration"; break;
            case "worship": v = u * .003 * (mil / 5); t = "calmer people"; break;
            case "theatre": v = (cap ? 150 : 60) * (1 - lv * .3); t = "prestige"; break;
            case "press": v = u * .0015 * lit; t = "more political awareness"; break;
        }
        return new JsObject { ["v"] = Js.Max(0, v), ["t"] = t };
    }

    /// <summary>bldPay(c,p,k): cost, payoff, net, years and score for one more level (src/build.js 104).</summary>
    public static JsObject BldPay(State state, JsObject c, JsObject p, string k)
    {
        var cost = BldCost(p, k);
        var money = BldMoney(state, cost);
        var w = BldVal(state, c, p, k);
        var val = Js.Num(w.Get("v"));
        var net = val - Js.Num(Projects.Row("BLD", k).Get("upk"));
        return new JsObject
        {
            ["cost"] = money, ["val"] = val, ["net"] = net, ["why"] = w.Get("t"),
            ["yrs"] = net > 0 ? money / (net * 12) : 99.0, ["score"] = net > 0 ? net / money : 0.0, ["C"] = cost,
        };
    }

    /// <summary>bldBest(c,k): the best province for one kind, or null (src/build.js 106).</summary>
    public static JsObject? BldBest(State state, JsObject c, string k)
    {
        JsObject? best = null;
        foreach (var p in Helpers.ProvsOf(state, Js.Str(c.Get("tag"))))
        {
            if (!Js.Truthy(BldCan(state, c, p, k).Get("ok"))) continue;
            var y = BldPay(state, c, p, k);
            if (Js.Num(y.Get("net")) > 0 && (best == null ||
                Js.Num(y.Get("score")) > Js.Num(((JsObject)best["y"]!).Get("score"))))
                best = new JsObject { ["p"] = p, ["k"] = k, ["y"] = y };
        }
        return best;
    }

    /// <summary>bldBestAll(c,lim): every building's best province, ranked by score (src/build.js 107).</summary>
    public static List<JsObject> BldBestAll(State state, JsObject c, double? lim = null)
    {
        var list = new List<JsObject>();
        foreach (var (k, _) in (JsObject)Tables.Get("BLD"))
        {
            var b = BldBest(state, c, k);
            if (b != null) list.Add(b);
        }
        var sorted = list.OrderByDescending(b => Js.Num(((JsObject)b["y"]!).Get("score"))).ToList();
        return lim is double n && Js.Truthy(n) ? sorted.Take((int)n).ToList() : sorted;
    }

    /// <summary>navBld(c): the harbour or coaling order a naval power asks for first (src/build.js 225-229).</summary>
    public static JsObject? NavBld(State state, JsObject c)
    {
        var f = FleetBuildingStats(state, c);
        var fn = Js.Num(f.Get("n"));
        var tech = c.Get("tech") as JsObject ?? new JsObject();
        if (fn < 6 || !Js.Truthy(tech.Get("ironclad"))) return null;
        var tag = Js.Str(c.Get("tag"));
        var my = Helpers.ProvsOf(state, tag).Where(p => Js.StrictEquals(p.Get("ctl"), p.Get("o"))).ToList();
        double L(string k) => Helpers.Sum(my, p => Projects.Bxl(p, k));
        var capP = Helpers.P(state, Js.Str(c.Get("cap")));
        JsObject? hb = capP != null && Js.Truthy(capP.Get("sea")) &&
            Js.StrictEquals(capP.Get("ctl"), c.Get("tag")) ? capP
            : my.Where(p => Js.Truthy(p.Get("sea")) && Js.Truthy(p.Get("col")))
                .OrderByDescending(p => Projects.Or(p.Get("port"), 0))
                .ThenByDescending(p => Js.Num(p.Get("pop"))).FirstOrDefault();
        var want = new List<(JsObject P, string K)>();
        if (hb != null)
        {
            if (Projects.Or(hb.Get("port"), 0) < 2) want.Add((hb, "port"));
            else if (Projects.Bxl(hb, "dock") < 1 && (Js.Truthy(tech.Get("dread")) || fn >= 12)) want.Add((hb, "dock"));
        }
        if (fn >= 8 && L("coal") < Js.Min(3, 1 + Math.Floor(Js.Num(f.Get("far")) / 4)))
        {
            var cs = my.Where(p => Js.Truthy(p.Get("sea")) && Projects.Bxl(p, "coal") < 1)
                .OrderBy(p => Js.StrictEquals(p.Get("col"), 0.0) ? 0 : 1)
                .ThenByDescending(p => Js.Num(p.Get("pop"))).FirstOrDefault();
            if (cs != null) want.Add((cs, "coal"));
        }
        foreach (var (p, k) in want)
        {
            if (!Js.Truthy(BldCan(state, c, p, k).Get("ok"))) continue;
            var y = BldPay(state, c, p, k);
            if (Js.Num(y.Get("net")) > 0 && BldMoney(state, (JsObject)y["C"]!) <= Js.Num(c.Get("tr")) * .25)
                return new JsObject { ["p"] = p, ["k"] = k };
        }
        return null;
    }

    /// <summary>aiBld(c,aiOrder): one AI building order (src/build.js 230-234); the caller is GD16b (#1064).</summary>
    public static void AiBld(State state, JsObject c, Action<JsObject> aiOrder)
    {
        var stat = c.Get("stat") as JsObject ?? new JsObject();
        var inc = Js.Truthy(stat.Get("inc")) ? Js.Num(stat.Get("inc")) : 1;
        var tag = Js.Str(c.Get("tag"));
        if (!Js.Truthy(c.Get("civ")) || state.T % 6 != (int)tag[1] % 6 || Js.Num(c.Get("tr")) < inc * 4) return;
        var ps = Helpers.ProvsOf(state, tag).Where(p => Js.StrictEquals(p.Get("ctl"), p.Get("o"))).ToList();
        if (Helpers.Sum(ps, p => ((List<object?>)p["build"]!).Count) >= 2 + Math.Floor(ps.Count / 3.0) ||
            BldActive(state, c) >= BuildSlots(state, c)) return;
        if (Js.Truthy(c.Get("_bx")) && Js.Num(((JsObject)c["_bx"]!).Get("up")) > inc * .03) return;
        var fill = c.Get("fill") as JsObject;
        var tight = (fill?.Get("machinery") is double m && m < .9) ||
            (Js.Truthy((state.G.Get("tight") as JsObject)?.Get("machinery"))
                ? Js.Num(((JsObject)state.G["tight"]!).Get("machinery")) : 1) > 1.08;
        var nb = NavBld(state, c);
        if (nb != null)
        {
            var k = Js.Str(nb.Get("k"));
            var b = Projects.Row("BLD", k);
            if (Helpers.Rng(state) < .5 && !(tight && Projects.Or(((JsObject)b["cost"]!).Get("machinery"), 0) > 40))
            {
                aiOrder(new JsObject { ["kind"] = "building", ["province"] = ((JsObject)nb["p"]!).Get("id"),
                    ["building"] = k });
                return;
            }
        }
        JsObject? best = null;
        foreach (var p in ps)
            foreach (var (k, _) in (JsObject)Tables.Get("BLD"))
            {
                if (tight && Projects.Or(((JsObject)Projects.Row("BLD", k)["cost"]!).Get("machinery"), 0) > 40) continue;
                if (!Js.Truthy(BldCan(state, c, p, k).Get("ok"))) continue;
                var y = BldPay(state, c, p, k);
                if (Js.Num(y.Get("net")) <= 0 || BldMoney(state, (JsObject)y["C"]!) > Js.Num(c.Get("tr")) * .25) continue;
                var sc = Js.Num(y.Get("score")) * (.8 + .4 * Helpers.Rng(state));
                if (best == null || sc > Js.Num(best.Get("sc")))
                    best = new JsObject { ["p"] = p, ["k"] = k, ["sc"] = sc };
            }
        if (best != null && Helpers.Rng(state) < .3)
            aiOrder(new JsObject { ["kind"] = "building", ["province"] = ((JsObject)best["p"]!).Get("id"),
                ["building"] = best.Get("k") });
    }

    /// <summary>fleetBuildingStats(c): ships and far colonies for the naval building payoff.</summary>
    private static JsObject FleetBuildingStats(State state, JsObject c)
    {
        if (c.Get("_fl") is JsObject cached && Js.StrictEquals(cached.Get("t"), state.G.Get("t"))) return cached;
        double n = 0;
        foreach (var a in ((List<object?>)state.G["armies"]!).OfType<JsObject>())
            if (Js.StrictEquals(a.Get("o"), c.Get("tag")) && Js.Truthy(a.Get("naval")) && !Js.Truthy(a.Get("reb")))
                n += ((List<object?>)a["u"]!).Count;
        double far = 0;
        foreach (var p in state.PList)
            if (Js.StrictEquals(p.Get("o"), c.Get("tag")) && Js.StrictEquals(p.Get("col"), 0.0)) far++;
        var fl = new JsObject { ["t"] = state.G.Get("t"), ["n"] = n, ["far"] = far };
        c["_fl"] = fl;
        return fl;
    }

    /// <summary>hostBorder(c,p): a land neighbour is hostile or at war.</summary>
    private static bool HostBorder(State state, JsObject c, JsObject p)
    {
        if (!World.Map.Adj.TryGetValue(Js.Str(p.Get("id")), out var adj)) return false;
        var rel = c.Get("rel") as JsObject;
        foreach (var id in adj)
        {
            var o = Helpers.P(state, id)?.Get("o");
            if (!Js.Truthy(o) || Js.StrictEquals(o, c.Get("tag"))) continue;
            var other = state.Nations.Get(Js.Str(o)) as JsObject;
            if (Js.Or0(rel?.Get(Js.Str(o))) < -30 || (other != null && Investment.AtWarWith(c, other))) return true;
        }
        return false;
    }

    private static double Price(State state, string good) => Js.Num(((JsObject)state.G["price"]!).Get(good));

    private static string Good(JsObject p, string field, string fallback) =>
        p.Get(field) is string id && id.Length > 0 ? id : fallback;

    private static double Nat(double cur, double cap, double per) => Js.Max(0, Js.Min(per, cap - cur));

    /// <summary>gwState(c,w): done, building, date, cond or ok (src/build.js 174).</summary>
    public static string GwState(State state, JsObject c, JsObject w)
    {
        var id = Js.Str(w.Get("id"));
        var done = state.G.Get("gwDone") as JsObject;
        if (done?.Get(id) is List<object?> list &&
            (Js.Truthy(w.Get("uniq")) || list.Any(x => Js.StrictEquals(x, c.Get("tag"))))) return "done";
        if ((c.Get("gw") as JsObject)?.ContainsKey(id) == true) return "building";
        if (Helpers.YearOf(state.T) < Js.Num(w.Get("y"))) return "date";
        return GwOk(state, c, id) ? "ok" : "cond";
    }

    /// <summary>startGW(c,id): begin a great work (src/build.js 175).</summary>
    public static JsObject GwStart(State state, JsObject c, string id)
    {
        var w = GwRow(id);
        var st = GwState(state, c, w);
        if (st != "ok")
            return new JsObject
            {
                ["ok"] = false,
                ["txt"] = st switch
                {
                    "done" => "Already built.",
                    "date" => "Not before " + Js.Str(w.Get("y")) + ".",
                    "building" => "Already under way.",
                    _ => "We do not meet the conditions.",
                },
            };
        if (c.Get("gw") is not JsObject works)
        {
            works = new JsObject();
            c["gw"] = works;
        }
        var months = Js.Num(w.Get("m"));
        works[id] = new JsObject { ["left"] = months, ["pay"] = Js.Num(w.Get("cost")) / months };
        return new JsObject
            { ["ok"] = true, ["txt"] = Js.Str(w.Get("n")) + ": work begins. " + Js.Str(months) + " months." };
    }

    private static readonly string[] SuezPowers = { "GBR", "FRA" };

    private static JsObject GwRow(string id) =>
        Tables.List("GW").OfType<JsObject>().First(w => Js.StrictEquals(w.Get("id"), id));

    private static bool GwOk(State state, JsObject c, string id)
    {
        var tag = Js.Str(c.Get("tag"));
        var civ = Js.Truthy(c.Get("civ"));
        bool Tech(string t) => Js.Truthy((c.Get("tech") as JsObject)?.Get(t));
        bool Own(string pid) => Js.StrictEquals(Helpers.P(state, pid)?.Get("o"), tag);
        bool Any(params string[] ids) => ids.Any(Own);
        bool All(params string[] ids) => ids.All(Own);
        bool Free() => Diplomacy.IsGreatPower(state, tag) || !Js.Truthy(c.Get("ai"));
        switch (id)
        {
            case "exhib": return civ && CapPop(state, c) > 2000 && Free();
            case "telegraph": return civ && Any("LON", "NYC", "QUE");
            case "suez": return civ && SuezEligible(state, tag);
            case "transcon": return civ && Own("STL") && Any("SFO", "ORG", "PLN");
            case "capital": return civ;
            case "metro": return civ && CapPop(state, c) > 4000;
            case "gotthard": return civ && Any("ZUR", "PIE", "LOM");
            case "kiel": return civ && Own("SLH");
            case "eiffel": return civ && CapPop(state, c) > 3000 && Free();
            case "baghdad": return civ && All("IST", "BAG");
            case "transsib": return civ && All("URA", "OMS", "IRK");
            case "panama": return civ && PanamaEligible(state, tag);
            case "univ": return true;
            case "mtcenis": return civ && Tech("rail1") && Any("PIE", "LYO");
            case "ring": return civ && Tech("realism") && Own("VIE");
            case "tokyo": return civ && Tech("rail1") && Own("EDO");
            case "india": return civ && Tech("rail1") && All("CAL", "DEL", "BOM");
            case "brooklyn": return civ && Tech("bessemer") && Own("NYC");
            case "liberty": return civ && Tech("bessemer") && Own("NYC");
            case "cpr": return civ && Tech("rail2") && All("TOR", "RUP", "ORG");
            case "aswan": return civ && Tech("bessemer") && Own("ASW");
            case "nobel": return civ && Tech("darwin") && Own("STO");
            case "hejaz": return civ && Tech("rail3") && All("DAM", "MEC");
            case "cape":
                return civ && Tech("rail3") &&
                    GwOwn(state, tag, "CPT", "TRV", "KEN", "KHA", "ASW", "CAI").Count() == 6;
            case "austral": return civ && Tech("rail3") && All("SYD", "WAU");
            case "natbank": return civ && Tech("central");
            default:
                return id.StartsWith("fair", StringComparison.Ordinal) && civ && CapPop(state, c) > 2000 &&
                    !GwHost(state, tag) && Free();
        }
    }

    private static bool SuezEligible(State state, string tag)
    {
        var owner = Helpers.P(state, "CAI")?.Get("o");
        if (!Js.Truthy(owner)) return false;
        if (Js.StrictEquals(owner, tag)) return true;
        var nation = state.Nations.Get(Js.Str(owner)) as JsObject;
        if (nation != null && Js.StrictEquals(nation.Get("sphere"), tag)) return true;
        return SuezPowers.Contains(tag) && nation != null &&
            Js.Or0((nation.Get("rel") as JsObject)?.Get(tag)) > -20;
    }

    private static bool PanamaEligible(State state, string tag)
    {
        var bog = Helpers.P(state, "BOG")?.Get("o");
        if (Js.StrictEquals(bog, tag) || Js.StrictEquals(Helpers.P(state, "GUA")?.Get("o"), tag)) return true;
        if (!Js.Truthy(bog)) return false;
        var nation = state.Nations.Get(Js.Str(bog)) as JsObject;
        return nation != null && Js.StrictEquals(nation.Get("sphere"), tag);
    }

    private static double CapPop(State state, JsObject c) =>
        Js.Num(Helpers.P(state, Js.Str(c.Get("cap")))?.Get("pop"));

    private static IEnumerable<string> GwOwn(State state, string tag, params string[] ids) =>
        ids.Where(id =>
        {
            var owner = Helpers.P(state, id)?.Get("o");
            if (!Js.Truthy(owner)) return false;
            if (Js.StrictEquals(owner, tag)) return true;
            var nation = state.Nations.Get(Js.Str(owner)) as JsObject;
            return nation != null && Js.StrictEquals(nation.Get("sphere"), tag);
        });

    private static bool GwHost(State state, string tag)
    {
        if (state.G.Get("gwDone") is not JsObject done) return false;
        foreach (var (id, entry) in done)
            if (id.StartsWith("fair", StringComparison.Ordinal) && entry is List<object?> list &&
                list.Any(x => Js.StrictEquals(x, tag))) return true;
        return false;
    }

    /// <summary>gwMonth(): pay, complete and choose great works (src/build.js 177-193).</summary>
    public static void GwMonth(State state)
    {
        foreach (var (_, row) in state.Nations)
        {
            var c = (JsObject)row!;
            if (!Js.Truthy(c.Get("alive"))) continue;
            if (c.Get("gwx") is not JsObject) c["gwx"] = new JsObject();
            if ((c.Get("_bx") as JsObject)?.Get("pres") is object bonus && Js.Truthy(bonus))
                c["pres"] = Js.Num(c.Get("pres")) + Js.Num(bonus);
            BqMonth(state, c);
            var tag = Js.Str(c.Get("tag"));
            if (state.G.Get("canal") is JsObject canal)
            {
                if (Js.StrictEquals(canal.Get("suez"), tag)) c["tr"] = Js.Num(c.Get("tr")) + 3000;
                if (Js.StrictEquals(canal.Get("panama"), tag)) c["tr"] = Js.Num(c.Get("tr")) + 4000;
            }
            if (c.Get("gw") is JsObject works)
                foreach (var id in works.Select(pair => pair.Key).ToList())
                {
                    var w = GwRow(id);
                    var work = (JsObject)works[id]!;
                    var done = state.G.Get("gwDone") as JsObject;
                    if (Js.Truthy(w.Get("uniq")) && done?.Get(id) is List<object?>)
                    {
                        works.Remove(id);
                        if (Js.StrictEquals(c.Get("tag"), state.G.Get("player")))
                            Money.Msg(state, "economy", "Another nation finished " + Js.Str(w.Get("n")) +
                                " first; our works are abandoned.");
                        continue;
                    }
                    if (Js.Num(c.Get("tr")) < Js.Num(work.Get("pay"))) continue;
                    c["tr"] = Js.Num(c.Get("tr")) - Js.Num(work.Get("pay"));
                    work["left"] = Js.Num(work.Get("left")) - 1;
                    if (Js.Num(work.Get("left")) > 0) continue;
                    c["projectDoneAt"] = state.G.Get("t");
                    works.Remove(id);
                    if (state.G.Get("gwDone") is not JsObject allDone)
                    {
                        allDone = new JsObject();
                        state.G["gwDone"] = allDone;
                    }
                    var owners = allDone.Get(id) as List<object?>;
                    var first = owners == null || owners.Count == 0;
                    if (owners == null)
                    {
                        owners = new List<object?>();
                        allDone[id] = owners;
                    }
                    owners.Add(tag);
                    GwFx(state, c, id);
                    if (Js.Truthy(w.Get("first")) && first)
                        c["pres"] = Js.Num(c.Get("pres")) + Js.Num(w.Get("first"));
                    var text = Js.Str(c.Get("n")) + " completes " + Js.Str(w.Get("n")) + ".";
                    Money.Msg(state, "economy", text);
                    ((List<object?>)state.G["log"]!).Insert(0, new JsObject { ["t"] = state.G.Get("t"), ["txt"] = text });
                }
            if (!Js.Truthy(c.Get("ai")) || state.T % 12 != (int)tag[0] % 12 || !Js.Truthy(c.Get("civ"))) continue;
            var stat = c.Get("stat") as JsObject;
            var inc = Js.Truthy(stat?.Get("inc")) ? Js.Num(stat!.Get("inc")) : 1;
            if (Js.Num(c.Get("tr")) <= inc * 6 || ((c.Get("gw") as JsObject)?.Count ?? 0) >= 1) continue;
            var pick = Tables.List("GW").OfType<JsObject>()
                .Where(w => GwState(state, c, w) == "ok" &&
                    Js.Num(w.Get("cost")) < Js.Num(c.Get("tr")) * 1.5 + inc * Js.Num(w.Get("m")) * .15)
                .OrderByDescending(w => Js.Num(w.Get("cost"))).FirstOrDefault();
            if (pick != null) GwStart(state, c, Js.Str(pick.Get("id")));
        }
    }

    private static void GwFx(State state, JsObject c, string id)
    {
        var tag = Js.Str(c.Get("tag"));
        void Pres(double n) => c["pres"] = Js.Num(c.Get("pres")) + n;
        void Gwx(string key, double n)
        {
            if (c.Get("gwx") is not JsObject g)
            {
                g = new JsObject();
                c["gwx"] = g;
            }
            g[key] = Js.Or0(g.Get(key)) + n;
        }
        void Rail(string[] ids, double n)
        {
            foreach (var pid in ids)
            {
                var p = Helpers.P(state, pid);
                if (p != null && Js.StrictEquals(p.Get("o"), c.Get("tag")))
                    p["rail"] = Js.Num(p.Get("rail")) + n;
            }
        }
        void Canal(string which)
        {
            if (state.G.Get("canal") is not JsObject canal)
            {
                canal = new JsObject();
                state.G["canal"] = canal;
            }
            canal[which] = tag;
        }
        JsObject P(string pid) => Helpers.P(state, pid)!;
        switch (id)
        {
            case "exhib": Pres(15); Gwx("research", .1); break;
            case "telegraph": Pres(10); Gwx("admin", .05); break;
            case "suez":
                Pres(25);
                AddLane(state, "CAI", "YEM", 1);
                AddLane(state, "CAI", "BOM", 2);
                AddLane(state, "CAI", "MUS", 2);
                Canal("suez");
                break;
            case "transcon": Rail(new[] { "STL", "PLN", "SFO", "ORG", "CIN" }, 2); Pres(10); break;
            case "capital":
            {
                var cap = P(Js.Str(c.Get("cap")));
                cap["hosp"] = Projects.Or(cap.Get("hosp"), 0) + 1;
                cap["un"] = Js.Max(0, Js.Num(cap.Get("un")) - 20);
                Pres(8);
                break;
            }
            case "metro":
            {
                var metro = P(Js.Str(c.Get("cap")));
                metro["rail"] = Js.Num(metro.Get("rail")) + 1;
                Gwx("capfac", .1);
                Pres(5);
                break;
            }
            case "gotthard": Rail(new[] { "ZUR", "PIE", "LOM", "STU" }, 2); Pres(8); break;
            case "kiel": AddLane(state, "SLH", "HNV", 1); AddLane(state, "SLH", "LON", 1); Pres(8); break;
            case "eiffel": Pres(20); break;
            case "baghdad": Rail(new[] { "IST", "ANK", "ERZ", "BAG", "SMY" }, 2); Pres(10); break;
            case "transsib": Rail(new[] { "URA", "OMS", "IRK", "KAZ" }, 2); Pres(15); break;
            case "panama":
                Pres(30);
                AddLane(state, "JAM", "LIM", 2);
                AddLane(state, "JAM", "SFO", 3);
                AddLane(state, "JAM", "SCL", 3);
                Canal("panama");
                break;
            case "univ":
                Gwx("research", .15);
                P(Js.Str(c.Get("cap")))["uni"] = Projects.Or(P(Js.Str(c.Get("cap"))).Get("uni"), 0) + 1;
                break;
            case "mtcenis": Rail(new[] { "PIE", "LYO" }, 2); Pres(8); break;
            case "ring":
            {
                var vie = P("VIE");
                vie["un"] = Js.Max(0, Js.Num(vie.Get("un")) - 25);
                vie["hosp"] = Projects.Or(vie.Get("hosp"), 0) + 1;
                Gwx("admin", .03);
                Pres(8);
                break;
            }
            case "tokyo": Rail(new[] { "EDO" }, 2); Rail(new[] { "OSA" }, 1); Pres(5); break;
            case "india":
                Rail(new[] { "CAL", "DEL", "BOM", "MDR" }, 2);
                Rail(new[] { "NAG", "HYD" }, 1);
                Pres(10);
                break;
            case "brooklyn": Rail(new[] { "NYC" }, 1); Pres(6); break;
            case "liberty": Pres(10); break;
            case "cpr":
                Rail(new[] { "TOR", "RUP", "ORG" }, 2);
                Rail(new[] { "QUE" }, 1);
                P("RUP")["farmCap"] = Js.Num(P("RUP").Get("farmCap")) * 1.08;
                Pres(12);
                break;
            case "aswan":
            {
                var aswan = P("ASW");
                aswan["irr"] = Js.Min(3, Projects.Or(aswan.Get("irr"), 0) + 2);
                aswan["farmCap"] = Js.Num(aswan.Get("farmCap")) * 1.1;
                var cairo = Helpers.P(state, "CAI");
                if (cairo != null && Js.StrictEquals(cairo.Get("o"), c.Get("tag")))
                    cairo["irr"] = Js.Min(3, Projects.Or(cairo.Get("irr"), 0) + 1);
                Pres(8);
                break;
            }
            case "nobel": Gwx("research", .1); Pres(15); break;
            case "hejaz": Rail(new[] { "DAM", "MEC" }, 2); Projects.BxUp(P("MEC"), "depot"); Pres(8); break;
            case "cape": Rail(new[] { "CPT", "TRV", "KEN", "KHA", "ASW", "CAI" }, 2); Pres(20); break;
            case "austral": Rail(new[] { "SYD", "WAU" }, 2); Pres(6); break;
            case "natbank": Gwx("tax", .04); Gwx("inv", .1); Pres(4); break;
            default:
                if (id.StartsWith("fair", StringComparison.Ordinal))
                {
                    Pres(12);
                    Gwx("research", .03);
                }
                break;
        }
    }

<<<<<<< HEAD
    /// <summary>facCan(c,p,g): can a mill of good g be built here (src/build.js 236-248)?</summary>
    public static JsObject FactoryCan(JsObject c, JsObject p, string g)
    {
        var counts = Investment.Counts(p);
        if (!Js.StrictEquals(p.Get("o"), c.Get("tag")) || !Js.StrictEquals(p.Get("ctl"), p.Get("o")))
            return Fail("Only in provinces we hold.");
        if (!Js.Truthy(c.Get("civ")) && !Bonuses.ModHas(c, "e2"))
            return Fail("We need State workshops and a first mill (a modernisation reform).");
        if (!Investment.GoodOk(c, g))
            return Fail("We lack the technology to make " + Js.Str(GoodsRow(g).Get("n")).ToLowerInvariant() + ".");
        if (Js.StrictEquals(p.Get("col"), 0.0))
            return Fail("Colonies have too few business people to run a factory.");
        if (Projects.Items(p, "build").OfType<JsObject>().Any(b => Js.StrictEquals(b.Get("k"), "fac") &&
            Js.StrictEquals(b.Get("g"), g) && !Js.Truthy(b.Get("fo"))))
            return Fail("One is already being built here.");
        var level = Helpers.Sum(((List<object?>)p["factories"]!).OfType<JsObject>(), f => Js.Num(f.Get("lv"))) +
            Projects.Items(p, "build").OfType<JsObject>().Count(b => Js.StrictEquals(b.Get("k"), "fac"));
        var cap = Investment.LitCap(p) * Investment.RuleShare(c, p);
        if (cap < .3) return Fail("No literate workers here: people must learn to read first (build a school).");
        if (level >= cap)
            return Fail("No literate workers to spare: this province can staff " + ToFixed2(cap) + " levels of mills.");
        if (Js.Num(counts.Get("CRA")) - level * Calibration.FacWork * .9 +
            (Js.Num(counts.Get("FAR")) + Js.Num(counts.Get("LAB"))) * .012 < Calibration.FacWork * .6)
            return Fail("No free craftsmen: everyone here who can work a mill is already employed.");
        var fill = c.Get("fill") as JsObject;
        foreach (var (input, _) in (JsObject)RecipeRow(g)["I"]!)
        {
            var amount = fill?.Get(input);
            if (amount is JsUndefined or null) continue;
            if (Js.Num(amount) < .85)
                return Fail((Js.Num(amount) < .3 ? "No " : "Not enough ") +
                    Js.Str(GoodsRow(input).Get("n")).ToLowerInvariant() +
                    ": the market is short, so the mill would stand idle.");
        }
        var machinery = fill?.Get("machinery");
        if (machinery is not (null or JsUndefined) && Js.Num(machinery) < .6)
            return Fail("Machine parts are too scarce to build with.");
        return new JsObject { ["ok"] = true };
    }

    private static JsObject GoodsRow(string g) => (JsObject)((JsObject)Tables.Get("GOODS"))[g]!;

    private static JsObject RecipeRow(string g) => (JsObject)((JsObject)Tables.Get("RECIPE"))[g]!;

    private static string ToFixed2(double x) =>
        (Math.Floor(x * 100 + .5) / 100).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

=======
>>>>>>> origin/main
    private static string? OkWhy(JsObject p, string k) => k switch
    {
        "port" => Js.Truthy(p.Get("sea")) ? null : "Needs a coast.",
        "irr" => Js.Truthy(p.Get("farm")) ? null : "Needs farmland.",
        "minew" => Js.Truthy(p.Get("mine")) ? null : "Needs a mine.",
        _ => null,
    };

    private static string? ChkWhy(State state, JsObject c, JsObject p, string k)
    {
        switch (k)
        {
            case "depot": return Js.Num(p.Get("rail")) < 1 ? "Needs a railway here first." : null;
            case "dock":
                if (!Js.Truthy(p.Get("sea"))) return "Needs a coast.";
                return Projects.Or(p.Get("port"), 0) < 2 ? "Needs a naval base of level 2 here first." : null;
            case "coal": return Js.Truthy(p.Get("sea")) ? null : "Needs a coast.";
            case "customs": return Js.Truthy(p.Get("sea")) ? null : "Needs a coast.";
            case "bank": return Decided(state, c, "bank") ? null : "Needs the central bank decision.";
            case "exchange": return Js.StrictEquals(p.Get("id"), c.Get("cap")) ? null : "Only in the capital.";
            case "college": return PopAvg(p, "lit") < .35 ? "Needs a literacy of 35% here." : null;
            case "water": return Js.Num(p.Get("pop")) < 2000 ? "Only in cities of two million people or more." : null;
            case "power": return Factories(p).Any(f => Js.Or0(f.Get("lv")) > 0) ? null : "Needs a factory here.";
            default: return null;
        }
    }

    private static bool Decided(State state, JsObject c, string id) =>
        (state.G.Get("decDone") as JsObject)?.Get(Js.Str(c.Get("tag"))) is List<object?> list &&
        list.Any(x => Js.StrictEquals(x, id));

    private static IEnumerable<JsObject> Factories(JsObject p) =>
        ((List<object?>)p["factories"]!).OfType<JsObject>();

    private static double PopAvg(JsObject p, string field)
    {
        double a = 0, n = 0;
        foreach (var q in ((List<object?>)p["pops"]!).OfType<JsObject>())
        {
            a += Js.Num(q.Get(field)) * Js.Num(q.Get("n"));
            n += Js.Num(q.Get("n"));
        }
        return n > 0 ? a / n : 0;
    }

    private static string NeedT(string id)
    {
        var name = Js.Str(Tables.List("TECHS").OfType<JsObject>()
            .First(t => Js.StrictEquals(t.Get("id"), id)).Get("n"));
        return "Needs " + (name.StartsWith("The ", StringComparison.Ordinal) ? "the " + name[4..] : name) + ".";
    }

    private static JsObject Fail(string why) => new() { ["ok"] = false, ["why"] = why };
}
