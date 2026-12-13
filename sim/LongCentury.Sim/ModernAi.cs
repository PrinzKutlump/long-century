#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// GD17d-2 (#1226, B242): the AI reform scoring and picking of src/modern.js (lines 23-47): modAttackP, modPower, modRevolt24,
/// modRevoltIf, modEval and modPlan. rpOf is Research.Points (src/society.js:84). The monthly decision that calls modPlan is
/// GD17d-3 (#1227). Port first: the functions are not called by the turn yet.
/// </summary>
public static class ModernAi
{
    /// <summary>One reform's payoff row (modEval's return value).</summary>
    public sealed record Eval(string Id, double DRes, double DTax, double DDef, double P0, double P1, double Score);

    /// <summary>modAttackP (src/modern.js:23): the odds that the nearest Great Power beats c at modernisation m.</summary>
    public static double AttackOdds(State state, JsObject country, double modern)
    {
        var rival = Power(state, country);
        if (rival is null) return 0;
        var tag = Js.Str(country.Get("tag"));
        var ours = (Diplomacy.Backing(state, tag, rival) + 1) * (1 + modern / 100 * .6);
        var theirs = Diplomacy.Backing(state, rival, tag) + 1;
        var r = ours / theirs;
        return 1 / (1 + r * r);
    }

    /// <summary>modPower (src/modern.js:23): the nearest other Great Power with a capital, in world order; null if none.</summary>
    public static string? Power(State state, JsObject country)
    {
        string? best = null;
        var bestDistance = 1e9;
        var tag = Js.Str(country.Get("tag"));
        var capital = Helpers.P(state, Js.Str(country.Get("cap")));
        foreach (var entry in state.G.Get("gp") as List<object?> ?? [])
        {
            var other = Js.Str(entry);
            var nation = Helpers.C(state, other);
            if (nation is null || !Js.Truthy(nation.Get("alive")) || other == tag || !Js.Truthy(nation.Get("civ"))) continue;
            var target = Helpers.P(state, Js.Str(nation.Get("cap")));
            // JS Math.hypot is only compared with the best distance here, so sqrt of the sum of squares gives the same choice.
            var dx = Js.Num(capital?.Get("x")) - Js.Num(target?.Get("x"));
            var dy = Js.Num(capital?.Get("y")) - Js.Num(target?.Get("y"));
            var distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = other;
            }
        }
        return best;
    }

    /// <summary>modRevolt24 (src/modern.js:41): the chance of a revolt within 24 months from the strongest militant movement.</summary>
    public static double Revolt24(State state, JsObject country)
    {
        var movements = Politics.Movements(state, country);
        var pop = Js.Or0(((JsObject)country.Get("stat")!).Get("pop"));
        var need = Math.Max(80, pop * .004);
        if (movements.Count == 0 || movements[0].Strength < need) return 0;
        var pq = .08 + Math.Min(.3, movements[0].Strength / need * .05);
        return 1 - Js.Pow(1 - pq, 8);
    }

    /// <summary>
    /// modRevoltIf (src/modern.js:42): the revolt chance if reform id were enacted. The army values are bumped, measured, and put back
    /// in reverse order, so the state is unchanged afterwards.
    /// </summary>
    public static double RevoltIf(State state, JsObject country, string id)
    {
        var changed = new List<(JsObject Pop, object? Old)>();
        foreach (var row in (List<object?>)ModernTables.Reform(id).Get("res")!)
        {
            var list = (List<object?>)row!;
            changed.AddRange(BumpArmy(state, country, Js.Str(list[0]), Js.Num(list[1])));
        }
        var probability = Revolt24(state, country);
        for (var i = changed.Count - 1; i >= 0; i--) changed[i].Pop["mil"] = changed[i].Old;
        return probability;
    }

    /// <summary>modBump (src/modern.js:26) for one army type: clamp(mil + amount, 0, 10) in every pop of the nation.</summary>
    private static IEnumerable<(JsObject Pop, object? Old)> BumpArmy(State state, JsObject country, string type, double amount)
    {
        var tag = Js.Str(country.Get("tag"));
        foreach (var province in Helpers.ProvsOf(state, tag))
            foreach (var pop in (province.Get("pops") as List<object?> ?? []).Cast<JsObject>())
                if (Js.StrictEquals(pop.Get("t"), type))
                {
                    var old = pop.Get("mil");
                    pop["mil"] = Helpers.Clamp(Js.Num(old) + amount, 0, 10);
                    yield return (pop, old);
                }
    }

    /// <summary>modEval (src/modern.js:43): the payoff of one reform, with the score the minister and the AI use.</summary>
    public static Eval Evaluate(State state, JsObject country, string id)
    {
        var reform = ModernTables.Reform(id);
        var modern = Js.Or0(country.Get("modern"));
        var after = Math.Min(100, modern + Js.Num(reform.Get("pr")));
        var research = Research.Points(state, country);
        var dRes = research * (StatusAt(after) / StatusAt(modern) - 1) * 60 + (after - modern) * .3 / 100 * research * 60 * 0;
        var stat = (JsObject)country.Get("stat")!;
        var dTax = id == "d2" ? Js.Or0(stat.Get("inc")) * .1 * 60 : 0;
        var dDef = AttackOdds(state, country, modern) - AttackOdds(state, country, after);
        var p0 = Revolt24(state, country);
        var p1 = RevoltIf(state, country, id);
        var income = Js.Truthy(stat.Get("inc")) ? Js.Num(stat.Get("inc")) : 1;
        var score = dRes / 100 + dTax / income / 12 + dDef * 30 - (p1 - p0) * 20 - Js.Num(reform.Get("cost")) / 100 + Js.Num(reform.Get("pr")) / 10;
        return new Eval(id, dRes, dTax, dDef, p0, p1, score);
    }

    /// <summary>modPlan (src/modern.js:48): every reform the nation has not enacted, best score first, ties by id.</summary>
    public static List<Eval> Plan(State state, JsObject country)
    {
        var rows = new List<Eval>();
        foreach (var reform in ModernTables.Reforms())
        {
            var id = Js.Str(((JsObject)reform!).Get("id"));
            if (!Bonuses.ModHas(country, id)) rows.Add(Evaluate(state, country, id));
        }
        return rows.OrderByDescending(row => row.Score).ThenBy(row => row.Id, StringComparer.Ordinal).ToList();
    }

    /// <summary>researchStatus of a nation that is not civilised, at modernisation m (src/modern.js:22).</summary>
    private static double StatusAt(double modern) => .5 + .5 * modern / 100;
}
