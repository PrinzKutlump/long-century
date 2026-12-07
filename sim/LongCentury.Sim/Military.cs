#nullable enable
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>
/// milDemand(c) (src/mil.js; GD9h4 #804): what the nation's armies and recruiting orders need each month, by good.
/// Also sets c._men, the men under arms as the JS does. Port first: every JS term and its order is kept.
/// </summary>
public static class Military
{
    static double Num(object? v) => Js.Num(v);

    /// <summary>Adds q to d[g] when the good is open to the nation and q is positive.</summary>
    private static void Add(JsObject c, JsObject d, string g, double q)
    {
        if (Investment.GoodOk(c, g) && q > 0) d[g] = Js.Or0(d.Get(g)) + q;
    }

    /// <summary>milDemand(c): army supplies and repairs, recruit orders, then the monthly average over 12 months.</summary>
    public static JsObject MilDemand(State state, JsObject c)
    {
        var d = new JsObject();
        var units = (JsObject)Tables.Get("UNITS");
        var men = Num(Tables.Get("MEN"));
        var total = 0.0;
        var war = ((List<object?>)c["war"]!).Count > 0;
        var sp = (JsObject)c["sp"]!;
        foreach (var ao in (List<object?>)state.G["armies"]!)
        {
            var a = (JsObject)ao!;
            if (!Js.StrictEquals(a.Get("o"), c.Get("tag")) || Js.Truthy(a.Get("reb"))) continue;
            foreach (var uo in (List<object?>)a["u"]!)
            {
                var u = (JsObject)uo!;
                var uk = (JsObject)units[Js.Str(u.Get("k"))]!;
                if (uk.Get("sup") is JsObject sup)
                    foreach (var (g, _) in sup)
                        Add(c, d, g, Num(sup[g]) * (war ? 1.6 : .6) * (.5 + .5 * Num(sp.Get("mil"))) * (Js.Truthy(uk.Get("land")) ? 12 : 6));
                if (Js.Truthy(uk.Get("land")) && !Js.Truthy(u.Get("mob"))) total += men * Num(u.Get("str"));
                if (Num(u.Get("str")) < 1 && uk.Get("cost") is JsObject cost)
                    foreach (var (g, _) in cost)
                        Add(c, d, g, Num(cost[g]) * System.Math.Min(.15, 1 - Num(u.Get("str"))) * 1.2);
            }
        }
        if (Js.Truthy(c.Get("recq")))
            foreach (var ro in (List<object?>)c["recq"]!)
            {
                var r = (JsObject)ro!;
                var rk = (JsObject)units[Js.Str(r.Get("k"))]!;
                if (r.Get("left") is JsObject left)
                    foreach (var (g, _) in left)
                        Add(c, d, g, System.Math.Min(Num(left[g]), Num(((JsObject)rk["cost"]!)[g]) * .6 + .01) * 12);
            }
        c["_men"] = total;
        foreach (var (g, _) in d) d[g] = Num(d[g]) / 12;
        return d;
    }
    public static JsObject RecruitmentCheck(State state, JsObject country, string kind, string provinceId)
    {
        var units = (JsObject)Tables.Get("UNITS")!;
        if (units[kind] is not JsObject unit) return RecruitmentResult(false, "Unknown unit.");
        var tech = unit.Get("tech");
        if (Js.Truthy(tech) && !Js.Truthy(((JsObject)country["tech"]!).Get(Js.Str(tech))))
            return RecruitmentResult(false, "We lack the technology.");

        var site = Helpers.P(state, provinceId);
        var tag = country.Get("tag");
        if (site is null || !Js.StrictEquals(site.Get("o"), tag) || !Js.StrictEquals(site.Get("ctl"), tag))
            return RecruitmentResult(false, "Requires a province under our control.");

        if (Js.Truthy(unit.Get("land")))
        {
            var soldiers = ((JsObject)country["stat"]!)["N"] as JsObject;
            var pool = Js.Or0(soldiers?.Get("SOL"));
            var queuedLand = 0;
            if (country["recq"] is List<object?> queue)
                foreach (var item in queue)
                {
                    var order = (JsObject)item!;
                    var queuedUnit = (JsObject)units[Js.Str(order.Get("k"))]!;
                    if (Js.Truthy(queuedUnit.Get("land"))) queuedLand++;
                }

            var men = Js.Or0(country.Get("_men")) + Num(Tables.Get("MEN")) * (queuedLand + 1);
            if (pool < men * .85)
                return RecruitmentResult(false, $"Not enough soldiers: the conscription pool is {Js.Str(Helpers.Round(pool))}k men.");
        }
        else
        {
            if (!Js.Truthy(site.Get("sea"))) return RecruitmentResult(false, "Ships need a port of our own.");
            if ((kind is "iron" or "cru" or "bb") && Js.Or0(site.Get("port")) < 2)
                return RecruitmentResult(false, "This ship needs a naval base of level 2.");
            if (kind == "bb" && Projects.Bxl(site, "dock") < 1)
                return RecruitmentResult(false, "Dreadnoughts need a dry dock.");
        }

        return new JsObject { ["ok"] = true };
    }

    public static JsObject Recruit(State state, JsObject country, string kind, string provinceId)
    {
        var check = RecruitmentCheck(state, country, kind, provinceId);
        if (!Js.Truthy(check.Get("ok"))) return check;

        var units = (JsObject)Tables.Get("UNITS")!;
        var unit = (JsObject)units[kind]!;
        var site = Helpers.P(state, provinceId)!;
        if (country["recq"] is not List<object?> queue)
        {
            queue = new List<object?>();
            country["recq"] = queue;
        }

        var arsenal = Projects.Bxl(site, "arsenal");
        var left = new JsObject();
        foreach (var (good, cost) in (JsObject)unit["cost"]!)
            left[good] = arsenal != 0 ? Num(cost) * (1 - .1 * arsenal) : cost;

        queue.Add(new JsObject { ["k"] = kind, ["pid"] = provinceId, ["left"] = left, ["ar"] = arsenal });
        return RecruitmentResult(true, $"{Js.Str(unit.Get("n"))} ordered at {Js.Str(site.Get("n"))}.");
    }

    private static JsObject RecruitmentResult(bool ok, string text) =>
        new() { ["ok"] = ok, ["txt"] = text };

}
