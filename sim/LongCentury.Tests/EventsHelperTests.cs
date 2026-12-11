#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD14a: the dependency-free event helpers from src/events.js.</summary>
public sealed class EventsHelperTests
{
    private static State MakeState()
    {
        var g = (JsObject)Canon.Parse("""
        {"t":0,"player":null,"gp":[],"msgs":[],"armies":[],"wars":[],"c":{
         "AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":true,"cap":"P1","infamy":0,"war":["w1"],"tech":{},"civ":false},
         "BBB":{"tag":"BBB","n":"Bland","alive":true,"ai":true,"cap":"P2","infamy":1,"war":["w1"],"tech":{},"civ":false},
         "CCC":{"tag":"CCC","n":"Cland","alive":true,"ai":true,"cap":"SEN","infamy":0,"war":[],"tech":{},"civ":false}},
         "prov":{
          "P1":{"id":"P1","n":"One","o":"AAA","ctl":"AAA","core":["AAA"],"build":[],"pop":10,"f":""},
          "P2":{"id":"P2","n":"Two","o":"BBB","ctl":"BBB","core":["BBB"],"build":[],"pop":7,"f":""},
          "SEN":{"id":"SEN","n":"Senegal","o":null,"ctl":null,"core":[],"build":[],"pop":5,"f":"U"},
          "GLD":{"id":"GLD","n":"Gold Coast","o":null,"ctl":null,"core":[],"build":[],"pop":20,"f":"U"},
          "KEN":{"id":"KEN","n":"Kenya","o":null,"ctl":null,"core":[],"build":[],"pop":9,"f":"U"},
          "XXX":{"id":"XXX","n":"Elsewhere","o":null,"ctl":null,"core":[],"build":[],"pop":50,"f":"U"},
          "OWN":{"id":"OWN","n":"Owned","o":"AAA","ctl":"AAA","core":["AAA"],"build":[],"pop":30,"f":"U"},
          "WST":{"id":"WST","n":"Waste","o":null,"ctl":null,"core":[],"build":[],"pop":40,"f":"U","waste":true}}}
        """)!;
        return new State(g);
    }

    private static JsObject AddArmy(State state, string tag, string location, int infantry,
        bool naval = false, bool rebel = false)
    {
        var id = "a" + Js.Str(state.Uid);
        state.Uid += 1;
        var units = new List<object?>();
        for (var i = 0; i < infantry; i++)
            units.Add(new JsObject { ["k"] = "inf", ["str"] = 1.0, ["org"] = 1.0 });
        var army = new JsObject
        {
            ["id"] = id, ["o"] = tag, ["loc"] = location, ["u"] = units, ["naval"] = naval,
            ["dest"] = null, ["path"] = new List<object?>(), ["eta"] = 0.0, ["siege"] = 0.0, ["gen"] = null,
        };
        if (rebel) army["reb"] = new JsObject { ["key"] = "I:REA", ["vs"] = "AAA" };
        ((List<object?>)state.G["armies"]!).Add(army);
        return army;
    }

    private static int UnitCount(JsObject army, string kind) =>
        ((List<object?>)army["u"]!).Cast<JsObject>().Count(unit => Js.Str(unit.Get("k")) == kind);

    [Fact]
    public void AnnexAllMovesEveryProvinceAndEndsAnEmptyNation()
    {
        var state = MakeState();
        Events.AnnexAll(state, "AAA", "BBB");
        Assert.Equal("AAA", Helpers.P(state, "P2")!.Get("o"));
        Assert.Equal("AAA", Helpers.P(state, "P2")!.Get("ctl"));
        Assert.Contains("AAA", (List<object?>)Helpers.P(state, "P2")!["core"]!);
        Assert.False(Js.Truthy(Helpers.C(state, "BBB")!.Get("alive")));
    }

    [Fact]
    public void PlebisciteDoGuardsOwnerAndLivingTarget()
    {
        var state = MakeState();
        Assert.True(Events.PlebisciteDo(state, "AAA", "P2"));
        Assert.Equal("AAA", Helpers.P(state, "P2")!.Get("o"));

        var fresh = MakeState();
        Assert.False(Events.PlebisciteDo(fresh, "AAA", "SEN"));
        Assert.False(Events.PlebisciteDo(fresh, "AAA", "P1"));
        Helpers.C(fresh, "BBB")!["alive"] = false;
        Assert.False(Events.PlebisciteDo(fresh, "BBB", "P1"));
    }

    [Fact]
    public void AnnexSphereAddsFiveInfamy()
    {
        var state = MakeState();
        Events.AnnexSphereDo(state, "AAA", "BBB");
        Assert.Equal(5.0, Js.Num(Helpers.C(state, "AAA")!.Get("infamy")));
        Assert.False(Js.Truthy(Helpers.C(state, "BBB")!.Get("alive")));
    }

    [Fact]
    public void RebelsInBuildsInfantryThenCavalry()
    {
        var state = MakeState();
        Events.RebelsIn(state, "DEL", "GBR", 2, 1);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        Assert.Equal("REB", army.Get("o"));
        Assert.Equal("DEL", army.Get("loc"));
        Assert.Equal(2, UnitCount(army, "inf"));
        Assert.Equal(1, UnitCount(army, "cav"));
        var rebel = (JsObject)army["reb"]!;
        Assert.Equal("I:REA", rebel.Get("key"));
        Assert.Equal("GBR", rebel.Get("vs"));
    }

    [Fact]
    public void MutinySplitsDelhiAndCalcutta()
    {
        var state = MakeState();
        Events.Mutiny(state, 5);
        var armies = ((List<object?>)state.G["armies"]!).Cast<JsObject>().ToList();
        Assert.Equal(2, armies.Count);
        Assert.Equal(5, UnitCount(armies[0], "inf"));
        Assert.Equal(1, UnitCount(armies[0], "cav"));
        Assert.Equal(3, UnitCount(armies[1], "inf"));
        Assert.Equal(1, UnitCount(armies[1], "cav"));
    }

    [Fact]
    public void LandPowCountsOnlyLivingLandArmies()
    {
        var state = MakeState();
        AddArmy(state, "AAA", "P1", 2);
        AddArmy(state, "AAA", "P1", 5, naval: true);
        AddArmy(state, "AAA", "P1", 5, rebel: true);
        AddArmy(state, "BBB", "P2", 1);
        Assert.True(Events.LandPow(state, "AAA") > 0);
        Assert.True(Events.LandPow(state, "AAA") > Events.LandPow(state, "BBB"));
    }

    [Fact]
    public void StayOutKeepsTheOriginalSides()
    {
        var state = MakeState();
        var war = new JsObject
        {
            ["id"] = "w1",
            ["att"] = new List<object?> { "AAA", "BBB" },
            ["def"] = new List<object?> { "CCC" },
        };
        Events.StayOut(state, war, new[] { "AAA", "BBB" });
        Assert.Equal(new[] { "AAA" }, ((List<object?>)war["att"]!).Cast<string>());
        Assert.Equal(new[] { "CCC" }, ((List<object?>)war["def"]!).Cast<string>());
        Assert.Empty((List<object?>)Helpers.C(state, "BBB")!["war"]!);
        Assert.Single((List<object?>)Helpers.C(state, "AAA")!["war"]!);
    }

    [Fact]
    public void ClaimAfricaTakesTheRichestFreeProvinces()
    {
        var state = MakeState();
        var country = Helpers.C(state, "CCC")!;
        Assert.Equal(1, Events.ClaimAfrica(state, country, 1));
        Assert.Equal("CCC", ((JsObject)Helpers.P(state, "GLD")!["colz"]!).Get("tag"));
        Assert.False(Js.Truthy(Helpers.P(state, "XXX")!.Get("colz")));
        Assert.False(Js.Truthy(Helpers.P(state, "OWN")!.Get("colz")));
        Assert.False(Js.Truthy(Helpers.P(state, "WST")!.Get("colz")));
        Assert.Equal(2, Events.ClaimAfrica(state, country, 10));
        Assert.NotNull(Helpers.P(state, "KEN")!.Get("colz"));
        Assert.NotNull(Helpers.P(state, "SEN")!.Get("colz"));
    }
}
