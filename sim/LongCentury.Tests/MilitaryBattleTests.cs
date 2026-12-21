#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class MilitaryBattleTests
{
    private static JsObject Unit(double str = 10, double org = .8) =>
        new() { ["k"] = "inf", ["str"] = str, ["org"] = org };

    private static JsObject Country(string tag, string name, bool atWar) =>
        new()
        {
            ["tag"] = tag, ["n"] = name, ["civ"] = 1.0, ["ally"] = new List<object?>(),
            ["war"] = atWar ? new List<object?> { 1.0 } : new List<object?>(),
            ["tech"] = new JsObject(), ["we"] = 0.0, ["stat"] = new JsObject { ["pop"] = 3500.0 },
        };

    private static State BattleState(bool hostile = true, bool secondArmy = true, double str = .1, double org = .9)
    {
        var provinces = new JsObject();
        foreach (var id in World.Map.Order)
            provinces[id] = new JsObject
            {
                ["id"] = id, ["o"] = "DEF", ["ctl"] = "DEF", ["t"] = "p", ["rail"] = 0.0,
                ["fort"] = 0.0, ["n"] = id == "LON" ? "London" : id,
                ["pops"] = new List<object?> { new JsObject { ["t"] = "SOL", ["n"] = 100.0 } },
            };
        var armies = new List<object?>
        {
            new JsObject
            {
                ["id"] = 1.0, ["o"] = "ATK", ["loc"] = "LON", ["naval"] = false,
                ["u"] = new List<object?> { Unit(str, org) }, ["dig"] = 0.0,
            },
        };
        if (secondArmy)
            armies.Add(new JsObject
            {
                ["id"] = 2.0, ["o"] = hostile ? "DEF" : "ATK", ["loc"] = "LON", ["naval"] = false,
                ["u"] = new List<object?> { Unit(str, org) }, ["dig"] = 0.0,
            });
        var countries = hostile
            ? new JsObject { ["ATK"] = Country("ATK", "Attackers", true), ["DEF"] = Country("DEF", "Defenders", true) }
            : new JsObject { ["ATK"] = Country("ATK", "Attackers", false) };
        var g = new JsObject
        {
            ["t"] = 12.0, ["seed"] = 7.0, ["player"] = "AAA", ["msgs"] = new List<object?>(),
            ["log"] = new List<object?>(), ["armies"] = armies, ["prov"] = provinces, ["c"] = countries,
            ["wars"] = hostile ? new List<object?> { new JsObject { ["id"] = 1.0, ["att"] = new List<object?> { "ATK" }, ["def"] = new List<object?> { "DEF" } } } : new List<object?>(),
            ["battles"] = new List<object?>(), ["bt"] = new List<object?>(),
            ["bs"] = new JsObject { ["n"] = 0.0, ["m"] = 0.0 },
        };
        return new State(g);
    }

    [Fact]
    public void LandBattleTickDoesNothingWithOneArmy()
    {
        var state = BattleState(secondArmy: false);
        Military.LandBattleTick(state);
        Assert.Empty((List<object?>)state.G["bt"]!);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        Assert.Equal(.1, Js.Num(((JsObject)((List<object?>)army["u"]!)[0]!)["str"]));
    }

    [Fact]
    public void LandBattleTickSkipsFriendlyArmies()
    {
        var state = BattleState(hostile: false);
        Military.LandBattleTick(state);
        Assert.Empty((List<object?>)state.G["bt"]!);
        Assert.Empty((List<object?>)state.G["battles"]!);
    }

    [Fact]
    public void LandBattleTickStartsBattleAndRecordsBothSides()
    {
        var state = BattleState();
        Military.LandBattleTick(state);
        var record = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["bt"]!));
        Assert.Equal("LON", record["p"]);
        Assert.Equal(0.0, record["nv"]);
        Assert.Equal(1.0, record["m"]);
        Assert.Equal("ATK", Assert.Single((List<object?>)record["a"]!));
        Assert.Equal("DEF", Assert.Single((List<object?>)record["d"]!));
        Assert.True(Js.Num(record["la"]) > 0);
        Assert.True(Js.Num(record["ld"]) > 0);
        Assert.Null(record["end"]);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        Assert.True(Js.Num(((JsObject)((List<object?>)army["u"]!)[0]!)["str"]) < .1);
    }

    [Fact]
    public void BattleTickMatchesLandBattleTickOnALandBattle()
    {
        var landOnly = BattleState();
        var both = BattleState();
        Military.LandBattleTick(landOnly);
        Military.BattleTick(both);
        Assert.Equal(landOnly.FullText(), both.FullText());
    }

    [Fact]
    public void BattleTickDropsRecordsFromEarlierMonths()
    {
        var state = BattleState(secondArmy: false);
        ((List<object?>)state.G["bt"]!).Add(new JsObject
        {
            ["p"] = "LON", ["nv"] = 0.0, ["tm"] = 1.0, ["m"] = 1.0,
            ["a"] = new List<object?>(), ["d"] = new List<object?>(),
        });
        Military.BattleTick(state);
        Assert.Empty((List<object?>)state.G["bt"]!);
    }

    [Fact]
    public void LandBattleTickKeepsNavalRecordsInLandOnlyMode()
    {
        var state = BattleState(secondArmy: false);
        var nav = new JsObject
        {
            ["p"] = "LON", ["nv"] = 1.0, ["tm"] = 1.0, ["m"] = 1.0,
            ["a"] = new List<object?>(), ["d"] = new List<object?>(),
        };
        ((List<object?>)state.G["bt"]!).Add(nav);
        Military.LandBattleTick(state);
        Assert.Same(nav, Assert.Single((List<object?>)state.G["bt"]!));
    }

    [Fact]
    public void LandBattleTickSettlesWhenLineBreaks()
    {
        var state = BattleState(str: 10, org: .8);
        Military.LandBattleTick(state);
        Assert.Empty((List<object?>)state.G["bt"]!);
        var battle = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["battles"]!));
        Assert.Equal("LON", battle["p"]);
        Assert.Equal("Battle of London", battle["n"]);
        Assert.Equal(1.0, battle["m"]);
        Assert.Equal(0.0, battle["la"]);
        Assert.Equal(0.0, battle["ld"]);
        var stats = Assert.IsType<JsObject>(state.G["bs"]);
        Assert.Equal(1.0, stats["n"]);
        Assert.Equal(1.0, stats["m"]);
    }
}
