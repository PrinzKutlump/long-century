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
        return new JsObject { ["rows"] = rows, ["free"] = (double)free, ["treasury"] = Js.Num(c.Get("tr")) };
    }
}
