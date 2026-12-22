#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-EventsWar (B565): pin the current behaviour of Events.War.cs.</summary>
[Collection("Static event tables")]
public sealed class EventsWarTests
{
    private static State MakeState()
    {
        var g = (JsObject)Canon.Parse("""
        {"t":10,"seed":12345,"player":"AAA","price":{},"msgs":[],"log":[],"armies":[],"wars":[],"ev":{},"gp":[],
         "c":{
          "AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":false,"cap":"P1","infamy":0,"war":[],"ally":[],"rel":{},"truce":{},"pres":10,"tr":100,"stat":{"inc":10}},
          "BBB":{"tag":"BBB","n":"Bland","alive":true,"ai":true,"cap":"P2","infamy":0,"war":[],"ally":[],"rel":{},"truce":{},"pres":10,"tr":100,"stat":{"inc":10}},
          "CCC":{"tag":"CCC","n":"Cland","alive":true,"ai":true,"cap":"KEN","infamy":0,"war":[],"ally":[],"rel":{},"truce":{},"pres":10,"tr":100,"stat":{"inc":10}},
          "DDD":{"tag":"DDD","n":"Dland","alive":true,"ai":true,"cap":"XXX","infamy":0,"war":[],"ally":[],"rel":{},"truce":{},"pres":10,"tr":100,"stat":{"inc":10}}},
         "prov":{
          "P1":{"id":"P1","n":"One","o":"AAA","ctl":"AAA","core":["AAA"],"build":[],"pop":10,"f":""},
          "P2":{"id":"P2","n":"Two","o":"BBB","ctl":"BBB","core":["BBB"],"build":[],"pop":7,"f":""},
          "KEN":{"id":"KEN","n":"Kenya","o":"CCC","ctl":"CCC","core":["CCC"],"build":[],"pop":9,"f":""},
          "SEN":{"id":"SEN","n":"Senegal","o":null,"ctl":null,"core":[],"build":[],"pop":5,"f":"U"},
          "XXX":{"id":"XXX","n":"Elsewhere","o":"DDD","ctl":"DDD","core":["DDD"],"build":[],"pop":20,"f":""}}}
        """)!;
        return new State(g);
    }

    private static JsObject War(string id, string attacker, string defender) => new()
    {
        ["id"] = id, ["att"] = new List<object?> { attacker }, ["def"] = new List<object?> { defender },
    };

    private static JsObject Card(State state) => (JsObject)state.G["card"]!;

    private static string[] Strings(object? value) => ((List<object?>)value!).Cast<string>().ToArray();

    [Fact]
    public void PullInJoinsAliveAiNationOnceOnTheRequestedSide()
    {
        var state = MakeState();
        var war = War("w1", "AAA", "BBB");
        Events.PullIn(state, war, "CCC", 2);
        Events.PullIn(state, war, "CCC", 2);
        Assert.Equal(new[] { "BBB", "CCC" }, Strings(war["def"]));
        Assert.Equal(new[] { "w1" }, Strings(Helpers.C(state, "CCC")!["war"]));
        Assert.Equal(new[] { "AAA" }, Strings(war["att"]));
        Assert.False(Js.Truthy(state.G.Get("card")));
    }

    [Fact]
    public void PullInOpensJoinCardForHumanSeatAndDoesNotJoin()
    {
        var state = MakeState();
        var war = War("w9", "BBB", "CCC");
        Events.PullIn(state, war, "AAA", 1);
        var card = Card(state);
        var context = (JsObject)card["ctx"]!;
        Assert.Equal("dec", card.Get("kind"));
        Assert.Equal("join", context.Get("a"));
        Assert.Equal("w9", context.Get("w"));
        Assert.Equal("AAA", context.Get("t"));
        Assert.Equal(1.0, Js.Num(context.Get("side")));
        Assert.Equal("Called into a war", card.Get("title"));
        Assert.Equal("Bland and Cland are at war, and Bland calls on us.", card.Get("txt"));
        Assert.Equal("yes", card.Get("def"));
        var options = ((List<object?>)card["opts"]!).Cast<JsObject>().ToList();
        Assert.Equal(new[] { "yes", "no" }, options.Select(o => Js.Str(o.Get("k"))));
        Assert.Equal("Join the war", options[0].Get("label"));
        Assert.Equal("Stay out", options[1].Get("label"));
        Assert.Empty(Strings(Helpers.C(state, "AAA")!["war"]));
        Assert.Equal(new[] { "BBB" }, Strings(war["att"]));
    }

    [Fact]
    public void ToSphereSetsSphereAndClearsOverlordForAiNation()
    {
        var state = MakeState();
        var country = Helpers.C(state, "CCC")!;
        country["sphere"] = "ZZZ";
        country["overlord"] = "ZZZ";
        Events.ToSphere(state, "CCC", "BBB");
        Assert.Equal("BBB", country.Get("sphere"));
        Assert.Null(country.Get("overlord"));
        Assert.False(Js.Truthy(state.G.Get("card")));
    }

    [Fact]
    public void ToSphereOpensLeadershipCardForHumanNation()
    {
        var state = MakeState();
        Events.ToSphere(state, "AAA", "BBB");
        var card = Card(state);
        var context = (JsObject)card["ctx"]!;
        Assert.Equal("sphere", context.Get("a"));
        Assert.Equal("AAA", context.Get("t"));
        Assert.Equal("BBB", context.Get("lord"));
        Assert.Equal("A great neighbour offers its leadership", card.Get("title"));
        Assert.Equal("Bland claims leadership over us.", card.Get("txt"));
        var options = ((List<object?>)card["opts"]!).Cast<JsObject>().ToList();
        Assert.Equal(new[] { "Accept", "Refuse" }, options.Select(o => Js.Str(o.Get("label"))));
        Assert.False(Js.Truthy(Helpers.C(state, "AAA")!.Get("sphere")));
    }

    [Fact]
    public void ToAnnexTransfersAllProvincesForAiTarget()
    {
        var state = MakeState();
        Events.ToAnnex(state, "AAA", "CCC", "Union with Aland");
        var kenya = Helpers.P(state, "KEN")!;
        Assert.Equal("AAA", kenya.Get("o"));
        Assert.Equal("AAA", kenya.Get("ctl"));
        Assert.Contains("AAA", Strings(kenya["core"]));
        var target = Helpers.C(state, "CCC")!;
        Assert.False(Js.Truthy(target.Get("alive")));
        Assert.Empty((List<object?>)target["bq"]!);
        var msg = (JsObject)((List<object?>)state.G["msgs"]!)[0]!;
        Assert.Equal("Cland has ceased to exist.", msg.Get("txt"));
        Assert.False(Js.Truthy(state.G.Get("card")));
    }

    [Fact]
    public void ToAnnexOpensCardForHumanTargetWithTitle()
    {
        var state = MakeState();
        state.G["player"] = "CCC";
        Helpers.C(state, "CCC")!["ai"] = false;
        Events.ToAnnex(state, "AAA", "CCC", null);
        var card = Card(state);
        var context = (JsObject)card["ctx"]!;
        Assert.Equal("annex", context.Get("a"));
        Assert.Equal("AAA", context.Get("lord"));
        Assert.Equal("CCC", context.Get("t"));
        Assert.Equal("Union with Aland", card.Get("title"));
        Assert.Equal("Aland asks us to join it outright.", card.Get("txt"));
        Assert.Equal("CCC", Helpers.P(state, "KEN")!.Get("o"));
    }

    [Fact]
    public void DecRunIgnoresNonYesAndHandlesSphereAndUnknownActions()
    {
        var state = MakeState();
        var sphere = new JsObject { ["a"] = "sphere", ["t"] = "CCC", ["lord"] = "BBB" };
        Events.DecRun(state, sphere, "no");
        Assert.False(Js.Truthy(Helpers.C(state, "CCC")!.Get("sphere")));
        Events.DecRun(state, new JsObject { ["a"] = "unknown", ["t"] = "CCC" }, "yes");
        Events.DecRun(state, sphere, "yes");
        var country = Helpers.C(state, "CCC")!;
        Assert.Equal("BBB", country.Get("sphere"));
        Assert.Null(country.Get("overlord"));
    }

    [Fact]
    public void DecRunJoinBranchAddsNationToMatchingWar()
    {
        var state = MakeState();
        var war = War("w1", "AAA", "BBB");
        ((List<object?>)state.G["wars"]!).Add(war);
        var join = new JsObject { ["a"] = "join", ["t"] = "CCC", ["w"] = "w1", ["side"] = 2.0 };
        Events.DecRun(state, join, "yes");
        Assert.Equal(new[] { "BBB", "CCC" }, Strings(war["def"]));
        Assert.Equal(new[] { "w1" }, Strings(Helpers.C(state, "CCC")!["war"]));
        var missing = new JsObject { ["a"] = "join", ["t"] = "DDD", ["w"] = "w404", ["side"] = 1.0 };
        Events.DecRun(state, missing, "yes");
        Assert.Empty(Strings(Helpers.C(state, "DDD")!["war"]));
    }

    [Fact]
    public void DecRunAnnexBranchTransfersProvincesWhenBothAlive()
    {
        var state = MakeState();
        var annex = new JsObject { ["a"] = "annex", ["t"] = "CCC", ["lord"] = "AAA" };
        Helpers.C(state, "AAA")!["alive"] = false;
        Events.DecRun(state, annex, "yes");
        Assert.Equal("CCC", Helpers.P(state, "KEN")!.Get("o"));
        Helpers.C(state, "AAA")!["alive"] = true;
        Events.DecRun(state, annex, "yes");
        Assert.Equal("AAA", Helpers.P(state, "KEN")!.Get("o"));
        Assert.False(Js.Truthy(Helpers.C(state, "CCC")!.Get("alive")));
    }

    [Fact]
    public void PlebisciteTransfersForAiOwnerAndGuardsOwnerAndTarget()
    {
        var state = MakeState();
        Assert.True(Events.Plebiscite(state, "AAA", "KEN"));
        Assert.Equal("AAA", Helpers.P(state, "KEN")!.Get("o"));
        Assert.False(Js.Truthy(state.G.Get("card")));
        Assert.False(Events.Plebiscite(state, "AAA", "KEN"));
        Assert.False(Events.Plebiscite(state, "AAA", "SEN"));
        Assert.False(Events.Plebiscite(state, "ZZZ", "P2"));
    }

    [Fact]
    public void PlebisciteOpensVoteCardForHumanOwner()
    {
        var state = MakeState();
        state.G["player"] = "CCC";
        Helpers.C(state, "CCC")!["ai"] = false;
        Assert.True(Events.Plebiscite(state, "AAA", "KEN"));
        var card = Card(state);
        var context = (JsObject)card["ctx"]!;
        Assert.Equal("plebiscite", context.Get("a"));
        Assert.Equal("AAA", context.Get("to"));
        Assert.Equal("KEN", context.Get("id"));
        Assert.Equal("A plebiscite in Kenya", card.Get("title"));
        Assert.Equal("The people of Kenya are asked whether they wish to join Aland.", card.Get("txt"));
        var options = ((List<object?>)card["opts"]!).Cast<JsObject>().ToList();
        Assert.Equal(new[] { "Hold the vote", "Refuse the vote" }, options.Select(o => Js.Str(o.Get("label"))));
        Assert.Equal("CCC", Helpers.P(state, "KEN")!.Get("o"));
    }

    [Fact]
    public void EvWarDeclaresWarAndPullsInListedJoiners()
    {
        var state = MakeState();
        var goal = new JsObject { ["k"] = "humble", ["tag"] = "BBB", ["hist"] = 1.0 };
        var war = Events.EvWar(state, "AAA", "BBB", goal, new[] { "CCC" }, new[] { "DDD" });
        Assert.NotNull(war);
        Assert.Equal("w100", war!.Get("id"));
        Assert.Equal(101.0, Js.Num(state.G.Get("nextWarId")));
        Assert.Equal(new[] { "AAA", "DDD" }, Strings(war["att"]));
        Assert.Equal(new[] { "BBB", "CCC" }, Strings(war["def"]));
        Assert.Equal(new[] { "w100" }, Strings(Helpers.C(state, "CCC")!["war"]));
        Assert.Equal(new[] { "w100" }, Strings(Helpers.C(state, "DDD")!["war"]));
        var stored = (JsObject)war["goal"]!;
        Assert.Equal("humble", stored.Get("k"));
        Assert.Equal("BBB", stored.Get("tag"));
        Assert.Equal(1.0, Js.Num(stored.Get("hist")));
    }

    [Fact]
    public void EvWarReturnsNullWhenDeclarationIsRefused()
    {
        var state = MakeState();
        var before = ((List<object?>)state.G["wars"]!).Count;
        var war = Events.EvWar(state, "AAA", "BBB", new JsObject { ["k"] = "not-a-goal", ["tag"] = "BBB" });
        Assert.Null(war);
        Assert.Equal(before, ((List<object?>)state.G["wars"]!).Count);
        var msg = (JsObject)((List<object?>)state.G["msgs"]!)[0]!;
        Assert.Equal("War declaration refused: invalid war goal or target province.", msg.Get("txt"));
    }

    private static string DataTag(string name) => Js.Str(((List<object?>)((JsObject)Tables.Data["WORLD"]!)["nats"]!)
        .Cast<JsObject>().First(row => Js.Str(row.Get("n")) == name).Get("tag"));

    private static string DataName(string name) => Js.Str(((List<object?>)((JsObject)Tables.Data["WORLD"]!)["nats"]!)
        .Cast<JsObject>().First(row => Js.Str(row.Get("n")) == name).Get("n"));

    private static State CrimeaState()
    {
        var tags = new[] { DataTag("Russia"), DataTag("Ottoman Empire"), DataTag("United Kingdom"), DataTag("France") };
        var names = new[] { "Russia", "Ottoman Empire", "United Kingdom", "France" };
        var countries = new JsObject();
        for (var i = 0; i < tags.Length; i++)
            countries[tags[i]] = new JsObject
            {
                ["tag"] = tags[i], ["n"] = DataName(names[i]), ["alive"] = true, ["ai"] = true,
                ["war"] = new List<object?>(), ["ally"] = new List<object?>(), ["rel"] = new JsObject(),
                ["truce"] = new JsObject(), ["infamy"] = 0.0, ["pres"] = 10.0, ["tr"] = 100.0,
                ["stat"] = new JsObject { ["inc"] = 10.0 },
            };
        return new State(new JsObject
        {
            ["t"] = 200.0, ["seed"] = 12345.0, ["player"] = null, ["msgs"] = new List<object?>(),
            ["log"] = new List<object?>(), ["armies"] = new List<object?>(), ["wars"] = new List<object?>(),
            ["ev"] = new JsObject(), ["gp"] = new List<object?>(), ["prov"] = new JsObject(),
            ["c"] = countries,
        });
    }

    [Fact]
    public void CrimeaDeclaresHistoricalWarAndCallsDefenders()
    {
        var state = CrimeaState();
        var war = Events.Crimea(state);
        Assert.NotNull(war);
        var russia = DataTag("Russia");
        var ottomans = DataTag("Ottoman Empire");
        var britain = DataTag("United Kingdom");
        var france = DataTag("France");
        Assert.Equal(new[] { russia }, Strings(war!["att"]));
        Assert.Equal(new[] { ottomans, britain, france }, Strings(war["def"]));
        var goal = (JsObject)war["goal"]!;
        Assert.Equal("humble", goal.Get("k"));
        Assert.Equal(ottomans, goal.Get("tag"));
        Assert.Equal(1.0, Js.Num(goal.Get("hist")));
        Assert.Equal(new[] { "w100" }, Strings(Helpers.C(state, britain)!["war"]));
        Assert.Equal(new[] { "w100" }, Strings(Helpers.C(state, france)!["war"]));
        var msg = (JsObject)((List<object?>)state.G["msgs"]!)[0]!;
        Assert.Equal(DataName("Russia") + " declares war on " + DataName("Ottoman Empire") + " (humiliate).",
            msg.Get("txt"));
        Assert.Single((List<object?>)state.G["log"]!);
    }
}
