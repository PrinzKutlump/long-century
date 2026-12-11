#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD14b engine: nation factory, cards, decision flow and accessors from src/events.js.</summary>
public sealed class EventsEngineTests
{
    private static State MakeState()
    {
        var g = (JsObject)Canon.Parse("""
        {"t":5,"seed":1,"player":"AAA","price":{},"msgs":[],"armies":[],"wars":[],"ev":{},"c":{
         "AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":false,"cap":"P1","lit":.5,"civ":true,
                "rel":{"BBB":0,"CCC":0},"stat":{"inc":100,"pop":10},"tech":{},"reforms":{},"war":[]},
         "BBB":{"tag":"BBB","n":"Bland","alive":true,"ai":true,"cap":"SEN","lit":.4,"civ":false,
                "rel":{"AAA":0,"CCC":0},"stat":{"inc":50,"pop":5},"tech":{},"reforms":{},"war":[]},
         "CCC":{"tag":"CCC","n":"Cland","alive":true,"ai":true,"cap":"KEN","lit":.3,"civ":false,
                "rel":{"AAA":0,"BBB":0},"stat":{"inc":20,"pop":2},"tech":{},"reforms":{},"war":[]}},
         "prov":{
          "P1":{"id":"P1","n":"One","o":"AAA","ctl":"AAA","core":["AAA"],"build":[],"pop":10,"f":""},
          "P2":{"id":"P2","n":"Two","o":"AAA","ctl":"AAA","core":["AAA"],"build":[],"pop":7,"f":""},
          "KEN":{"id":"KEN","n":"Kenya","o":"CCC","ctl":"CCC","core":["CCC"],"build":[],"pop":2,"f":""}}}
        """)!;
        return new State(g);
    }

    private static JsObject Spec(string tag, string gov = "dem", string ideo = "CON") => new()
    {
        ["tag"] = tag, ["n"] = "Newland", ["adj"] = "New", ["col"] = "#fff", ["cap"] = "P1",
        ["gov"] = gov, ["ideo"] = ideo, ["cul"] = "american", ["acc"] = new List<object?>(),
        ["lit"] = .5, ["civ"] = true, ["pres"] = 10.0,
        ["tech"] = new List<object?> { 0.0, 0.0, 0.0, 0.0, 0.0 },
    };

    [Fact]
    public void MkNationWritesTheJsKeyOrder()
    {
        var state = MakeState();
        var nation = Events.MkNation(state, Spec("CSA"));
        var keys = nation.Select(entry => entry.Key).ToList();
        Assert.Equal(new[] { "tag", "modern", "modRef", "aiResearchBias", "n" }, keys.Take(5));
        Assert.Equal("impSh", keys[^1]);
        Assert.Equal("CSA", nation.Get("tag"));
        Assert.Equal(100.0, Js.Num(nation.Get("modern")));
        Assert.True(Js.Num(nation.Get("elect")) >= 24);
        Assert.Equal(2.0, Js.Num(((JsObject)nation["reforms"]!).Get("press")));
    }

    [Fact]
    public void SpawnNationCopiesTheParentAndTransfersProvinces()
    {
        var state = MakeState();
        var parent = Helpers.C(state, "AAA")!;
        parent["tech"] = new JsObject { ["mil1"] = 1.0 };
        parent["reforms"] = new JsObject { ["vote"] = 2.0 };
        ((JsObject)parent["stat"]!)["inc"] = 100.0;

        var nation = Events.SpawnNation(state, "CSA", "Confederate States", "Confederate", "#888",
            "american", "dem", "CON", new[] { "P2" }, "AAA");

        Assert.Same(nation, Helpers.C(state, "CSA"));
        Assert.Equal(1.0, Js.Num(((JsObject)nation["tech"]!).Get("mil1")));
        Assert.Equal(2.0, Js.Num(((JsObject)nation["reforms"]!).Get("vote")));
        Assert.Equal("CSA", Helpers.P(state, "P2")!.Get("o"));
        Assert.True(Js.Truthy(nation.Get("ai")));
        Assert.Equal(300.0, Js.Num(nation.Get("tr")));
        Assert.Equal(7.0, Js.Num(((JsObject)nation["stat"]!).Get("pop")));
        var relations = (JsObject)nation["rel"]!;
        Assert.Equal(new[] { "AAA", "BBB", "CCC", "CSA" }, relations.Select(entry => entry.Key));
        Assert.Equal(0.0, Js.Num(relations.Get("AAA")));
        Assert.Equal(0.0, Js.Num(((JsObject)Helpers.C(state, "AAA")!["rel"]!).Get("CSA")));
    }

    [Fact]
    public void CardsOpenChooseAndDefault()
    {
        var state = MakeState();
        var context = new JsObject { ["a"] = "sphere", ["t"] = "BBB", ["lord"] = "AAA" };
        var card = new JsObject
        {
            ["kind"] = "dec", ["ctx"] = context, ["title"] = "A choice", ["txt"] = "Pick",
            ["def"] = "no",
            ["opts"] = new List<object?>
            {
                new JsObject { ["k"] = "yes", ["label"] = "Yes", ["txt"] = "y" },
                new JsObject { ["k"] = "no", ["label"] = "No", ["txt"] = "n" },
            },
        };
        Assert.True(Events.CardOpen(state, card));
        Assert.False(Events.CardOpen(state, card));
        Assert.Equal("A choice", ((JsObject)state.G["card"]!).Get("title"));

        var chosen = Events.CardChoose(state, "yes")!;
        Assert.Equal("yes", chosen.Get("k"));
        Assert.False(Js.Truthy(state.G.Get("card")));
        Assert.Single((List<object?>)state.G["choices"]!);
        Assert.Equal("AAA", Helpers.C(state, "BBB")!.Get("sphere"));

        Assert.True(Events.CardOpen(state, card));
        Events.CardDefault(state);
        Assert.False(Js.Truthy(state.G.Get("card")));
        Assert.Equal("no", ((JsObject)((List<object?>)state.G["choices"]!)[1]!).Get("k"));
    }

    [Fact]
    public void AskHumanOnlyOpensForTheHumanSeat()
    {
        var state = MakeState();
        var context = new JsObject { ["a"] = "join" };
        Assert.False(Events.AskHuman(state, "BBB", context, "T", "x", ("Y", ""), ("N", "")));
        Assert.True(Events.AskHuman(state, "AAA", context, "T", "x", ("Y", ""), ("N", "")));
        Assert.True(Js.Truthy(state.G.Get("card")));
    }

    [Fact]
    public void PullInJoinsAnAiNationImmediately()
    {
        var state = MakeState();
        var war = new JsObject
        {
            ["id"] = "w1", ["att"] = new List<object?> { "AAA" }, ["def"] = new List<object?> { "BBB" },
        };
        Events.PullIn(state, war, "CCC", 1);
        Assert.Contains("CCC", (List<object?>)war["att"]!);
        Assert.Contains("w1", (List<object?>)Helpers.C(state, "CCC")!["war"]!);
        Assert.False(Js.Truthy(state.G.Get("card")));
    }

    [Fact]
    public void PlebisciteAsksTheHumanThenTransfers()
    {
        var state = MakeState();
        Assert.True(Events.Plebiscite(state, "CCC", "P1"));
        Assert.True(Js.Truthy(state.G.Get("card")));
        Events.CardChoose(state, "yes");
        Assert.Equal("CCC", Helpers.P(state, "P1")!.Get("o"));
    }

    [Fact]
    public void AccessorsFollowTheJsRules()
    {
        var state = MakeState();
        Assert.Equal(100.0, Events.IncOf(Helpers.C(state, "AAA")!));
        Helpers.C(state, "AAA")!["tr"] = 0.0;
        Events.Pay(Helpers.C(state, "AAA")!, 25);
        Assert.Equal(-25.0, Js.Num(Helpers.C(state, "AAA")!.Get("tr")));
        Events.EvAt(state, "x", 3);
        Assert.Equal(8.0, Js.Num(((JsObject)state.G["evWait"]!).Get("x")));
    }
}
