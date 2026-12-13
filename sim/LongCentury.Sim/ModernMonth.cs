#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// modMonth (src/modern.js:56-62): each living, uncivilised nation checks for westernisation. Remaining AI nations past the
/// 6-month gap take the best reform they can afford if the monthly roll passes. Turn.cs runs the registered "modMonth" step.
/// </summary>
public static class ModernMonth
{
    static ModernMonth()
    {
        Steps.Ported["modMonth"] = (state, _) => Run(state);
    }

    /// <summary>Makes sure the static constructor has registered this file's step.</summary>
    public static void Register() { }

    /// <summary>Westernisation and AI reform decisions in the order of G.c (insertion order, as JS for...in).</summary>
    public static void Run(State state)
    {
        var nations = (JsObject)state.G.Get("c")!;
        foreach (var entry in nations.ToList())
        {
            var country = entry.Value as JsObject;
            if (country is null || !Js.Truthy(country.Get("alive")) || Js.Truthy(country.Get("civ"))) continue;
            if (ModernWest.TryHandle(state, entry.Key, country)) continue;
            if (!Js.Truthy(country.Get("ai"))) continue;
            if (country.Get("modLast") is not (null or JsUndefined) && state.T - Js.Num(country.Get("modLast")) < ModernTables.Gap) continue;

            var first = ModernAi.Plan(state, country).FirstOrDefault(row => CanEnact(state, country, row.Id));
            if (first is null) continue;

            var tag = Js.Str(country.Get("tag"));
            var weight = first.Score > 0 ? 1 : .4;
            if (Roll(state, tag) < ModernTables.InclinationOf(country, state.T) * weight)
            {
                var command = new JsObject { ["kind"] = "reform", ["reform"] = first.Id };
                Commands.ExecCommand(state, tag, command, true);
            }
        }
    }

    /// <summary>
    /// modCan (src/modern.js:31): every check before a reform, with no change to the state. The same rules as
    /// Politics.ModernisationOrder, so an order this picks is accepted there.
    /// </summary>
    public static bool CanEnact(State state, JsObject country, string id)
    {
        if (!ModernTables.Reforms().Any(reform => Js.Str(((JsObject)reform!).Get("id")) == id)) return false;
        if (Js.Truthy(country.Get("civ"))) return false;
        if (Bonuses.ModHas(country, id)) return false;
        if (country.Get("modLast") is not (null or JsUndefined) && state.T - Js.Num(country.Get("modLast")) < ModernTables.Gap) return false;
        return Js.Num(country.Get("rp")) >= Js.Num(ModernTables.Reform(id).Get("cost"));
    }

    /// <summary>modRoll (src/modern.js:20) with G.seed and G.t.</summary>
    private static double Roll(State state, string tag) =>
        ModernTables.Roll(unchecked((int)(long)Js.Num(state.G.Get("seed"))), state.T, tag); // G.seed|0 (ToInt32 wraps)
}
