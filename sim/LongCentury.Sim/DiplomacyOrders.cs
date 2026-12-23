#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>diplomacy command payloads (DP0-DP1, B262): one dispatcher, so later diplomacy orders do not touch Commands.cs.</summary>
public static class DiplomacyOrders
{
    public static JsObject Apply(State state, JsObject country, JsObject command)
    {
        var action = Js.Str(command.Get("action"));
        if (action == "peace")
        {
            var war = War.WarOf(state, command.Get("war"));
            if (war is null) return Refuse("That war has already ended.");
            var keys = command.Get("keys") is List<object?> list
                ? list.Select(key => Js.Str(key)).ToList()
                : null;
            return Diplomacy.OfferPeace(state, war, Js.Str(command.Get("offer")), keys);
        }
        return action switch
        {
            "allyAsk" => WithTarget(state, command, target => Diplomacy.AllianceAsk(state, country, target)),
            "ally" => WithTarget(state, command, target => Diplomacy.Ally(state, country, target)),
            "unally" => WithTarget(state, command, target => Diplomacy.EndAlliance(state, country, target)),
            "guarAsk" => WithTarget(state, command, target => Diplomacy.GuaranteeAsk(state, country, target)),
            "guaranteeCan" => WithTarget(state, command, target => Diplomacy.CanGuarantee(state, country, target)),
            "unguar" => WithTarget(state, command, target =>
            {
                Diplomacy.RevokeGuarantee(state, country, target);
                return new JsObject { ["ok"] = true, ["txt"] = "The guarantee is withdrawn." };
            }),
            "guarantee" => WithTarget(state, command, target => Diplomacy.Guarantee(state, country, target)),
            "influenceDo" => WithTarget(state, command, target => Diplomacy.Influence(state, country, target)),
            "improveDo" => WithTarget(state, command, target => Diplomacy.Improve(state, country, target)),
            "cbsOf" => new JsObject
            {
                ["ok"] = true, ["claims"] = Diplomacy.Claims(state, country).Cast<object?>().ToList(),
            },
            "dipFacts" => WithTarget(state, command, target => new JsObject
            {
                ["ok"] = true, ["facts"] = Diplomacy.Facts(state, country, target),
            }),
            _ => Refuse("Unknown diplomacy order."),
        };
    }

    private static JsObject WithTarget(State state, JsObject command, Func<string, JsObject> run)
    {
        if (command.Get("target") is not string target || Helpers.C(state, target) is null)
            return Refuse("No such state.");
        return run(target);
    }

    private static JsObject Refuse(string text) => new() { ["ok"] = false, ["txt"] = text };
}
