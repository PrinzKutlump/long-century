#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD14c: historyDispatch, advice, publicProgramme, historicalRelations and financialPanic.</summary>
public sealed class HistoryEngineTests
{
    private static State MakeState(string tag, string other, int month = 768)
    {
        var template = """
        {"t":MONTH,"seed":1,"player":null,"price":{},"msgs":[],"log":[],"armies":[],"ev":{},"gp":[],"c":{
         "TAG":{"tag":"TAG","n":"Aland","alive":true,"ai":true,"cap":"P1","tr":100,"pres":10,"rp":5,
                "rel":{"OTHER":5},"stat":{"inc":10},"reforms":{"slavery":1},"tech":{},
                "acc":[],"war":[],"truce":{}},
         "OTHER":{"tag":"OTHER","n":"Bland","alive":true,"ai":true,"cap":"P2","tr":100,"pres":10,"rp":5,
                  "rel":{"TAG":5},"stat":{"inc":10},"reforms":{},"tech":{},
                  "acc":[],"war":[],"truce":{}}},
         "prov":{
          "P1":{"id":"P1","n":"One","o":"TAG","ctl":"TAG","core":["TAG"],"build":[],"pop":10,"f":"",
                "pops":[{"t":"LAB","c":"x","n":10,"lit":.5,"mil":5,"con":2,"cash":0,"inc":0,
                         "ld":1,"ed":.5,"xd":.1,"job":1,"id":{}}]},
          "P2":{"id":"P2","n":"Two","o":"OTHER","ctl":"OTHER","core":["OTHER"],"build":[],"pop":1,"f":""}}}
        """;
        var json = template.Replace("TAG", tag).Replace("OTHER", other)
            .Replace("MONTH", month.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return new State((JsObject)Canon.Parse(json)!);
    }

    [Fact]
    public void DispatchRunsTheDefaultOption()
    {
        var state = MakeState("T1", "O1");
        History.Dispatch(state, "testdec1", 1900, 1, "T1", "Test Decision", "Situation", "Hist",
            new[]
            {
                new History.DispatchOption("A", "do A", (_, country) => country["pres"] = Js.Num(country.Get("pres")) + 5),
                new History.DispatchOption("B", "do B", (_, country) => country["pres"] = Js.Num(country.Get("pres")) - 5),
            });
        Assert.True(Events.Handlers.ContainsKey("testdec1"));
        Events.EventsMonth(state);
        Assert.Equal(15.0, Js.Num(Helpers.C(state, "T1")!.Get("pres")));
        Assert.Equal(768.0, Js.Num(((JsObject)state.G["ev"]!).Get("testdec1")));
        Assert.Contains("Test Decision: A.", Js.Str(((JsObject)((List<object?>)state.G["msgs"]!)[0]!).Get("txt")));
    }

    [Fact]
    public void AdvicePicksItsOptionAndWritesTheReason()
    {
        var state = MakeState("T2", "O2");
        History.AdviceById["testadv2"] = (_, _) => new History.Advice(1, "wisdom from the cabinet");
        History.Dispatch(state, "testadv2", 1900, 1, "T2", "Advised", "Situation", "Hist",
            new[]
            {
                new History.DispatchOption("A", "do A", (_, country) => country["pres"] = Js.Num(country.Get("pres")) + 5),
                new History.DispatchOption("B", "do B", (_, country) => country["tr"] = Js.Num(country.Get("tr")) - 40),
            });
        Events.EventsMonth(state);
        Assert.Equal(60.0, Js.Num(Helpers.C(state, "T2")!.Get("tr")));
        Assert.Equal(10.0, Js.Num(Helpers.C(state, "T2")!.Get("pres")));
        Assert.Contains("wisdom from the cabinet",
            Js.Str(((JsObject)((List<object?>)state.G["log"]!)[0]!).Get("txt")));
    }

    [Fact]
    public void EligibilityCanWithholdTheEvent()
    {
        var state = MakeState("T3", "O3");
        History.Dispatch(state, "testdec3", 1900, 1, "T3", "Blocked", "Situation", "Hist",
            new[] { new History.DispatchOption("A", "do A", (_, country) => country["pres"] = 99.0) },
            (_, _) => false);
        Events.EventsMonth(state);
        Assert.Equal(10.0, Js.Num(Helpers.C(state, "T3")!.Get("pres")));
        Assert.False(Js.Truthy(((JsObject)state.G["ev"]!).Get("testdec3")));
    }

    [Fact]
    public void PublicProgrammeSpendsRevenueAndStirsTheCapital()
    {
        var state = MakeState("T4", "O4");
        var country = Helpers.C(state, "T4")!;
        History.PublicProgramme(2, 3, 4, 1)(state, country);
        Assert.Equal(80.0, Js.Num(country.Get("tr")));
        Assert.Equal(13.0, Js.Num(country.Get("pres")));
        Assert.Equal(9.0, Js.Num(country.Get("rp")));
        var group = (JsObject)((List<object?>)Helpers.P(state, "P1")!["pops"]!)[0]!;
        Assert.Equal(6.0, Js.Num(group.Get("mil")));
    }

    [Fact]
    public void HistoricalRelationsMoveBothSidesAndClamp()
    {
        var state = MakeState("T5", "O5");
        var country = Helpers.C(state, "T5")!;
        History.HistoricalRelations("O5", 10)(state, country);
        Assert.Equal(15.0, Js.Num(((JsObject)country["rel"]!).Get("O5")));
        Assert.Equal(15.0, Js.Num(((JsObject)Helpers.C(state, "O5")!["rel"]!).Get("T5")));
        History.HistoricalRelations("O5", 300)(state, country);
        Assert.Equal(200.0, Js.Num(((JsObject)country["rel"]!).Get("O5")));
        Assert.Equal(200.0, Js.Num(((JsObject)Helpers.C(state, "O5")!["rel"]!).Get("T5")));
    }

    [Fact]
    public void FinancialPanicRaisesTheShockAndItsReliefDecision()
    {
        var state = MakeState("USA", "O6", 780);
        History.FinancialPanic(state, "panic6", 1901, 1, "Panic", "Hist", 6, .5, true);
        Assert.True(Events.Handlers.ContainsKey("panic6"));
        Assert.True(Events.Handlers.ContainsKey("panic6Relief"));
        Events.EventsMonth(state);
        var shock = (JsObject)state.G["creditShock"]!;
        Assert.Equal(786.0, Js.Num(shock.Get("until")));
        Assert.Equal(.5, Js.Num(shock.Get("rate")), 10);
        Assert.True(Js.Truthy(shock.Get("worldwide")));
        Assert.Equal(786.0, Js.Num(Helpers.C(state, "USA")!.Get("creditRelief")));
        Assert.Equal(90.0, Js.Num(Helpers.C(state, "USA")!.Get("tr")));
    }
}
