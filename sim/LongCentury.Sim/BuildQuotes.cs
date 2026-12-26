#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>Prices for "Build in many places" (ledger B620). Read only: it must not change the state.</summary>
public static partial class Buildings
{
    /// <summary>For one kind ("rail" or a BLD key): every province of the nation, with its price at
    /// today's market and, for buildings, the game's own estimate (bldPay: net, val and its reason).
    /// Only for farm works is val a sum of money (extra crops at market price); for the rest it is the
    /// AI's ranking score. The game has no such figure for a railway, so its rows carry none.</summary>
    public static JsObject BuildQuotes(State state, JsObject c, string kind)
    {
        var rows = new JsObject();
        var rail = kind == "rail";
        var waiting = new HashSet<string>((c.Get("bq") as List<object?>)?.OfType<JsObject>()
            .Where(o => Js.StrictEquals(o.Get("b"), kind)).Select(o => Js.Str(o.Get("p"))) ?? []);
        foreach (var p in Helpers.ProvsOf(state, Js.Str(c.Get("tag"))))
        {
            var id = Js.Str(p.Get("id"));
            var can = rail ? RailCan(c, p) : BldCan(state, c, p, kind);
            var row = new JsObject { ["name"] = Js.Str(p.Get("n")) };
            rows[id] = row;
            if (!Js.Truthy(can.Get("ok"))) row["why"] = Js.Str(can.Get("why"));
            else if (waiting.Contains(id)) row["why"] = "Already in the queue.";
            else if (rail) row["cost"] = BldMoney(state, Projects.RailCost());
            else
            {
                var pay = BldPay(state, c, p, kind);
                row["cost"] = pay["cost"];
                row["net"] = pay["net"];
                row["val"] = pay["val"];
                row["gain"] = pay["why"];
            }
        }
        var free = rail ? rows.Count : System.Math.Max(0, BuildSlots(state, c) - BldActive(state, c));
        return new JsObject { ["rows"] = rows, ["free"] = (double)free, ["treasury"] = Js.Num(c.Get("tr")),
            ["effect"] = rail ? "Railways lift output and the supply limit."
                : Js.Str(Projects.Row("BLD", kind).Get("d")) };
    }

    /// <summary>O4: one row per province of the nation for a mill of this good: the price at today's
    /// market, or the reason it cannot be built there. Factories take no building slot. Read only.</summary>
    public static JsObject FactoryQuotes(State state, JsObject c, string good)
    {
        var materials = Projects.BuildCost();
        var premium = Projects.FacPrem(c);
        foreach (var key in materials.Keys)
            materials[key] = Helpers.Round(Js.Num(materials[key]) * premium);
        var rows = new JsObject();
        foreach (var p in Helpers.ProvsOf(state, Js.Str(c.Get("tag"))))
        {
            var row = new JsObject { ["name"] = Js.Str(p.Get("n")) };
            var can = FactoryCan(c, p, good);
            if (!Js.Truthy(can.Get("ok"))) row["why"] = Js.Str(can.Get("why"));
            else row["cost"] = BldMoney(state, materials);
            rows[Js.Str(p.Get("id"))] = row;
        }
        return new JsObject { ["rows"] = rows, ["free"] = (double)rows.Count, ["treasury"] = Js.Num(c.Get("tr")),
            ["effect"] = "Makes " + Js.Str(GoodsRow(good).Get("n")).ToLowerInvariant() + " from " + Inputs(good) + "." };
    }

    /// <summary>O4: every great work, done and out of reach included, with its effect, its months and
    /// its fixed total price, or the reason it is not open. Per nation, not per province. Read only.</summary>
    public static JsObject GreatWorkQuotes(State state, JsObject c)
    {
        var rows = new JsObject();
        foreach (var w in Tables.List("GW").OfType<JsObject>())
        {
            var st = GwState(state, c, w);
            var row = new JsObject
            {
                ["name"] = Js.Str(w.Get("n")),
                ["effect"] = Js.Str(w.Get("d")),
                ["months"] = Js.Num(w.Get("m")),
            };
            if (st == "ok") row["cost"] = Js.Num(w.Get("cost"));
            else row["why"] = GwWhy(w, st);
            rows[Js.Str(w.Get("id"))] = row;
        }
        return new JsObject { ["rows"] = rows, ["treasury"] = Js.Num(c.Get("tr")) };
    }

    /// <summary>O4: the kinds the build page can quote: rail and every building, every factory good and
    /// every great work, in table order.</summary>
    public static JsObject QuoteKinds()
    {
        var buildings = new List<object?> { "rail" };
        buildings.AddRange(((JsObject)Tables.Get("BLD")).Keys);
        var factories = new List<object?>(((JsObject)Tables.Get("RECIPE")).Keys);
        var works = new List<object?>();
        foreach (var w in Tables.List("GW").OfType<JsObject>()) works.Add(Js.Str(w.Get("id")));
        return new JsObject { ["buildings"] = buildings, ["factories"] = factories, ["works"] = works };
    }

    /// <summary>The inputs of a mill of this good as text: "a", "a and b", "a, b and c", in table order.</summary>
    private static string Inputs(string good)
    {
        var names = ((JsObject)RecipeRow(good)["I"]!).Keys
            .Select(input => Js.Str(GoodsRow(input).Get("n")).ToLowerInvariant()).ToList();
        return names.Count switch
        {
            0 => "",
            1 => names[0],
            2 => names[0] + " and " + names[1],
            _ => string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1],
        };
    }
}
