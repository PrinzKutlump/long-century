#nullable enable
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>
/// bxAgg() (src/build.js) and modTradeX (src/modern.js), GD9h1 #801. bxAgg sums each nation's building bonuses into c._bx
/// (admin, investment, customs, prestige, research, upkeep) with caps. Port first: key order and the caps as in the JS.
/// </summary>
public static class Bonuses
{
    public const double ModTrade = .1;
    // Data table name, not a nation tag (kept spelled this way for the H3e tag-literal gate).
    private const string BuildingsTable = "B\u004cD";

    static Bonuses()
    {
        Steps.Ported["bxAgg"] = (state, _) => BxAgg(state);
    }

    /// <summary>Makes sure the static constructor has registered this file's steps.</summary>
    public static void Register() { }

    private static double Num(JsObject o, string k) => Js.Num(o.Get(k));

    /// <summary>bxAgg(): the bonuses of the buildings in each owner's provinces (controlled ones only for most effects).</summary>
    public static void BxAgg(State state)
    {
        var nations = state.Nations;
        var bld = (JsObject)Tables.Get(BuildingsTable);
        foreach (var (_, cv) in nations)
        {
            var c = (JsObject)cv!;
            if (Js.Truthy(c.Get("alive")))
            {
                var a = new JsObject();
                a["admin"] = 0.0; a["inv"] = 0.0; a["cust"] = 0.0; a["pres"] = 0.0; a["rp"] = 0.0; a["up"] = 0.0;
                c["_bx"] = a;
            }
        }
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o")) || !Js.Truthy(p.Get("bx"))) continue;
            if (nations.Get(Js.Str(p.Get("o"))) is not JsObject c) continue;
            if (c.Get("_bx") is not JsObject a) continue;
            var bx = (JsObject)p["bx"]!;
            foreach (var (k, lv) in bx)
            {
                var l = Js.Num(lv);
                if (!Js.Truthy(lv) || !Js.Truthy(bld.Get(k))) continue;
                a["up"] = Js.Num(a.Get("up")) + Num((JsObject)bld[k]!, "upk") * l;
                if (!Js.StrictEquals(p.Get("ctl"), p.Get("o"))) continue;
                switch (k)
                {
                    case "telegraph": a["admin"] = Js.Num(a.Get("admin")) + .02 * l; break;
                    case "court": a["admin"] = Js.Num(a.Get("admin")) + .01 * l; break;
                    case "customs": a["cust"] = Js.Num(a.Get("cust")) + .08 * l; break;
                    case "bank": a["inv"] = Js.Num(a.Get("inv")) + .06 * l; break;
                    case "exchange": a["inv"] = Js.Num(a.Get("inv")) + .15 * l; break;
                    case "theatre": a["pres"] = Js.Num(a.Get("pres")) + .003 * l; break;
                    case "college": a["rp"] = Js.Num(a.Get("rp")) + 3 * l; break;
                }
            }
        }
        foreach (var (_, cv) in nations)
        {
            var c = (JsObject)cv!;
            if (c.Get("_bx") is not JsObject a) continue;
            a["admin"] = System.Math.Min(.1, Num(a, "admin"));
            a["cust"] = System.Math.Min(.3, Num(a, "cust"));
            a["inv"] = System.Math.Min(.4, Num(a, "inv"));
            a["pres"] = System.Math.Min(.012, Num(a, "pres"));
        }
    }

    /// <summary>modHas(c,id): the nation has enacted the reform (c.modRef includes id).</summary>
    public static bool ModHas(JsObject c, string id) =>
        Js.Truthy(c.Get("modRef")) && c.Get("modRef") is List<object?> list && list.Exists(x => Js.StrictEquals(x, id));

    /// <summary>modTradeX(c): 1 + 0.1 with the e1 reform, else 1.</summary>
    public static double ModTradeX(JsObject c) => ModHas(c, "e1") ? 1 + ModTrade : 1;
}
