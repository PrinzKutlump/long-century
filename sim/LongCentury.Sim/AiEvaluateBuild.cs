#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>One ordinary building option for the evaluator: the province, the kind and its BldPay data.</summary>
public sealed record BuildChoice(JsObject Province, string Kind, JsObject Pay);

/// <summary>
/// AI2a (#1444, B333): the building adapter for the nation evaluator (docs/specs/AI_EVALUATOR_DECISIONS.md).
/// It ranks the ordinary building shortlist with NationActions.Evaluate and returns no choice when wait wins.
/// </summary>
public static class AiEvaluateBuild
{
    private const int MaxShortlist = 64;

    /// <summary>
    /// The shortlist: every (province, building) BldCan allows, with positive net BldPay and cost within 25% of the
    /// treasury, keeping today's tight machinery skip. Sorted by BldPay.score descending, top 64.
    /// </summary>
    public static List<BuildChoice> Shortlist(State state, JsObject c, IEnumerable<JsObject> provinces, bool tight)
    {
        var budget = Js.Num(c.Get("tr")) * .25;
        var rows = (JsObject)Tables.Get("BLD");
        var list = new List<BuildChoice>();
        foreach (var p in provinces)
            foreach (var (k, _) in rows)
            {
                var row = (JsObject)rows[k]!;
                if (tight && Projects.Or(((JsObject)row["cost"]!).Get("machinery"), 0) > 40) continue;
                if (!Js.Truthy(Buildings.BldCan(state, c, p, k).Get("ok"))) continue;
                var y = Buildings.BldPay(state, c, p, k);
                if (Js.Num(y.Get("net")) <= 0 || Buildings.BldMoney(state, (JsObject)y["C"]!) > budget) continue;
                list.Add(new BuildChoice(p, k, y));
            }
        return list.OrderByDescending(x => Js.Num(x.Pay.Get("score"))).Take(MaxShortlist).ToList();
    }

    /// <summary>
    /// Evaluates the shortlist at the difficulty horizon and returns the pick, or null when wait wins or ties.
    /// Effects: money is net x H - cost in years of income; welfare is jobs x 0.01 x H / 12; prestige is the
    /// building's pres if its row has one; legitimacy and autonomy are zero.
    /// </summary>
    public static BuildChoice? Pick(State state, JsObject c, IReadOnlyList<BuildChoice> shortlist)
    {
        if (shortlist.Count == 0) return null;
        var horizon = AiEvaluateSettings.Horizon(state);
        var weights = AiEvaluateSettings.Weights(Js.Str(c.Get("gov")));
        var moneyUnit = AiEvaluateSettings.MoneyUnit(c);
        var actions = new List<NationAction>(shortlist.Count);
        for (var i = 0; i < shortlist.Count; i++)
        {
            var choice = shortlist[i];
            var row = Projects.Row("BLD", choice.Kind);
            var effects = new Dictionary<string, Dictionary<string, double>>(StringComparer.Ordinal);
            foreach (var key in NationActions.Horizons)
                effects[key] = OptionEffects(row, choice.Pay, AiEvaluateSettings.Months(key), moneyUnit);
            actions.Add(new NationAction { Id = OptionId(i, choice), Legal = true, Effects = effects });
        }
        var evaluation = NationActions.Evaluate(actions, horizon, weights);
        if (evaluation.Pick.Id == "wait") return null;
        for (var i = 0; i < shortlist.Count; i++)
            if (OptionId(i, shortlist[i]) == evaluation.Pick.Id) return shortlist[i];
        return null;
    }

    /// <summary>The five metric effects for one building option at a horizon of months, in evaluator units.</summary>
    public static Dictionary<string, double> OptionEffects(JsObject building, JsObject pay, int months, double moneyUnit)
    {
        var net = Js.Num(pay.Get("net"));
        var cost = Js.Num(pay.Get("cost"));
        var jobs = Js.Or0(building.Get("jobs"));
        var prestige = Js.Or0(building.Get("pres"));
        return new Dictionary<string, double>(StringComparer.Ordinal)
        {
            ["money"] = (net * months - cost) / moneyUnit,
            ["welfare"] = jobs * 0.01 * months / 12,
            ["legitimacy"] = 0,
            ["autonomy"] = 0,
            ["prestige"] = prestige,
        };
    }

    // Zero-padded index keeps shortlist order as the stable tie-break; wait still wins ties inside NationActions.
    private static string OptionId(int index, BuildChoice choice) =>
        index.ToString("D2", CultureInfo.InvariantCulture) + ":" + choice.Kind + "@" + Js.Str(choice.Province.Get("id"));
}
