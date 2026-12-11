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
