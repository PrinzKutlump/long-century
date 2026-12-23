#nullable enable
using System;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Commands
{
    /// <summary>B606: the old Military page's own orders (src/ui6.js thmove, nsmis, nsmove, rdest).</summary>
    private static JsObject ForceOrder(State state, JsObject country, JsObject command)
    {
        var tag = Js.Str(country.Get("tag"));
        var from = command.Get("from") as string;
        var to = command.Get("to") as string;
        var regions = (JsObject)Tables.Get("REGION");
        var seas = (JsObject)Tables.Get("SEAREG");
        // The old page ran thSync before any of these (src/ui6.js).
        if (Js.Str(command.Get("kind")) is "thmove" or "navmove") Theatre.Synchronize(state);
        switch (Js.Str(command.Get("kind")))
        {
            case "rdest":
                var dest = command.Get("region") as string ?? "";
                if (dest != "" && dest != "res" && !regions.ContainsKey(dest)) return Refuse("Unknown theatre region.");
                country["rdest"] = dest;
                return Done("New brigades will join there.");
            case "thmove":
                if (from is null || to is null || (from != "res" && !regions.ContainsKey(from)) ||
                    (to != "res" && !regions.ContainsKey(to))) return Refuse("Unknown theatre region.");
                var want = new JsObject();
                foreach (var kind in new[] { "inf", "cav", "art" }) want[kind] = Math.Max(0, Js.Or0(command.Get(kind)));
                var sent = Theatre.Transfer(state, tag, from, to, want);
                if (!Js.Truthy(sent.Get("ok"))) return Refuse(Js.Str(sent.Get("txt")));
                return Done($"{Js.Str(sent.Get("n"))} brigades on the way.");
            case "navmove":
                if (from is null || to is null || !seas.ContainsKey(from) || !seas.ContainsKey(to))
                    return Refuse("Unknown sea.");
                var sailed = Theatre.TransferFleet(state, tag, from, to, Js.Or0(command.Get("n")));
                if (!Js.Truthy(sailed.Get("ok"))) return Refuse(Js.Str(sailed.Get("txt")));
                return Done($"{Js.Str(sailed.Get("n"))} ships sail.");
            default:
                var sea = command.Get("region") as string;
                var mission = command.Get("mission") as string;
                if (sea is null || !seas.ContainsKey(sea) || mission is null ||
                    !new[] { "port", "blockade", "patrol", "seek", "landing" }.Contains(mission))
                    return Refuse("Unknown mission.");
                var station = Theatre.GetStation(state, tag, sea, make: true)!;
                station["m"] = mission;
                station["tg"] = command.Get("target") as string ?? "";
                return Done("The fleet has its orders.");
        }

        static JsObject Done(string text) => new() { ["ok"] = true, ["txt"] = text };
    }
}
