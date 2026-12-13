#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>diplomacy command payloads (DP0, B262): one dispatcher, so later diplomacy orders do not touch Commands.cs.</summary>
public static class DiplomacyOrders
{
    public static JsObject Apply(State state, JsObject country, JsObject command)
    {
        if (Js.Str(command.Get("action")) == "peace")
        {
            var war = War.WarOf(state, command.Get("war"));
            if (war is null) return Refuse("That war has already ended.");
            var keys = command.Get("keys") is List<object?> list
                ? list.Select(key => Js.Str(key)).ToList()
                : null;
            return Diplomacy.OfferPeace(state, war, Js.Str(command.Get("offer")), keys);
        }
        return Refuse("Unknown diplomacy order.");
    }

    private static JsObject Refuse(string text) => new() { ["ok"] = false, ["txt"] = text };
}
