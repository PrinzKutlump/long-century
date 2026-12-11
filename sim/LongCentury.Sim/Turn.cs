#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>
/// One month of the game: the port of monthTick and advanceCampaign (src/turn.js). Month is empty until the module
/// tickets GD9-GD17 port the systems one by one; tools/parity.py shows the first month and field that still differ.
/// Functions ported ahead of the whole month are checked alone with tools/parity.py --step.
/// </summary>
public static class Turn
{
    static Turn()
    {
        Steps.Ported["roundHouseholdState"] = (state, _) => RoundHouseholdState(state);
    }

    /// <summary>Makes sure the static constructor has registered this file's steps.</summary>
    public static void Register() { }

    public static void Month(State state)
    {
    }

    // GD12 phase of monthTick. GD16/GD17 provide the building action and its surrounding turn phases.
    public static void MilitaryPhase(State state, Action<State, JsObject> aiBuild)
    {
        var month = Js.Num(state.G.Get("t"));
        if (month % 6 == 0)
        {
            foreach (var (_, value) in state.Nations)
            {
                var country = (JsObject)value!;
                if (!Js.Truthy(country.Get("alive"))) continue;
                var strength = 0.0;
                foreach (var (other, relation) in (JsObject)country["rel"]!)
                {
                    if (Js.Num(relation) < -30 && Helpers.C(state, other) is { } rival && Js.Truthy(rival.Get("alive")))
                        strength = Math.Max(strength, Military.TotalLandStrength(state, other));
                }
                country["rivalStr"] = strength;
            }
        }

        Theatre.Month(state);
        foreach (var (_, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (!Js.Truthy(country.Get("alive")) || !Js.Truthy(country.Get("ai"))) continue;
            Theatre.RunNavalOrders(state, country);
            Military.AiMobilize(state, country);
            if (month % 2 == 0) Military.AiRecruit(state, country);
            aiBuild(state, country);
        }
        Military.ArmyMonth(state);
    }

    private static readonly string[] HouseholdFields = ["n", "cash", "inc", "lit", "mil", "con", "ld", "ed", "xd", "job"];

    /// <summary>roundHouseholdState (src/turn.js): rounds every pop group's figures to 5 decimals; province pop = sum of n.</summary>
    public static void RoundHouseholdState(State state)
    {
        foreach (var province in state.PList)
        {
            double people = 0;
            var pops = (List<object?>)province["pops"]!;
            foreach (var item in pops)
            {
                var group = (JsObject)item!;
                foreach (var field in HouseholdFields)
                {
                    // JS assigns even a missing field (undefined becomes NaN), so the key is always written.
                    group[field] = HouseholdPrecision(group.TryGetValue(field, out var v) ? v : JsUndefined.Value);
                    if (field == "n") people += Helpers.ToNumber(group["n"]);
                }
                foreach (var field in new[] { "_tax", "_spent" })
                    if (group[field] != null) group[field] = HouseholdPrecision(group[field]);
            }
            if (pops.Count > 0) province["pop"] = people;
        }
    }

    /// <summary>householdPrecision: 5 decimals, except tiny (below 1e-5) and huge (above 1e9) values, which stay as they are.</summary>
    public static object? HouseholdPrecision(object? value)
    {
        var x = Helpers.ToNumber(value);
        if (Math.Abs(x) < .00001 || Math.Abs(x) > 1e9) return value is JsUndefined ? double.NaN : value;
        return Helpers.Round(x * 1e5) / 1e5;
    }
}
