#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

[Collection("Static event tables")]
public sealed class GreatWarExitTests
{
    [Fact]
    public void JulyWearRisesWithOccupiedLandAndTheDeficit()
    {
        var state = Build(null, ("AAA", "AAA"), ("AAA", "BBB"));
        var country = Helpers.C(state, "AAA")!;
        ((JsObject)country["stat"]!)["net"] = -100.0;
        Assert.Equal(1.7, GreatWar.JulyWear(state, WarOf(state), country), 10);
        Assert.Equal(1.7, Js.Num(country.Get("we")), 10);
        Assert.Equal(3.4, GreatWar.JulyWear(state, WarOf(state), country), 10);
    }

    [Fact]
    public void SeparatePeaceReturnsLandSignsTruceAndLosesPrestige()
    {
        var state = Build(null, ("CCC", "BBB"), ("BBB", "CCC"), ("AAA", "BBB"));
        var war = WarOf(state);
        var country = Helpers.C(state, "CCC")!;
        Assert.True(GreatWar.Separate(state, war, country));
        Assert.Equal(new object?[] { "AAA" }, (List<object?>)war["att"]!);
        Assert.Empty((List<object?>)country["war"]!);
        Assert.Equal(248.0, Js.Or0(((JsObject)country["truce"]!).Get("BBB")));
        Assert.Equal(248.0, Js.Or0(((JsObject)Helpers.C(state, "BBB")!["truce"]!).Get("CCC")));
        Assert.Equal(15.0, Js.Num(country.Get("pres")));
        Assert.Equal("withdrawn", ((JsObject)((JsObject)war["july"]!)["answers"]!).Get("CCC"));
        Assert.Equal(new object?[] { "CCC", "BBB", "BBB" }, state.PList.Select(p => p["ctl"]).ToArray());
        Assert.Equal("Cland signs a separate peace and leaves the war.",
            ((JsObject)((List<object?>)state.G["msgs"]!)[0]!).Get("txt"));
        Assert.False(GreatWar.Separate(state, war, Helpers.C(state, "AAA")!));
    }

    [Theory]
    [InlineData("AAA", "BBB", 20, 10, "")]
    [InlineData("AAA", "BBB", 40, 0, ": Aland wins.")]
    [InlineData("AAA", "BBB", 20, 50, ", status quo.")]
    [InlineData("BBB", "AAA", -40, 0, ": Bland holds.")]
    public void ArmisticeReadsTheScoreAndTheEnemyWear(string caller, string enemy, double score, double enemyWear, string ending)
    {
        var state = Build(null);
        var war = WarOf(state);
        war["ws"] = score;
        Wear(state, enemy, enemyWear);
        Assert.Equal(ending.Length > 0, GreatWar.Armistice(state, war, Helpers.C(state, caller)!));
        if (ending.Length == 0)
        {
            Assert.Single((List<object?>)state.G["wars"]!);
            Assert.False(GreatWar.Armistice(state, war, Helpers.C(state, "CCC")!));
            return;
        }
        Assert.Empty((List<object?>)state.G["wars"]!);
        Assert.EndsWith(ending, Js.Str(((JsObject)((List<object?>)state.G["log"]!)[0]!).Get("txt")));
    }
    [Theory]
    [InlineData("AAA", "armistice", "Propose an armistice")]
    [InlineData("CCC", "exit", "Sign a separate peace")]
    public void TheHumanAtTheThresholdGetsTheCardForItsSeat(string player, string expected, string label)
    {
        var state = Build(player);
        Wear(state, player, 70);
        GreatWar.ExitMonth(state);
        var card = Assert.IsType<JsObject>(state.G["card"]);
        Assert.Equal("july-exit", card.Get("id"));
        Assert.Equal(expected, card.Get("def"));
        Assert.Equal(label, ((List<object?>)card["opts"]!).Cast<JsObject>().First().Get("label"));
        Assert.Equal("War exhaustion has reached 70 out of 100. Unless you choose otherwise, your government does " +
            "what any other would at this point.", card.Get("txt"));
    }

    [Theory]
    [InlineData("continue")]
    [InlineData("exit")]
    public void TheExitCardChoicesDoWhatTheySay(string key)
    {
        var state = Build("CCC");
        Wear(state, "CCC", 70);
        GreatWar.ExitMonth(state);
        Assert.NotNull(Events.CardChoose(state, key));
        var war = WarOf(state);
        var july = (JsObject)war["july"]!;
        if (key == "continue")
            Assert.Equal(212.0, Js.Or0(((JsObject)july["review"]!).Get("CCC")));
        else
        {
            Assert.Equal(new object?[] { "AAA" }, (List<object?>)war["att"]!);
            Assert.Equal("withdrawn", ((JsObject)july["answers"]!).Get("CCC"));
            Assert.Equal(15.0, Js.Num(Helpers.C(state, "CCC")!.Get("pres")));
        }
    }

    [Theory]
    [InlineData("AAA", true)]
    [InlineData("CCC", false)]
    public void TheAiUsesTheSameThresholdAndPolicy(string wearer, bool ends)
    {
        var state = Build(null);
        WarOf(state)["ws"] = 40.0;
        Wear(state, wearer, 70);
        GreatWar.ExitMonth(state);
        Assert.Equal(ends, ((List<object?>)state.G["wars"]!).Count == 0);
        if (!ends) Assert.Equal(new object?[] { "AAA" }, (List<object?>)WarOf(state)["att"]!);
    }
    private static void Wear(State state, string tag, double value) =>
        ((JsObject)((JsObject)WarOf(state)["july"]!)["wear"]!)[tag] = value;

    private static JsObject WarOf(State state) => (JsObject)((List<object?>)state.G["wars"]!)[0]!;

    private static State Build(string? player, params (string O, string C)[] provinces)
    {
        var map = new JsObject();
        for (var i = 0; i < provinces.Length; i++)
            map[$"{i + 1}"] = new JsObject { ["o"] = provinces[i].O, ["ctl"] = provinces[i].C };
        var nations = new JsObject();
        foreach (var (tag, name) in new[] { ("AAA", "Aland"), ("BBB", "Bland"), ("CCC", "Cland") })
            nations[tag] = Country(tag, name, player != tag);
        return new State(new JsObject
        {
            ["t"] = 200.0, ["player"] = player, ["prov"] = map, ["ev"] = new JsObject(),
            ["log"] = new List<object?>(), ["msgs"] = new List<object?>(),
            ["wars"] = new List<object?> { War() }, ["gp"] = new List<object?> { "AAA", "BBB" }, ["c"] = nations,
        });
    }

    private static JsObject Country(string tag, string name, bool ai) => new()
    {
        ["tag"] = tag, ["n"] = name, ["alive"] = true, ["ai"] = ai, ["pres"] = 20.0, ["we"] = 0.0,
        ["war"] = new List<object?> { "w1" }, ["truce"] = new JsObject(),
        ["stat"] = new JsObject { ["inc"] = 100.0, ["net"] = 0.0, ["gov"] = 0.0 },
    };

    private static JsObject War() => new()
    {
        ["id"] = "w1", ["att"] = new List<object?> { "AAA", "CCC" }, ["def"] = new List<object?> { "BBB" },
        ["start"] = 199.0, ["ws"] = 0.0, ["goal"] = new JsObject { ["k"] = "humble", ["tag"] = "BBB", ["hist"] = 1.0 },
        ["july"] = new JsObject { ["wear"] = new JsObject { ["AAA"] = 0.0, ["BBB"] = 0.0, ["CCC"] = 0.0 },
            ["answers"] = new JsObject(), ["general"] = false },
    };}
