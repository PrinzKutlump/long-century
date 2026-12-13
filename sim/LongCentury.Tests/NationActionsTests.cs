#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>
/// GD33 (#1333, B273): the C# port of evaluateNationActions checked against the JS answer key (Fixtures/nation_actions.json,
/// written by tools/nation_actions_fixture.js from src/ai.js). Errors must match the JS error kind and message.
/// </summary>
public sealed class NationActionsTests
{
    private const double Tolerance = 1e-9;

    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    private static readonly Lazy<JsonElement[]> Cases = new(() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(Here(), "Fixtures", "nation_actions.json"))).RootElement.EnumerateArray()
            .Select(e => e.Clone()).ToArray());

    public static IEnumerable<object[]> CaseNames() => Cases.Value.Select((c, i) => new object[] { c.GetProperty("name").GetString()!, i });

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void MatchesJsAnswerKey(string name, int index)
    {
        var fixture = Cases.Value[index];
        Assert.Equal(name, fixture.GetProperty("name").GetString());
        var input = fixture.GetProperty("input");
        var actions = ParseActions(input.GetProperty("actions"));
        var horizon = input.GetProperty("horizon").GetString()!;
        var weights = ParseMetrics(input.GetProperty("weights"))!;
        var rivalWeights = input.TryGetProperty("rivalWeights", out var rw) ? ParseMetrics(rw) : null;

        if (fixture.TryGetProperty("throws", out var throws))
        {
            var ex = Assert.Throws<NationActionsException>(() => NationActions.Evaluate(actions, horizon, weights, rivalWeights));
            Assert.Equal(throws.GetProperty("kind").GetString(), ex.Kind);
            Assert.Equal(throws.GetProperty("message").GetString(), ex.Message);
            return;
        }

        var expect = fixture.GetProperty("expect");
        var got = NationActions.Evaluate(actions, horizon, weights, rivalWeights);
        Assert.Equal(expect.GetProperty("horizon").GetString(), got.Horizon);
        Assert.Equal(expect.GetProperty("pick").GetString(), got.Pick.Id);
        Assert.Equal(Str(expect.GetProperty("runnerUp")), got.RunnerUp?.Id);

        var reversal = expect.GetProperty("reversal");
        if (reversal.ValueKind == JsonValueKind.Null) Assert.Null(got.Reversal);
        else
        {
            Assert.NotNull(got.Reversal);
            Assert.Equal(reversal.GetProperty("challenger").GetString(), got.Reversal!.Challenger);
            Assert.Equal(Num(reversal.GetProperty("utilityGainToTie")), got.Reversal.UtilityGainToTie, Tolerance);
            Assert.Equal(reversal.GetProperty("winsTie").GetBoolean(), got.Reversal.WinsTie);
        }

        var expectedOptions = expect.GetProperty("options").EnumerateArray().ToList();
        Assert.Equal(expectedOptions.Count, got.Options.Count);
        for (var i = 0; i < expectedOptions.Count; i++)
        {
            var row = expectedOptions[i];
            var option = got.Options[i];
            Assert.Equal(row.GetProperty("id").GetString(), option.Id);
            foreach (var key in NationActions.Horizons)
            {
                var want = row.GetProperty("payoffs").GetProperty(key);
                var payoff = option.Payoffs[key];
                Assert.Equal(Num(want.GetProperty("score")), payoff.Score, Tolerance);
                Assert.Equal(Str(want.GetProperty("reply")), payoff.Reply);
                foreach (var (metric, value) in want.GetProperty("effects").EnumerateObject().Select(p => (p.Name, Num(p.Value))))
                    Assert.Equal(value, payoff.Effects[metric], Tolerance);
            }
        }
    }

    [Fact]
    public void WaitIsPickedWhenNoActionIsLegal()
    {
        var got = NationActions.Evaluate([], "long", new Dictionary<string, double> { ["money"] = 1 });
        Assert.Equal("wait", got.Pick.Id);
        Assert.Null(got.RunnerUp);
        Assert.Null(got.Reversal);
    }

    [Fact]
    public void ActionsAreNotMutated()
    {
        var actions = new List<NationAction>
        {
            new() { Id = "rail", Legal = true, Effects = new() { ["short"] = new() { ["money"] = 2 } } },
        };
        NationActions.Evaluate(actions, "short", new Dictionary<string, double> { ["money"] = 1 });
        Assert.Equal(2, actions[0].Effects!["short"]["money"]);
        Assert.Single(actions[0].Effects!);
    }

    private static List<NationAction> ParseActions(JsonElement array) => array.EnumerateArray().Select(a => new NationAction
    {
        Id = Str(a.GetProperty("id")),
        Legal = a.TryGetProperty("legal", out var legal) && legal.ValueKind == JsonValueKind.True,
        Effects = ParseEffects(a, "effects"),
        Replies = a.TryGetProperty("replies", out var replies)
            ? replies.EnumerateArray().Select(r => new NationReply
            {
                Id = Str(r.GetProperty("id")),
                Legal = r.TryGetProperty("legal", out var rl) && rl.ValueKind == JsonValueKind.True,
                Actor = ParseEffects(r, "actor"),
                Rival = ParseEffects(r, "rival"),
            }).ToList()
            : null,
    }).ToList();

    /// <summary>Reads horizon then metric; a missing key is null (JS undefined).</summary>
    private static Dictionary<string, Dictionary<string, double>>? ParseEffects(JsonElement owner, string name)
    {
        if (!owner.TryGetProperty(name, out var effects)) return null;
        return effects.EnumerateObject().ToDictionary(h => h.Name, h => ParseMetrics(h.Value)!);
    }

    private static Dictionary<string, double>? ParseMetrics(JsonElement metrics) =>
        metrics.ValueKind == JsonValueKind.Object ? metrics.EnumerateObject().ToDictionary(m => m.Name, m => Num(m.Value)) : null;

    /// <summary>Numbers as JSON numbers, or the strings NaN, Infinity and -Infinity written by the fixture script.</summary>
    private static double Num(JsonElement value) => value.ValueKind == JsonValueKind.Number
        ? value.GetDouble()
        : double.Parse(value.GetString()!, NumberStyles.Float, CultureInfo.InvariantCulture);

    private static string? Str(JsonElement value) => value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
