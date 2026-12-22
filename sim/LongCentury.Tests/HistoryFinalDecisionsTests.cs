#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

[Collection("Static event tables")]
public sealed class HistoryFinalDecisionsTests
{
    private static string Tag(string name) =>
        (string)((List<object?>)((JsObject)Tables.Data["WORLD"]!)["nats"]!).Cast<JsObject>()
            .First(row => Js.StrictEquals(row.Get("n"), name)).Get("tag")!;

    private static string DormantId(string name) =>
        (string)Tables.List("DORMANT").Cast<List<object?>>().First(row => Js.StrictEquals(row[1], name))[0]!;

    private static string FrontierLast() => Js.Str(((JsSet)Tables.Get("FRONTIER_C")).Items[^1]);

    private static string Ideology(string name) =>
        ((JsObject)Tables.Get("IDEOS")).First(pair => pair.Value is JsObject row && Js.StrictEquals(row.Get("n"), name)).Key;

    private static State MakeState(string tag, string other, int month = 768)
    {
        var template = """
        {"t":MONTH,"seed":1,"player":null,"price":{},"msgs":[],"log":[],"armies":[],"ev":{},"gp":[],"wars":[],
         "c":{
          "TAG":{"tag":"TAG","n":"Aland","alive":true,"ai":true,"cap":"P1","tr":100,"pres":10,"rp":5,
                 "rel":{"OTHER":5},"stat":{"inc":10},"reforms":{"slavery":1,"vote":1},"tech":{},
                 "acc":[],"war":[],"truce":{},"ally":[],"guar":[],"sphere":"","infamy":0,"debt":0},
          "OTHER":{"tag":"OTHER","n":"Bland","alive":true,"ai":true,"cap":"P2","tr":100,"pres":10,"rp":5,
                   "rel":{"TAG":5},"stat":{"inc":10},"reforms":{"slavery":1,"vote":1},"tech":{},
                   "acc":[],"war":[],"truce":{},"ally":[],"guar":[],"sphere":"","infamy":0,"debt":0}},
         "prov":{
          "P1":{"id":"P1","n":"One","o":"TAG","ctl":"TAG","core":["TAG"],"build":[],"pop":10,"f":"",
                "sea":false,"waste":false,
                "pops":[{"t":"LAB","c":"x","n":10,"lit":.5,"mil":5,"con":2,"cash":0,"inc":0,
                         "ld":1,"ed":.5,"xd":.1,"job":1,"id":{}}]},
          "P2":{"id":"P2","n":"Two","o":"OTHER","ctl":"OTHER","core":["OTHER"],"build":[],"pop":1,"f":"",
                "sea":false,"waste":false,
                "pops":[{"t":"LAB","c":"x","n":10,"lit":.5,"mil":5,"con":2,"cash":0,"inc":0,
                         "ld":1,"ed":.5,"xd":.1,"job":1,"id":{}}]}}}
        """;
        var json = template.Replace("TAG", tag).Replace("OTHER", other)
            .Replace("MONTH", month.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return new State((JsObject)Canon.Parse(json)!);
    }

    private static JsObject MoveProvince(State state, string from, string to)
    {
        var province = (JsObject)state.Prov[from]!;
        state.Prov.Remove(from);
        province["id"] = to;
        province["n"] = to;
        state.Prov[to] = province;
        state.RebuildPList();
        return province;
    }

    private static JsObject AddNation(State state, string tag, bool alive = true) =>
        (JsObject)(state.Nations[tag] = new JsObject
        {
            ["tag"] = tag, ["n"] = tag, ["alive"] = alive ? 1.0 : 0.0, ["ai"] = 1.0, ["cap"] = "",
            ["tr"] = 100.0, ["pres"] = 10.0, ["rp"] = 5.0, ["rel"] = new JsObject(),
            ["stat"] = new JsObject { ["inc"] = 10.0 }, ["reforms"] = new JsObject(),
            ["tech"] = new JsObject(), ["acc"] = new List<object?>(), ["war"] = new List<object?>(),
            ["truce"] = new JsObject(), ["ally"] = new List<object?>(), ["guar"] = new List<object?>(),
        })!;

    private static void RunOption(State state, string id, int option)
    {
        var options = (List<object?>)Events.EventChoiceBuilders[id](state)!["opts"]!;
        ((Action)((JsObject)options[option]!)["run"]!)();
    }

    [Fact]
    public void FinalDecisionDispatchesRegisterWithExpectedTagsAndOptions()
    {
        var state = MakeState(Tag("United States"), Tag("Mexico"));
        var expected = new (string Id, string Nation)[]
        {
            ("mexicanSettlement", "United States"), ("reconstruction", "United States"),
            ("korea1894", "Japan"), ("hague1899", "Russia"), ("norway1905", "Sweden"),
            ("tripoli1911", "Ottoman Empire"), ("july1914", "Austria"), ("suffrage", "United Kingdom"),
        };
        foreach (var (id, nation) in expected)
        {
            var handler = Events.Handlers[id];
            Assert.Equal(new[] { Tag(nation) }, handler.Who!(state));
            var row = Assert.Single(Tables.List("EVENTS").OfType<JsObject>(), row => Equals(row.Get("id"), id));
            Assert.True(Js.Num(row.Get("until")) > Js.Num(row.Get("date")));
            var opts = (List<object?>)Events.EventChoiceBuilders[id](state)!["opts"]!;
            Assert.Equal(2, opts.Count);
        }
    }

    [Fact]
    public void MexicanSettlementConditionAndConquestGoal()
    {
        var usa = Tag("United States");
        var mex = Tag("Mexico");
        var state = MakeState(usa, mex, 124);
        MoveProvince(state, "P1", "TEX");
        MoveProvince(state, "P2", "SFO");
        var handler = Events.Handlers["mexicanSettlement"];
        Assert.True(handler.Condition!(state));
        RunOption(state, "mexicanSettlement", 0);
        var war = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["wars"]!));
        Assert.Equal(usa, Helpers.P(state, "TEX")!.Get("o"));
        Assert.Equal(mex, Assert.Single((List<object?>)war["def"]!));
        var goal = (JsObject)war["goal"]!;
        Assert.Equal("conquer", goal["k"]);
        Assert.Equal(mex, goal["tag"]);
        Assert.Equal("SFO", goal["prov"]);
        Assert.Equal(1.0, goal["hist"]);

        var guarded = MakeState(usa, mex, 124);
        MoveProvince(guarded, "P1", "TEX");
        MoveProvince(guarded, "P2", "SFO");
        var country = Helpers.C(guarded, usa)!;
        ((List<object?>)country["war"]!).Add(1.0);
        Assert.False(handler.Condition!(guarded));
        ((List<object?>)country["war"]!).Clear();
        ((JsObject)country["truce"]!)[mex] = 125.0;
        Assert.False(handler.Condition!(guarded));
    }

    [Fact]
    public void ReconstructionConditionAndMilitancyOptions()
    {
        var usa = Tag("United States");
        var csa = FrontierLast();
        var state = MakeState(usa, Tag("United Kingdom"), 351);
        var richmond = MoveProvince(state, "P1", "RIC");
        var cotton = MoveProvince(state, "P2", "NOL");
        cotton["o"] = cotton["ctl"] = usa;
        richmond["build"] = new List<object?>();
        var csaCountry = AddNation(state, csa);
        state.G["ev"] = new JsObject { ["civilwar"] = 1.0 };
        var reforms = (JsObject)Helpers.C(state, usa)!["reforms"]!;
        reforms["slavery"] = 2.0;
        var handler = Events.Handlers["reconstruction"];
        Assert.False(handler.Condition!(state));
        csaCountry["alive"] = 0.0;
        Assert.True(handler.Condition!(state));

        RunOption(state, "reconstruction", 1);
        Assert.Equal(5.6, Js.Num(((JsObject)((List<object?>)richmond["pops"]!)[0]!)["mil"]), 10);
        Assert.Equal(5.6, Js.Num(((JsObject)((List<object?>)cotton["pops"]!)[0]!)["mil"]), 10);

        var richPop = (JsObject)((List<object?>)richmond["pops"]!)[0]!;
        var cottonPop = (JsObject)((List<object?>)cotton["pops"]!)[0]!;
        richPop["mil"] = 0.4;
        cottonPop["mil"] = 9.8;
        RunOption(state, "reconstruction", 0);
        Assert.Equal(0.0, Js.Num(richPop["mil"]), 10);
        Assert.Equal(8.8, Js.Num(cottonPop["mil"]), 10);
    }

    [Fact]
    public void NorwayDecisionUsesDormantNorwayAndLiberalIdeology()
    {
        var swe = Tag("Sweden");
        var nor = DormantId("Norway");
        var liberal = Ideology("Liberal");
        var state = MakeState(swe, Tag("United Kingdom"), 833);
        var province = MoveProvince(state, "P2", nor);
        province["o"] = province["ctl"] = swe;
        var handler = Events.Handlers["norway1905"];
        Assert.True(handler.Condition!(state));
        RunOption(state, "norway1905", 0);
        var country = Helpers.C(state, nor)!;
        Assert.True(Js.Truthy(country.Get("alive")));
        Assert.Equal("const", country["gov"]);
        Assert.Equal(liberal, country["ideo"]);
        Assert.Equal(nor, province["o"]);

        var union = MakeState(swe, Tag("United Kingdom"), 833);
        var norProvince = MoveProvince(union, "P2", nor);
        norProvince["o"] = norProvince["ctl"] = swe;
        var norPop = (JsObject)((List<object?>)norProvince["pops"]!)[0]!;
        norPop["mil"] = 5.0;
        RunOption(union, "norway1905", 1);
        Assert.Equal(6.0, Js.Num(norPop["mil"]), 10);
    }

    [Fact]
    public void TripoliDecisionUsesDormantItalyAndCedesOrDeclaresWar()
    {
        var ott = Tag("Ottoman Empire");
        var sar = Tag("Sardinia-Piedmont");
        var state = MakeState(ott, Tag("United Kingdom"), 908);
        var italy = AddNation(state, sar);
        italy["formed"] = DormantId("Italy");
        var province = MoveProvince(state, "P2", "TRP");
        province["o"] = province["ctl"] = ott;
        var handler = Events.Handlers["tripoli1911"];
        Assert.True(handler.Condition!(state));
        RunOption(state, "tripoli1911", 1);
        Assert.Equal(sar, province["o"]);

        var warState = MakeState(ott, Tag("United Kingdom"), 908);
        var italy2 = AddNation(warState, sar);
        italy2["formed"] = DormantId("Italy");
        var trp = MoveProvince(warState, "P2", "TRP");
        trp["o"] = trp["ctl"] = ott;
        RunOption(warState, "tripoli1911", 0);
        var war = Assert.IsType<JsObject>(Assert.Single((List<object?>)warState.G["wars"]!));
        Assert.Equal(sar, Assert.Single((List<object?>)war["att"]!));
        Assert.Equal(ott, Assert.Single((List<object?>)war["def"]!));
        Assert.Equal("TRP", ((JsObject)war["goal"]!)["prov"]);
    }

    [Fact]
    public void SuffrageAndJulyCrisisOptionsPinTheirEffects()
    {
        var gbr = Tag("United Kingdom");
        var state = MakeState(gbr, Tag("France"), 985);
        var country = Helpers.C(state, gbr)!;
        var capital = Helpers.P(state, "P1")!;
        var pop = (JsObject)((List<object?>)capital["pops"]!)[0]!;
        ((JsObject)country["reforms"]!)["vote"] = 2.0;
        pop["mil"] = 2.0;
        var suffrage = Events.Handlers["suffrage"];
        Assert.True(suffrage.Condition!(state));
        RunOption(state, "suffrage", 0);
        Assert.Equal(3.0, ((JsObject)country["reforms"]!)["vote"]);
        Assert.Equal(1.5, Js.Num(pop["mil"]), 10);
        Assert.False(suffrage.Condition!(state));

        var aus = Tag("Austria");
        var ser = Tag("Serbia");
        var rus = Tag("Russia");
        var july = MakeState(aus, ser, 942);
        AddNation(july, rus);
        var julyHandler = Events.Handlers["july1914"];
        Assert.True(julyHandler.Condition!(july));
        RunOption(july, "july1914", 0);
        var austria = Helpers.C(july, aus)!;
        Assert.Equal(25.0, ((JsObject)austria["rel"]!)[ser]);
        Assert.Equal(20.0, ((JsObject)austria["rel"]!)[rus]);
    }
}
