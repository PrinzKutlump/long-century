#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// evaluateNationActions (src/ai.js:21): the game-theory evaluator, as a pure callable. Nothing wires it into the
/// game yet; the AI keeps its current rules. Tests compare it with the JS answers in Fixtures/nation_actions.json.
/// </summary>
public static class NationActions
{
    private static readonly string[] Metrics = ["money", "welfare", "legitimacy", "autonomy", "prestige"];
    private static readonly string[] Horizons = ["short", "medium", "long"];

    public static JsObject Evaluate(List<object?> actions, string horizon, JsObject weights, JsObject? rivalWeights = null)
    {
        if (!Horizons.Contains(horizon)) throw new ArgumentException("Choose short, medium or long horizon");
        if (actions.Count > 64) throw new ArgumentException("Shortlist at most 64 actions");
        var rivals = rivalWeights ?? weights;
        var waitPayoffs = new JsObject();
        foreach (var key in Horizons)
            waitPayoffs[key] = new JsObject { ["score"] = 0.0, ["effects"] = new JsObject(), ["reply"] = null };
        var options = new List<JsObject>
        {
            new() { ["id"] = "wait", ["payoffs"] = waitPayoffs },
        };
        var ids = new HashSet<string>(StringComparer.Ordinal) { "wait" };

        foreach (var value in actions)
        {
            if (value is not JsObject action || !Equals(action.Get("legal"), true)) continue;
            if (action.Get("id") is not string id || id.Length == 0 || !ids.Add(id))
                throw new ArgumentException("Legal actions need unique IDs");
            var replies = (action.Get("replies") as List<object?> ?? [])
                .OfType<JsObject>().Where(reply => Equals(reply.Get("legal"), true)).ToList();
            if (replies.Count > 16) throw new ArgumentException("Shortlist at most 16 counterparty replies");
            var payoffs = new JsObject();
            foreach (var key in Horizons)
            {
                var ranked = replies
                    .Select(reply => (reply, score: Score(
                        reply.Get("rival") is JsObject rival && rival.Get(key) is JsObject tier ? tier : null, rivals)))
                    .OrderByDescending(pair => pair.score)
                    .ThenBy(pair => Js.Str(pair.reply.Get("id")), Comparer<string>.Create(CompareId))
                    .ToList();
                var best = ranked.Count > 0 ? ranked[0].reply : null;
                var effects = new JsObject();
                foreach (var metric in Metrics)
                    effects[metric] = Nested(action.Get("effects"), key, metric) +
                        Nested(best?.Get("actor"), key, metric);
                payoffs[key] = new JsObject
                {
                    ["score"] = Score(effects, weights),
                    ["effects"] = effects,
                    ["reply"] = best is null ? null : best.Get("id"),
                };
            }
            options.Add(new JsObject { ["id"] = id, ["payoffs"] = payoffs });
        }

        options.Sort((a, b) =>
        {
            var byScore = Js.Num(Payoff(b, horizon).Get("score")).CompareTo(Js.Num(Payoff(a, horizon).Get("score")));
            return byScore != 0 ? byScore : CompareId(Js.Str(a.Get("id")), Js.Str(b.Get("id")));
        });
        var pick = options[0];
        var runnerUp = options.Count > 1 ? options[1] : null;
        var reversal = runnerUp is null ? null : new JsObject
        {
            ["challenger"] = runnerUp.Get("id"),
            ["utilityGainToTie"] = Js.Num(Payoff(pick, horizon).Get("score")) - Js.Num(Payoff(runnerUp, horizon).Get("score")),
            ["winsTie"] = CompareId(Js.Str(runnerUp.Get("id")), Js.Str(pick.Get("id"))) < 0,
        };
        return new JsObject
        {
            ["horizon"] = horizon,
            ["options"] = options.Cast<object?>().ToList(),
            ["pick"] = pick,
            ["runnerUp"] = runnerUp,
            ["reversal"] = reversal,
        };
    }

    private static JsObject Payoff(JsObject option, string horizon) => (JsObject)((JsObject)option.Get("payoffs")!)[horizon]!;

    private static double Score(JsObject? effects, JsObject priorities)
    {
        double total = 0;
        foreach (var metric in Metrics)
            total += (effects is null ? 0 : Numeric(effects.Get(metric))) * Numeric(priorities.Get(metric));
        return total;
    }

    private static double Nested(object? source, string key, string metric)
    {
        if (source is not JsObject obj || obj.Get(key) is not JsObject tier) return 0;
        return Numeric(tier.Get(metric));
    }

    private static double Numeric(object? raw) => raw is JsUndefined ? 0 : Finite(raw);

    private static double Finite(object? raw) => raw switch
    {
        null => 0,
        double value when double.IsFinite(value) => value,
        int value => value,
        long value => value,
        _ => throw new ArgumentException("Payoffs and weights must be finite"),
    };

    private static int CompareId(string a, string b)
    {
        if (a == b) return 0;
        if (a == "wait" || (b != "wait" && string.CompareOrdinal(a, b) < 0)) return -1;
        return 1;
    }
}
