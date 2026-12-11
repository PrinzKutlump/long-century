#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD14b2: eventsMonth, the static handlers and the famine block.</summary>
public sealed class EventsMonthTests
{
    private static State MakeState()
    {
        var g = (JsObject)Canon.Parse("""
        {"t":3,"seed":1,"player":null,"price":{},"msgs":[],"log":[],"armies":[],"wars":[],"ev":{},"gp":[],"c":{
         "AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":true,"cap":"P1","rel":{},"stat":{},"tech":{},
                "reforms":{},"war":[],"truce":{},"ally":[],"acc":[]},
         "USA":{"tag":"USA","n":"United States","alive":true,"ai":true,"cap":"NYC","rel":{},"stat":{},
                "tech":{},"reforms":{"slavery":1},"war":[],"truce":{},"ally":[],"acc":[]},
         "GBR":{"tag":"GBR","n":"Britain","alive":true,"ai":true,"cap":"IRE","rel":{},"stat":{},"tech":{},
                "reforms":{},"war":[],"truce":{},"ally":[],"acc":[]},
         "CHI":{"tag":"CHI","n":"China","alive":true,"ai":true,"cap":"NAN","rel":{},"stat":{},"tech":{},
                "reforms":{},"war":[],"truce":{},"ally":[],"acc":[]}},
         "prov":{
          "P1":{"id":"P1","n":"One","o":"AAA","ctl":"AAA","core":["AAA"],"build":[],"pop":1,"f":""},
          "NYC":{"id":"NYC","n":"New York","o":"USA","ctl":"USA","core":["USA"],"build":[],"pop":0,"f":"","pops":[]},
          "IRE":{"id":"IRE","n":"Ireland","o":"GBR","ctl":"GBR","core":["GBR"],"build":[],"pop":100,"f":"",
                 "pops":[{"t":"FAR","c":"irish","n":100,"lit":.5,"mil":1,"con":2,"cash":0,"inc":0,
                          "ld":1,"ed":.5,"xd":.1,"job":1,"id":{}}]},
          "NAN":{"id":"NAN","n":"Nanjing","o":"CHI","ctl":"CHI","core":["CHI"],"build":[],"pop":1,"f":""},
          "WUH":{"id":"WUH","n":"Wuhan","o":"CHI","ctl":"CHI","core":["CHI"],"build":[],"pop":1,"f":""}}}
        """)!;
        return new State(g);
    }

    [Theory]
    [InlineData("crimea", "RUS", 204, "talk", 8, 100)]
    [InlineData("mutiny", "GBR", 252, "troops", 10, 80)]
    [InlineData("meiji", "JAP", 384, "old", 14, 100)]
    [InlineData("berlin", "GBR", 576, "fair", 13, 100)]
    [InlineData("rjwar", "JAP", 816, "talk", 10, 100)]
    [InlineData("balkan", "AUS", 912, "conf", 7, 100)]
    [InlineData("boxers", "CHI", 768, "help", 5, 100)]
    public void HistoricalCardsOpenAndApplyTheChosenOption(string id, string player, int month, string option,
        int prestige, int treasury)
    {
        var state = MakeState();
        state.G["t"] = (double)month;
        state.G["player"] = player;
        state.G["gp"] = new List<object?> { "GBR", "FRA", "AUS", "RUS" };
        foreach (var tag in new[] { "GBR", "CHI", "RUS", "OTT", "JAP", "AUS", "FRA" })
            state.Nations[tag] = new JsObject
            {
                ["tag"] = tag, ["n"] = tag, ["alive"] = true, ["ai"] = tag != player,
                ["civ"] = id == "rjwar", ["rel"] = new JsObject { ["OTT"] = 0.0 },
                ["war"] = new List<object?>(), ["truce"] = new JsObject(), ["pres"] = 10.0,
                ["tr"] = 100.0, ["stat"] = new JsObject { ["inc"] = 10.0 },
            };
        state.Prov["DEL"] = new JsObject { ["id"] = "DEL", ["o"] = "GBR" };
        state.Prov["CAL"] = new JsObject { ["id"] = "CAL", ["o"] = "GBR" };
        state.Prov["PEK"] = new JsObject { ["id"] = "PEK", ["o"] = "CHI" };
        state.Prov["SEN"] = new JsObject { ["id"] = "SEN", ["f"] = "U", ["pop"] = 2.0 };
        state.Prov["LAG"] = new JsObject { ["id"] = "LAG", ["f"] = "U", ["pop"] = 1.0 };
        state.RebuildPList();
        var seen = (JsObject)state.G["ev"]!;
        foreach (var row in Tables.List("EVENTS").OfType<JsObject>())
        {
            var other = Js.Str(row.Get("id"));
            if (other != id) seen[other] = true;
        }
        if (id == "meiji") seen.Remove("meijiChoice");

        Events.EventsMonth(state);

        var card = Assert.IsType<JsObject>(state.G["card"]);
        Assert.Equal(id, card.Get("id"));
        Assert.NotNull(Events.CardChoose(state, option));
        var country = Helpers.C(state, player)!;
        Assert.Equal((double)prestige, country.Get("pres"));
        Assert.Equal((double)treasury, country.Get("tr"));
        switch (id)
        {
            case "crimea":
                Assert.Equal(25.0, ((JsObject)country["rel"]!).Get("OTT"));
                break;
            case "mutiny":
                var reinforcements = ((List<object?>)state.G["armies"]!).OfType<JsObject>()
                    .Single(army => Equals(army.Get("o"), player));
                Assert.Equal(10, ((List<object?>)reinforcements["u"]!).Count);
                break;
            case "meiji":
                Assert.Equal((double)month + 120, country.Get("hold"));
                break;
            case "berlin":
                Assert.Equal("GBR", ((JsObject)((JsObject)state.Prov["SEN"]!)["colz"]!).Get("tag"));
                break;
            case "rjwar":
                Assert.Equal(25.0, ((JsObject)country["rel"]!).Get("RUS"));
                break;
            case "balkan":
                Assert.Equal(15.0, ((JsObject)country["rel"]!).Get("RUS"));
                break;
            case "boxers":
                Assert.Equal(10.0, ((JsObject)country["rel"]!).Get("GBR"));
                break;
        }
    }

    [Fact]
    public void EventsMonthDoesNothingBeforeTheFirstYear()
    {
        var state = MakeState();
        Assert.True(Steps.Ported.ContainsKey("eventsMonth"));
        Steps.Ported["eventsMonth"](state, new List<object?>());
        Assert.Empty((JsObject)state.G.Get("ev")!);
    }

    [Fact]
    public void FamineLowersLivingConditionsAndSendsPeopleToNewYork()
    {
        var state = MakeState();
        state.G["famine"] = new JsObject { ["p"] = "IRE", ["until"] = 100.0 };
        Events.EventsMonth(state);
        var ireland = Helpers.P(state, "IRE")!;
        var group = (JsObject)((List<object?>)ireland["pops"]!)[0]!;
        Assert.Equal(.35, Js.Num(group.Get("ld")), 10);
        Assert.Equal(99.4, Js.Num(group.Get("n")), 10);
        var destination = Helpers.P(state, "NYC")!;
        var arrived = (JsObject)((List<object?>)destination["pops"]!)[0]!;
        Assert.Equal("FAR", arrived.Get("t"));
        Assert.Equal("irish", arrived.Get("c"));
        Assert.Equal(.36, Js.Num(arrived.Get("n")), 10);
    }

    [Fact]
    public void FamineEndsWhenTheDeadlinePasses()
    {
        var state = MakeState();
        state.G["t"] = 101.0;
        state.G["famine"] = new JsObject { ["p"] = "IRE", ["until"] = 100.0 };
        Events.EventsMonth(state);
        Assert.Null(state.G.Get("famine"));
    }

    [Fact]
    public void TaipingRaisesTwoRebelArmies()
    {
        var state = MakeState();
        Events.Handlers["taiping"].Run(state);
        var armies = ((List<object?>)state.G["armies"]!).Cast<JsObject>().ToList();
        Assert.Equal(2, armies.Count);
        Assert.Equal("REB", armies[0].Get("o"));
        Assert.Equal("NAN", armies[0].Get("loc"));
        Assert.Equal(30, ((List<object?>)armies[0]["u"]!).Cast<JsObject>()
            .Count(unit => Js.Str(unit.Get("k")) == "inf"));
        Assert.Equal(6, ((List<object?>)armies[0]["u"]!).Cast<JsObject>()
            .Count(unit => Js.Str(unit.Get("k")) == "cav"));
        Assert.Equal("CHI", ((JsObject)armies[0]["reb"]!).Get("vs"));
        Assert.Equal(16, ((List<object?>)armies[1]["u"]!).Cast<JsObject>()
            .Count(unit => Js.Str(unit.Get("k")) == "inf"));
    }
}
