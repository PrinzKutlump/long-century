#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>POL4b (#1489, B378): starts and ends civil wars from the strongest movement.</summary>
public static class CivilWarCheck
{
    /// <summary>Runs after Uprisings every third month; draws no random numbers.</summary>
    public static void Month(State state, JsObject country)
    {
        var armies = (List<object?>)state.G["armies"]!;
        var tag = Js.Str(country.Get("tag"));
        if (country.Get("cw") is JsObject war)
        {
            var key = Js.Str(war.Get("key"));
            if (armies.OfType<JsObject>().Any(army => IsRebel(army, key, tag))) return;
            country["cw"] = null;
        }
        if (country.Get("cwT") is double last && state.T - last < UnrestMovements.CooldownMonths) return;
        var movement = Politics.Movements(state, country).FirstOrDefault();
        if (movement is null || UnrestMovements.AimOf(movement.Key) == "reform") return;
        var population = Js.Num(((JsObject)country["stat"]!).Get("pop"));
        if (!(population > 0) || movement.Strength / population < UnrestMovements.WarShare) return;
        Start(state, country, movement, tag, armies);
    }

    private static bool IsRebel(JsObject army, string key, string tag) =>
        Js.StrictEquals(army.Get("o"), NationDataIds.Reb) && army.Get("reb") is JsObject reb &&
        Js.StrictEquals(reb.Get("key"), key) && Js.StrictEquals(reb.Get("vs"), tag);

    private static void Start(State state, JsObject country, Politics.Movement movement, string tag,
        List<object?> armies)
    {
        var total = (int)Helpers.Clamp(Helpers.Round(movement.Strength / UnrestMovements.StrengthPerUnit),
            UnrestMovements.MinUnits, UnrestMovements.MaxUnits);
        var provinces = movement.Provinces.OrderByDescending(entry => Js.Num(entry.Value))
            .Take(UnrestMovements.MaxProvinces).ToList();
        for (var index = 0; index < provinces.Count; index++)
        {
            var size = total / provinces.Count + (index == 0 ? total % provinces.Count : 0);
            var units = new List<object?>();
            for (var i = 0; i < Math.Ceiling(size * .8); i++)
                units.Add(new JsObject { ["k"] = "inf", ["str"] = 1.0, ["org"] = 1.0 });
            for (var i = 0; i < Math.Floor(size * .2); i++)
                units.Add(new JsObject { ["k"] = "cav", ["str"] = 1.0, ["org"] = 1.0 });
            armies.Add(new JsObject
            {
                ["id"] = "a" + Js.Str(state.Uid++), ["o"] = NationDataIds.Reb, ["loc"] = provinces[index].Key,
                ["u"] = units, ["naval"] = false, ["dest"] = null, ["path"] = new List<object?>(),
                ["eta"] = 0.0, ["siege"] = 0.0, ["gen"] = null,
                ["reb"] = new JsObject { ["key"] = movement.Key, ["vs"] = country.Get("tag") },
            });
        }
        country["cw"] = new JsObject { ["key"] = movement.Key, ["t"] = (double)state.T };
        country["cwT"] = (double)state.T;
        Money.Msg(state, "war", $"Civil war in {country["n"]}: {UnrestMovements.Name(movement.Key)}.");
    }
}
