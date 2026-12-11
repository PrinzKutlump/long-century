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
