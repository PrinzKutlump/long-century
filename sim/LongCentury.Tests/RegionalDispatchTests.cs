#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class RegionalDispatchTests
{
    [Theory]
    [InlineData("punjabTrade", 122, "0", "talk", 20, 10, .08)]
    [InlineData("punjabTrade", 122, "1", "hold", -20, 12, .08)]
    [InlineData("punjab1849", 158, "0", "talk", 20, 10, 0)]
    [InlineData("punjab1849", 158, "1", "talk", -20, 10, .08)]
    public void PunjabChoicesApplyThroughTheEventLoop(string id, int month, string option, string branch,
        int relations, int prestige, double tariff)
    {
        var state = new State((JsObject)Canon.Parse("""
            {"t":122,"player":"PUN","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
             "c":{"GBR":{"tag":"GBR","n":"Britain","alive":true,"ai":true,"rel":{}},
                  "PUN":{"tag":"PUN","n":"Punjab","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":100,"tariff":0.08}},
             "prov":{"LAH":{"id":"LAH","o":"PUN","ctl":"PUN","pops":[]}}}
            """)!);
        state.G["t"] = (double)month;
        var rows = Tables.List("EVENTS").OfType<JsObject>().ToList();
        var row = Assert.Single(rows, value => Equals(value.Get("id"), id));
        Assert.Equal((double)month, row.Get("date"));
        var seen = (JsObject)state.G["ev"]!;
        foreach (var other in rows.Where(other => !ReferenceEquals(other, row)))
            seen[Js.Str(other.Get("id"))] = true;
        var handler = Events.Handlers[id];
        if (id == "punjab1849")
        {
            state.G["regionalChoices"] = new JsObject { ["lahore"] = "hold" };
            Assert.False(handler.Condition!(state));
            ((JsObject)state.G["regionalChoices"]!)["lahore"] = "talk";
        }
        Assert.True(handler.Condition!(state));

        Events.EventsMonth(state);
        Assert.Equal(id, Assert.IsType<JsObject>(state.G["card"]).Get("id"));
        Assert.NotNull(Events.CardChoose(state, option));

        var punjab = Helpers.C(state, "PUN")!;
        var company = Helpers.C(state, "GBR")!;
        Assert.Equal((double)relations, ((JsObject)punjab["rel"]!).Get("GBR"));
        Assert.Equal((double)relations, ((JsObject)company["rel"]!).Get("PUN"));
        Assert.Equal((double)prestige, punjab.Get("pres"));
        Assert.Equal(tariff, punjab.Get("tariff"));
        Assert.Equal(branch, ((JsObject)state.G["regionalChoices"]!).Get("lahore"));
    }

    private const string EthBase = """
        {"t":0,"player":"ETH","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"ETH":{"tag":"ETH","n":"Ethiopia","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":1000,"stat":{"inc":10}},
              "SAR":{"tag":"SAR","n":"Sardinia","alive":true,"ai":true,"formed":"ITA","rel":{}},
              "FRA":{"tag":"FRA","n":"France","alive":true,"ai":true,"rel":{}}},
         "prov":{}}
        """;

    private const string BrazilBase = """
        {"t":0,"player":"BRA","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"BRA":{"tag":"BRA","n":"Brazil","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":100000,
              "stat":{"inc":10},"cap":"P1","reforms":{"slavery":2}}},
         "prov":{"P1":{"id":"P1","n":"Rio","o":"BRA","ctl":"BRA","col":1,"pop":5000,"build":[],"pops":[]}}}
        """;

    private static State DispatchState(string json, string id, double month)
    {
        var state = new State((JsObject)Canon.Parse(json)!);
        state.G["t"] = month;
        var rows = Tables.List("EVENTS").OfType<JsObject>().ToList();
        var row = Assert.Single(rows, value => Equals(value.Get("id"), id));
        Assert.Equal(month, row.Get("date"));
        var seen = (JsObject)state.G["ev"]!;
        foreach (var other in rows.Where(other => !ReferenceEquals(other, row)))
            seen[Js.Str(other.Get("id"))] = true;
        return state;
    }

    private static void Choose(State state, string id, string option)
    {
        Assert.True(Events.Handlers[id].Condition!(state));
        Events.EventsMonth(state);
        Assert.Equal(id, Assert.IsType<JsObject>(state.G["card"]).Get("id"));
        Assert.NotNull(Events.CardChoose(state, option));
    }

    [Theory]
    [InlineData("0", "signed", 20.0)]
    [InlineData("1", "unsigned", -5.0)]
    public void WichaleTreatyChoices(string option, string branch, double change)
    {
        var state = DispatchState(EthBase, "wichale", 640);
        Choose(state, "wichale", option);
        Assert.Equal(change, Js.Num(((JsObject)Helpers.C(state, "ETH")!["rel"]!).Get("SAR")));
        Assert.Equal(change, Js.Num(((JsObject)Helpers.C(state, "SAR")!["rel"]!).Get("ETH")));
        Assert.Equal(branch, Js.Str(((JsObject)state.G["regionalChoices"]!).Get("wichale")));
    }

    [Theory]
    [InlineData("0", -30.0, 4.0)]
    [InlineData("1", 10.0, 0.0)]
    public void WichaleDisputeChoices(string option, double change, double prestige)
    {
        var state = DispatchState(EthBase, "wichaleDenounced", 685);
        state.G["regionalChoices"] = new JsObject { ["wichale"] = "signed" };
        Choose(state, "wichaleDenounced", option);
        Assert.Equal(change, Js.Num(((JsObject)Helpers.C(state, "ETH")!["rel"]!).Get("SAR")));
        Assert.Equal(10.0 + prestige, Js.Num(Helpers.C(state, "ETH")!.Get("pres")));
    }

    [Theory]
    [InlineData("0", 10.0, 4.0)]
    [InlineData("1", 0.0, 0.0)]
    public void WichaleUnsignedChoices(string option, double change, double prestige)
    {
        var state = DispatchState(EthBase, "wichaleUnsigned", 685);
        state.G["regionalChoices"] = new JsObject { ["wichale"] = "unsigned" };
        Choose(state, "wichaleUnsigned", option);
        Assert.Equal(change, Js.Or0(((JsObject)Helpers.C(state, "ETH")!["rel"]!).Get("FRA")));
        Assert.Equal(10.0 + prestige, Js.Num(Helpers.C(state, "ETH")!.Get("pres")));
    }

    [Theory]
    [InlineData("0", 1)]
    [InlineData("1", 0)]
    public void BrazilTransitionQueuesASchool(string option, int builds)
    {
        var state = DispatchState(BrazilBase, "brazilTransition", 661);
        Choose(state, "brazilTransition", option);
        var province = Helpers.P(state, "P1")!;
        Assert.Equal(builds, ((List<object?>)province["build"]!).Count);
        if (builds > 0)
        {
            var project = (JsObject)((List<object?>)province["build"]!)[0]!;
            Assert.Equal("bld", Js.Str(project.Get("k")));
            Assert.Equal("school", Js.Str(project.Get("b")));
        }
    }
}
