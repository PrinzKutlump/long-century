#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B620: the Army page's front cards and muster list are read from the state without writing it.</summary>
public sealed class TheatreSummaryTests
{
    private static JsObject Country(State state, string tag) => (JsObject)state.Nations[tag]!;

    private static List<JsObject> Fronts(JsObject summary) =>
        ((List<object?>)summary["fronts"]!).Cast<JsObject>().ToList();

    [Fact]
    public void ReadingTheSummaryLeavesTheStateUntouched()
    {
        var state = State.NewGame(7, "OTT");
        var before = state.CoreText();
        var summary = Theatre.ArmySummary(state, Country(state, "OTT"));
        Assert.Equal(before, state.CoreText());
        Assert.NotEmpty(Fronts(summary));
        Assert.All(Fronts(summary), f => Assert.Equal(0.0, Js.Num(f["enemy"])));
        Assert.Contains(((List<object?>)summary["muster"]!).Cast<JsObject>(),
            row => Js.Str(row["unit"]) == "inf" && Js.Str(row["cost"]) == "10 arms, 4 clothes");
    }

    [Fact]
    public void AWarShowsTheEnemyOnAFrontAndKeepsTheSavedOrder()
    {
        var state = State.NewGame(7, "OTT");
        var bridge = new CommandBridge(state);
        ((List<object?>)state.G["wars"]!).Add(new JsObject
        {
            ["id"] = "w-test", ["att"] = new List<object?> { "OTT" }, ["def"] = new List<object?> { "GRE" }, ["ws"] = 0.0,
        });
        ((List<object?>)Country(state, "OTT")["war"]!).Add("w-test");
        ((List<object?>)Country(state, "GRE")["war"]!).Add("w-test");
        var cards = Fronts(Theatre.ArmySummary(state, Country(state, "OTT")));
        var front = cards.First();
        Assert.True(Js.Num(front["enemy"]) > 0, string.Join("; ", cards.Select(c => $"{c["id"]} {c["brigades"]} {c["enemy"]} [{string.Join(",", (List<object?>)c["facing"]!)}]")));
        Assert.NotEmpty((List<object?>)front["facing"]!);
        Assert.NotEmpty((List<object?>)front["attack"]!);

        var target = Js.Str(((JsObject)((List<object?>)front["attack"]!)[0]!)["id"]);
        Assert.True(Js.Truthy(bridge.Apply(new JsObject
        {
            ["kind"] = "theatre", ["region"] = front["id"], ["stance"] = "attack", ["objective"] = target,
        }, auto: true).Get("ok")));
        var after = Fronts(Theatre.ArmySummary(state, Country(state, "OTT"))).First(f => Equals(f["id"], front["id"]));
        Assert.Equal("attack", after["stance"]);
        Assert.Equal(target, after["objective"]);
    }
}
