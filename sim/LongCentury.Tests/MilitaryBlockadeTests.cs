#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class MilitaryBlockadeTests
{
    private static JsObject Unit(string kind = "frig", double str = 10, double org = 1) =>
        new() { ["k"] = kind, ["str"] = str, ["org"] = org };

    private static JsObject Fleet(string tag, string loc, params JsObject[] units) =>
        new()
        {
            ["o"] = tag, ["loc"] = loc, ["naval"] = true, ["path"] = new List<object?>(),
            ["u"] = new List<object?>(units.Length == 0 ? new[] { Unit() } : units),
        };

    private static JsObject Country(string tag, string name) =>
        new()
        {
            ["tag"] = tag, ["n"] = name, ["alive"] = 1.0, ["war"] = new List<object?> { 1.0 },
            ["ally"] = new List<object?>(), ["tech"] = new JsObject(), ["blkIn"] = 0.0,
        };

    private static JsObject Coast(string id, string owner, string controller, double pop, bool sea = true) =>
        new()
        {
            ["id"] = id, ["n"] = id, ["o"] = owner, ["ctl"] = controller, ["sea"] = sea,
            ["waste"] = false, ["pop"] = pop, ["pops"] = new List<object?>(),
        };

    private static State Build(string player, List<object?> provinces, List<object?>? fleets = null)
    {
        var prov = new JsObject();
        foreach (var item in provinces) prov[((JsObject)item!)["id"]!.ToString()!] = item;
        var countries = new JsObject
        {
            ["AAA"] = Country("AAA", "Coastland"), ["BBB"] = Country("BBB", "Blockaders"),
            ["CCC"] = Country("CCC", "Playerland"),
        };
        return new State(new JsObject
        {
            ["t"] = 10.0, ["seed"] = 7.0, ["player"] = player, ["msgs"] = new List<object?>(),
            ["log"] = new List<object?>(), ["armies"] = fleets ?? new List<object?>(), ["prov"] = prov,
            ["c"] = countries,
            ["wars"] = new List<object?>
            {
                new JsObject { ["id"] = 1.0, ["att"] = new List<object?> { "AAA" }, ["def"] = new List<object?> { "BBB" }, ["ws"] = 0.0 },
            },
        });
    }

    [Fact]
    public void MilitaryUnitStrengthSumsAttackAndDefenseTimesStrengthAndOrg()
    {
        var unit = Unit("inf", 10, 1);
        Assert.Equal(60.0, Military.MilitaryUnitStrength(null, unit), 10);
        unit["org"] = .5;
        Assert.Equal(42.0, Military.MilitaryUnitStrength(null, unit), 10);
    }

    [Fact]
    public void BlockadeMonthReportsHostileFleetShareAccessAndStrength()
    {
        var state = Build("CCC", [Coast("SEA1", "AAA", "AAA", 100)], [Fleet("BBB", "SEA1")]);
        Military.BlockadeMonth(state);
        var a = Helpers.C(state, "AAA")!;
        var blk = Assert.IsType<JsObject>(a["blk"]);
        Assert.Equal(1.0, blk["share"]);
        Assert.Equal("BBB", blk["by"]);
        Assert.Equal(.15, Js.Num(a["access"]), 10);
        Assert.Equal(1.0, Helpers.C(state, "BBB")!["blkIn"]);
        var war = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["wars"]!));
        Assert.Equal(-1.0, war["ws"]);
    }

    [Fact]
    public void BlockadeMonthIgnoresFriendlyAndRebelFleets()
    {
        var friendly = Fleet("AAA", "SEA1");
        var rebels = Fleet("AAA", "SEA1");
        rebels["reb"] = 1.0;
        var state = Build("CCC", [Coast("SEA1", "AAA", "AAA", 100)], [friendly, rebels]);
        Military.BlockadeMonth(state);
        var a = Helpers.C(state, "AAA")!;
        var blk = Assert.IsType<JsObject>(a["blk"]);
        Assert.Equal(0.0, blk["share"]);
        Assert.Null(blk["by"]);
        Assert.Equal(1.0, a["access"]);
        Assert.Equal(0.0, Helpers.C(state, "AAA")!["blkIn"]);
    }

    [Fact]
    public void BlockadeMonthCountsUncontrolledCoastInTotalOnly()
    {
        var state = Build("CCC",
            [Coast("SEA1", "AAA", "AAA", 100), Coast("SEA2", "AAA", "BBB", 50)],
            [Fleet("BBB", "SEA1")]);
        Military.BlockadeMonth(state);
        var a = Helpers.C(state, "AAA")!;
        var blk = Assert.IsType<JsObject>(a["blk"]);
        Assert.Equal(100.0 / 150.0, Js.Num(blk["share"]), 10);
        Assert.Equal("BBB", blk["by"]);
        Assert.Equal(1 - 100.0 / 150.0 * .85, Js.Num(a["access"]), 10);
        Assert.Equal(100.0 / 150.0, Js.Num(Helpers.C(state, "BBB")!["blkIn"]), 10);
    }

    [Fact]
    public void BlockadeMonthPicksOnlyTheStrongestHostileFleet()
    {
        var weak = Fleet("BBB", "SEA1", Unit("frig", 1, 1));
        var strong = Fleet("BBB", "SEA1", Unit("frig", 10, 1));
        var state = Build("CCC", [Coast("SEA1", "AAA", "AAA", 100)], [weak, strong]);
        Military.BlockadeMonth(state);
        var a = Helpers.C(state, "AAA")!;
        Assert.Equal("BBB", ((JsObject)a["blk"]!)["by"]);
        Assert.Equal(1.0, Helpers.C(state, "BBB")!["blkIn"]);
    }

    [Fact]
    public void BlockadeMonthMessagesPlayerWhenBlockadeStartsAndLifts()
    {
        var sea = Coast("SEA1", "AAA", "AAA", 100);
        var state = Build("AAA", [sea], [Fleet("BBB", "SEA1")]);
        Military.BlockadeMonth(state);
        var msgs = (List<object?>)state.G["msgs"]!;
        Assert.Equal("Our ports are blockaded by Blockaders: trade is strangled.", ((JsObject)msgs[0]!)["txt"]);
        sea["ctl"] = "BBB";
        ((List<object?>)state.G["armies"]!).Clear();
        Military.BlockadeMonth(state);
        Assert.Equal("The blockade of our ports is lifted.", ((JsObject)msgs[0]!)["txt"]);
        Assert.Equal(1.0, Helpers.C(state, "AAA")!["access"]);
    }

    [Fact]
    public void BlockadeMonthMessagesPlayerWhenOwnFleetStartsBlockade()
    {
        var state = Build("BBB", [Coast("SEA1", "AAA", "AAA", 100)], [Fleet("BBB", "SEA1")]);
        Military.BlockadeMonth(state);
        var msgs = (List<object?>)state.G["msgs"]!;
        Assert.Equal("Our fleet now blockades Coastland.", ((JsObject)msgs[0]!)["txt"]);
        Military.BlockadeMonth(state);
        Assert.Single(msgs);
    }
}
