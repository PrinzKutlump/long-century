#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>PLAY4b (#2079): player orders for war, mobilisation and laws.</summary>
public static partial class Commands
{
    private static JsObject DeclareWarOrder(State state, JsObject country, JsObject command)
    {
        if (country.Get("war") is List<object?> wars && wars.Count > 0)
            return Refuse("Finish the war we are already fighting first.");
        var target = command.Get("target") as string;
        var claims = Diplomacy.Claims(state, country);
        if (command.Get("claim") is not double raw || raw != Math.Floor(raw) || raw < 0 || raw >= claims.Count)
            return Refuse("Unknown claim.");
        var claim = claims[(int)raw];
        if (target is null || !Js.StrictEquals(claim.Get("t"), target))
            return Refuse("That claim is not against them.");
        var goal = new JsObject
        {
            ["k"] = claim.Get("k"), ["tag"] = target, ["prov"] = claim.Get("prov"),
            ["cul"] = claim.Get("cul"), ["fab"] = false,
        };
        var before = state.G.Get("card");
        if (Diplomacy.DeclareWar(state, Js.Str(country.Get("tag")), target, goal) is not null)
            return new JsObject { ["ok"] = true, ["txt"] = "War is declared." };
        if (!ReferenceEquals(before, state.G.Get("card")) && Js.Truthy(state.G.Get("card")))
            return new JsObject { ["ok"] = true, ["txt"] = "The Great Powers call a congress first." };
        return Refuse("We cannot declare war on them now.");
    }

    private static JsObject MobiliseOrder(State state, JsObject country) => Military.Mobilize(state, country);

    private static JsObject DemobiliseOrder(JsObject country) => Military.Demobilize(country);

    private static JsObject LawOrder(State state, JsObject country, JsObject command)
    {
        if (command.Get("reform") is not string id ||
            !Tables.List("REFORMS").Cast<JsObject>().Any(reform => Js.StrictEquals(reform.Get("id"), id)))
            return Refuse("Unknown law.");
        return Politics.PassReform(state, country, id, command.Get("concession") is true);
    }
}
