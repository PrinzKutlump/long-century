#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>Factory checks: facCan and the building helpers shared with the main file (src/build.js 236-248).</summary>
public static partial class Buildings
{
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

    internal static string? OkWhy(JsObject p, string k) => k switch
    {
        "port" => Js.Truthy(p.Get("sea")) ? null : "Needs a coast.",
        "irr" => Js.Truthy(p.Get("farm")) ? null : "Needs farmland.",
        "minew" => Js.Truthy(p.Get("mine")) ? null : "Needs a mine.",
        _ => null,
    };

    internal static string? ChkWhy(State state, JsObject c, JsObject p, string k)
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

    internal static IEnumerable<JsObject> Factories(JsObject p) =>
        ((List<object?>)p["factories"]!).OfType<JsObject>();

    internal static double PopAvg(JsObject p, string field)
    {
        double a = 0, n = 0;
        foreach (var q in ((List<object?>)p["pops"]!).OfType<JsObject>())
        {
            a += Js.Num(q.Get(field)) * Js.Num(q.Get("n"));
            n += Js.Num(q.Get("n"));
        }
        return n > 0 ? a / n : 0;
    }

    internal static string NeedT(string id)
    {
        var name = Js.Str(Tables.List("TECHS").OfType<JsObject>()
            .First(t => Js.StrictEquals(t.Get("id"), id)).Get("n"));
        return "Needs " + (name.StartsWith("The ", StringComparison.Ordinal) ? "the " + name[4..] : name) + ".";
    }

    internal static JsObject Fail(string why) => new() { ["ok"] = false, ["why"] = why };
}
