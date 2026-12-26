#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// AI budget and building (GD16b #1064): aiBudget, aiMonth and aiBuild from src/ai.js lines 3-17. Port first: the same
/// short-circuit order, so the rng draws (aiBuild) and the tax, spending and tariff steps match the JS one for one.
/// The factory checks (#1096) and the site picker (#1114) are already ported in Projects.cs and Investment.cs.
/// </summary>
public static class Ai
{
    /// <summary>aiBudget(c): the monthly budget. A rich state builds; a state deep in debt trims the military first.</summary>
    public static void AiBudget(State state, JsObject c, Func<JsObject, JsObject> aiOrder)
    {
        var st = Obj(c, "stat");
        // A state whose interest eats a third of its income and still runs a deficit gives up on its creditors, now and then.
        if (Js.Num(c.Get("debt")) > 0 && Js.Or0(st.Get("interest")) > (Js.Truthy(st.Get("inc")) ? N(st, "inc") : 1) * .3
            && Js.Or0(st.Get("net")) + Js.Or0(c.Get("_works")) < 0 && Js.Num(c.Get("insol")) > 0 && Helpers.Rng(state) < .08)
            Money.DefaultDebt(state, c, true);
        var inc = Math.Max(1, Js.Or0(st.Get("inc")));
        var net = Js.Or0(st.Get("net")) + Js.Or0(c.Get("_works")); // works are a choice, not a shortfall to tax for
        var broke = MoneyRules.Broke(state, c);
        var cushion = N(c, "tr") / inc;
        var want = cushion < 3 ? inc * .06 : cushion > 8 ? -inc * .1 : 0;
        var gap = net - want;
        var tax = Items(c, "tax");
        var sp = Obj(c, "sp");
        var step = Helpers.Clamp(Math.Abs(gap) / inc * .15, .005, .03);
        if (cushion > 6 && !broke) AiBuild(state, c, aiOrder);
        var trade = Js.Str(c.Get("trade"));
        var tmin = trade == "prot" ? (Js.Truthy(c.Get("civ")) ? .25 : .12) : 0;
        var tmax = N(Projects.Row("TRADE", trade), "max");
        if (N(c, "tariff") < tmin) c["tariff"] = Helpers.R2(Math.Min(tmin, N(c, "tariff") + .02));
        else if (gap > 0 && cushion > 18 && N(c, "tariff") > tmin) c["tariff"] = Helpers.R2(Math.Max(tmin, N(c, "tariff") - .01));
        else if (gap < 0 && cushion < 4 && N(c, "tariff") < tmax) c["tariff"] = Helpers.R2(Math.Min(tmax, N(c, "tariff") + .01));
        if (N(c, "tariff") > tmax) c["tariff"] = tmax;
        if (gap < 0)
        {
            if (N(c, "debt") > inc * 12 && N(sp, "mil") > .35) sp["mil"] = Math.Max(.35, N(sp, "mil") - step);
            else if (At(tax, 2) < .65) tax[2] = Math.Min(.65, At(tax, 2) + step);
            else if (At(tax, 1) < .5) tax[1] = Math.Min(.5, At(tax, 1) + step);
            else if (At(tax, 0) < .45) tax[0] = Math.Min(.45, At(tax, 0) + step);
            else if (N(sp, "edu") > .3) sp["edu"] = N(sp, "edu") - step;
            else if (N(sp, "adm") > .4) sp["adm"] = N(sp, "adm") - step;
            else if (N(sp, "mil") > .3) sp["mil"] = N(sp, "mil") - step;
        }
        else if (gap > 0)
        {
            if (At(tax, 0) > 0) tax[0] = Math.Max(0, At(tax, 0) - step);
            else if (!broke && N(sp, "edu") < 1) sp["edu"] = N(sp, "edu") + step;
            else if (!broke && N(sp, "adm") < 1) sp["adm"] = N(sp, "adm") + step;
            else if (At(tax, 1) > 0) tax[1] = Math.Max(0, At(tax, 1) - step);
            else if (!broke && N(sp, "mil") < 1) sp["mil"] = N(sp, "mil") + step;
            else if (At(tax, 2) > 0) tax[2] = Math.Max(0, At(tax, 2) - step);
        }
        foreach (var key in sp.Keys.ToList()) sp[key] = Helpers.R2(N(sp, key));
        for (var i = 0; i < 3; i++) tax[i] = Helpers.R2(At(tax, i));
    }

    /// <summary>aiMonth(): every living AI nation takes its budget month, in G.c order.</summary>
    public static void AiMonth(State state, Func<JsObject, JsObject> aiOrder)
    {
        foreach (var (_, value) in state.Nations)
        {
            var c = (JsObject)value!;
            if (!Js.Truthy(c.Get("alive")) || !Js.Truthy(c.Get("ai"))) continue;
            AiBudget(state, c, aiOrder);
        }
    }

    /// <summary>aiBuild(c): a rich state builds a railway, upgrades a state mill, or starts a factory.</summary>
    public static void AiBuild(State state, JsObject c, Func<JsObject, JsObject> aiOrder)
    {
        var ps = Helpers.ProvsOf(state, Js.Str(c.Get("tag")))
            .Where(p => Js.StrictEquals(p.Get("ctl"), p.Get("o")) && Js.Truthy(p.Get("col"))).ToList();
        double busy = 0;
        foreach (var p in ps) busy += Items(p, "build").Count(b => !Js.StrictEquals(((JsObject)b!).Get("k"), "bld"));
        if (busy >= Math.Min(10, 2 + Math.Floor(ps.Count / 4.0))) return;
        var railMax = Buildings.RailMax(c);
        JsObject? best = null;
        double bv = 0;
        foreach (var p in ps)
        {
            if (Js.Num(p.Get("rail")) >= railMax || HasBuild(p, "rail")) continue;
            var value = (N(p, "pop") / 1000 + Helpers.Sum(Items(p, "factories").Cast<JsObject>(), f => N(f, "lv")) * 2
                + (Js.Truthy(p.Get("mine")) ? 3 : 0)) / (1 + N(p, "rail"));
            if (value > bv) { bv = value; best = p; }
        }
        if (best != null && N(c, "tr") > Js.Num(Projects.RailCost().Get("timber")) * 4 &&
            Js.Truthy(aiOrder(new JsObject { ["kind"] = "rail", ["province"] = best.Get("id") }).Get("ok"))) return;
        var econ = Projects.Row("ECON", Js.Str(c.Get("econ")));
        var tight = state.G.Get("tight") as JsObject;
        var tightMachinery = Js.Truthy(tight) && Js.Truthy(tight!.Get("machinery")) ? Js.Num(tight.Get("machinery")) : 1;
        if (N(econ, "build") > 0 && Js.Truthy(c.Get("civ")) && N(c, "tr") > Investment.Fc * 2
            && !(N(Obj(c, "fill"), "machinery") < .9) && tightMachinery < 1.08 && !ps.Any(p => HasBuild(p, "upg")))
        {
            foreach (var p in ps)
                foreach (var f in Items(p, "factories").Cast<JsObject>())
                    if (Js.StrictEquals(f.Get("own"), "state") && Projects.UpgCan(c, p, f) && Js.StrictEquals(f.Get("loss"), 0.0))
                    {
                        Projects.StartUpgrade(state, c, p, f, true);
                        return;
                    }
        }
        if (Js.Truthy(c.Get("civ")) && Js.Or0(Obj(c, "stat").Get("lit")) > .3
            && N(c, "tr") > Investment.Fc * 3 * Projects.FacPrem(c)
            && (N(econ, "build") > 0 || Helpers.Rng(state) < .5)
            && (Investment.CivRamp(state, c) >= 1 || Helpers.Rng(state) < Investment.CivRamp(state, c)))
        {
            var good = Investment.BestGood(state, c, true);
            if (good != null)
            {
                var site = Investment.BestSite(state, c, good);
                if (site != null) aiOrder(new JsObject { ["kind"] = "factory", ["province"] = site.Get("id"), ["good"] = good });
            }
        }
    }

    private static bool HasBuild(JsObject p, string kind) =>
        Items(p, "build").Any(b => Js.StrictEquals(((JsObject)b!).Get("k"), kind));

    private static double At(List<object?> list, int index) => Js.Num(list[index]);
    private static double N(JsObject o, string key) => Js.Num(o.Get(key));
    private static JsObject Obj(JsObject o, string key) => (JsObject)o[key]!;
    private static List<object?> Items(JsObject o, string key) => (List<object?>)o[key]!;
}
