#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class MilitaryTests
{
    [Fact]
    public void RecruitmentWaitsForSuppliesAndFallsBackToTheCapital()
    {
        var state = State.FromCore("""
            {"t":0,"armies":[],"prov":{"A":{"o":"SWI","ctl":"SWI","n":"Capital"},"B":{"o":"SWI","ctl":"SWI","n":"Site"}},
             "c":{"SWI":{"tag":"SWI","cap":"A","tech":{},"stat":{"N":{"SOL":100}},"war":[],"sp":{"mil":1},"fill":{}}}}
            """);
        var country = (JsObject)state.Nations["SWI"]!;
        Assert.Equal(true, Military.Recruit(state, country, "inf", "B")["ok"]);
        var order = (JsObject)Assert.Single((List<object?>)country["recq"]!)!;
        var left = (JsObject)order["left"]!;
        var fill = (JsObject)country["fill"]!;
        Assert.True(left.Count > 0);
        foreach (var good in left.Keys) fill[good] = 0.0;
        Military.RecruitTick(state, country);
        Assert.Single((List<object?>)country["recq"]!);
        Assert.Empty((List<object?>)state.G["armies"]!);

        ((JsObject)state.Prov["B"]!)["o"] = "FRA";
        country["fill"] = new JsObject();
        for (var i = 0; i < 4; i++) Military.RecruitTick(state, country);
        Assert.Empty((List<object?>)country["recq"]!);
        var army = (JsObject)Assert.Single((List<object?>)state.G["armies"]!)!;
        Assert.Equal("A", army["loc"]);
        var unit = (JsObject)Assert.Single((List<object?>)army["u"]!)!;
        Assert.Equal(.6, unit["str"]);
        Assert.Equal(.5, unit["org"]);
    }

    [Fact]
    public void TwoMobilizationWavesReturnSurvivorsAndRemoveEmptyArmy()
    {
        var state = State.FromCore("""
            {"t":0,"msgs":[],"armies":[],"prov":{"A":{"id":"A","o":"SWI","ctl":"SWI","t":"p","rail":0,"fort":0,
                "pops":[{"t":"FAR","n":100,"mil":1},{"t":"LAB","n":100,"mil":1}]}},
             "c":{"SWI":{"tag":"SWI","mob":{"st":1,"t0":0,"ph":0,"tg":{"A":2},"tk":{},"n":2}}}}
            """);
        var country = (JsObject)state.Nations["SWI"]!;
        Military.MobilizationMonth(state, country);
        var army = (JsObject)Assert.Single((List<object?>)state.G["armies"]!)!;
        Assert.Single((List<object?>)army["u"]!);
        state.G["t"] = 1.0;
        Military.MobilizationMonth(state, country);
        Assert.Equal(2, ((List<object?>)army["u"]!).Count);
        Assert.Equal(2.0, ((JsObject)country["mob"]!)["st"]);

        Assert.Equal(true, Military.Demobilize(country)["ok"]);
        state.G["t"] = 2.0;
        Military.MobilizationMonth(state, country);
        Assert.Empty((List<object?>)state.G["armies"]!);
        Assert.Equal(2.0, country["mobT"]);
        var pop = (JsObject)((List<object?>)((JsObject)state.Prov["A"]!)["pops"]!)[0]!;
        Assert.Equal(100 - .3 * Js.Num(Tables.Get("MEN")), Js.Num(pop["n"]), 10);
    }
}
