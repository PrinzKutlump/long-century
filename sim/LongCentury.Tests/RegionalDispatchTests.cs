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
}
