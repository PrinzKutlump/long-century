#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// The JS error that the evaluator throws: <see cref="Kind"/> is the JS error name ("RangeError" or "TypeError") and the
/// message is the JS message, so the port and the answer key can be compared exactly.
/// </summary>
public sealed class NationActionsException(string kind, string message) : Exception(message)
{
    public string Kind { get; } = kind;
}

/// <summary>A counterparty reply to a legal action. Only replies with <see cref="Legal"/> true are scored.</summary>
public sealed class NationReply
{
    public string? Id { get; init; }
    public bool Legal { get; init; }
    /// <summary>Effects for the actor, keyed by horizon then metric.</summary>
    public Dictionary<string, Dictionary<string, double>>? Actor { get; init; }
    /// <summary>Effects for the rival (the one who chooses the reply), keyed by horizon then metric.</summary>
    public Dictionary<string, Dictionary<string, double>>? Rival { get; init; }
}

/// <summary>A legal action the nation could take. Only actions with <see cref="Legal"/> true are scored.</summary>
public sealed class NationAction
{
    public string? Id { get; init; }
    public bool Legal { get; init; }
    public Dictionary<string, Dictionary<string, double>>? Effects { get; init; }
    public IReadOnlyList<NationReply>? Replies { get; init; }
}

public sealed record NationOptionPayoff(double Score, IReadOnlyDictionary<string, double> Effects, string? Reply);

public sealed record NationOption(string Id, IReadOnlyDictionary<string, NationOptionPayoff> Payoffs);

public sealed record NationReversal(string Challenger, double UtilityGainToTie, bool WinsTie);

public sealed record NationEvaluation(
    string Horizon,
    IReadOnlyList<NationOption> Options,
    NationOption Pick,
    NationOption? RunnerUp,
    NationReversal? Reversal);

/// <summary>
/// GD33 (#1333, B273): port of <c>evaluateNationActions</c> (src/ai.js). Pure: it reads the actions and returns the ranking,
/// it applies nothing. Nothing in the game calls it yet; wiring it into AI decisions changes play and needs owner approval.
/// </summary>
public static class NationActions
{
    public static readonly string[] Metrics = ["money", "welfare", "legitimacy", "autonomy", "prestige"];
    public static readonly string[] Horizons = ["short", "medium", "long"];

    private const int MaxActions = 64;
    private const int MaxReplies = 16;

    /// <param name="rivalWeights">Null means the same as <paramref name="weights"/>, as the JS default parameter.</param>
    public static NationEvaluation Evaluate(
        IReadOnlyList<NationAction> actions,
        string horizon,
        IReadOnlyDictionary<string, double> weights,
        IReadOnlyDictionary<string, double>? rivalWeights = null)
    {
        rivalWeights ??= weights;
        if (Array.IndexOf(Horizons, horizon) < 0) throw new NationActionsException("RangeError", "Choose short, medium or long horizon");
        if (actions.Count > MaxActions) throw new NationActionsException("RangeError", "Shortlist at most 64 actions");

        // The explicit wait baseline wins ties, then stable IDs resolve remaining ties.
        var wait = new NationOption("wait", Horizons.ToDictionary(h => h, _ => new NationOptionPayoff(0, new Dictionary<string, double>(), null)));
        var options = new List<NationOption> { wait };
        var ids = new HashSet<string> { "wait" };
        foreach (var action in actions)
        {
            if (!action.Legal) continue;
            if (string.IsNullOrEmpty(action.Id) || !ids.Add(action.Id)) throw new NationActionsException("TypeError", "Legal actions need unique IDs");
            var replies = (action.Replies ?? []).Where(reply => reply.Legal).ToList();
            if (replies.Count > MaxReplies) throw new NationActionsException("RangeError", "Shortlist at most 16 counterparty replies");
            var payoffs = new Dictionary<string, NationOptionPayoff>();
            foreach (var key in Horizons)
            {
                var ranked = replies
                    .Select(reply => (Reply: reply, Score: Score(Slice(reply.Rival, key), rivalWeights)))
                    .OrderBy(x => x, Comparer<(NationReply Reply, double Score)>.Create((a, b) =>
                    {
                        var byScore = b.Score.CompareTo(a.Score);
                        return byScore != 0 ? byScore : CompareId(a.Reply.Id, b.Reply.Id);
                    }))
                    .ToList();
                var reply = ranked.Count > 0 ? ranked[0].Reply : null;
                var effects = new Dictionary<string, double>();
                foreach (var metric in Metrics)
                    effects[metric] = At(action.Effects, key, metric) + At(reply?.Actor, key, metric);
                payoffs[key] = new NationOptionPayoff(Score(effects, weights), effects, reply?.Id);
            }
            options.Add(new NationOption(action.Id!, payoffs));
        }

        var sorted = options
            .OrderBy(o => o, Comparer<NationOption>.Create((a, b) =>
            {
                var byScore = b.Payoffs[horizon].Score.CompareTo(a.Payoffs[horizon].Score);
                return byScore != 0 ? byScore : CompareId(a.Id, b.Id);
            }))
            .ToList();
        var pick = sorted[0];
        var runnerUp = sorted.Count > 1 ? sorted[1] : null;
        var reversal = runnerUp == null ? null : new NationReversal(
            runnerUp.Id,
            pick.Payoffs[horizon].Score - runnerUp.Payoffs[horizon].Score,
            CompareId(runnerUp.Id, pick.Id) < 0);
        return new NationEvaluation(horizon, sorted, pick, runnerUp, reversal);
    }

    /// <summary>The JS compareId: wait first, then ordinal string order. Null ids (JS undefined) sort last.</summary>
    internal static int CompareId(string? a, string? b)
    {
        if (a == b) return 0;
        if (a == "wait" || (b != "wait" && a != null && b != null && string.CompareOrdinal(a, b) < 0)) return -1;
        return 1;
    }

    private static Dictionary<string, double>? Slice(Dictionary<string, Dictionary<string, double>>? effects, string key) =>
        effects != null && effects.TryGetValue(key, out var metrics) ? metrics : null;

    private static double At(Dictionary<string, Dictionary<string, double>>? effects, string key, string metric)
    {
        var metrics = Slice(effects, key);
        return metrics != null && metrics.TryGetValue(metric, out var value) ? value : 0;
    }

    /// <summary>The JS score: a weighted sum over the five metrics. Every value and weight read must be finite.</summary>
    private static double Score(IReadOnlyDictionary<string, double>? effect, IReadOnlyDictionary<string, double> priorities)
    {
        double total = 0;
        foreach (var metric in Metrics)
        {
            var value = effect != null && effect.TryGetValue(metric, out var v) ? v : 0;
            var weight = priorities.TryGetValue(metric, out var w) ? w : 0;
            if (!double.IsFinite(value) || !double.IsFinite(weight)) throw new NationActionsException("TypeError", "Payoffs and weights must be finite");
            total += value * weight;
        }
        return total;
    }
}
