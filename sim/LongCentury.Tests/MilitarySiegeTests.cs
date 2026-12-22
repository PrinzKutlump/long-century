#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class MilitarySiegeTests
{
    private static string UnitList(int infantry, int artillery)
    {
        var units = Enumerable.Repeat("""{"k":"inf","str":0.5,"org":0.5}""", infantry)
            .Concat(Enumerable.Repeat("""{"k":"art","str":0.5,"org":0.5}""", artillery));
        return string.Join(",", units);
    }

    private static State Build(string armies, string prov, string countries = "{}", string extra = "")
    {
        const string template =
            """{"seed":__SEED__,"t":0,"armies":__ARMIES__,"prov":__PROV__,"c":__COUNTRIES____EXTRA__}""";
        return State.FromCore(template.Replace("__SEED__", "5").Replace("__ARMIES__", armies)
            .Replace("__PROV__", prov).Replace("__COUNTRIES__", countries).Replace("__EXTRA__", extra));
    }

    [Fact]
    public void SiegeProgressUsesBrigadesArtilleryFortAccumulationAndRng()
    {
        var state = State.FromCore(
            """
            {"seed":1,"t":0,"armies":[{"o":"TST","loc":"IRE","path":[],"siege":0.25,
              "u":[{"k":"inf","str":0.5,"org":0.5},{"k":"inf","str":0.5,"org":0.5},{"k":"art","str":0.5,"org":0.5}]}],
             "prov":{"IRE":{"id":"IRE","n":"Tir","o":"TST","ctl":"OTH","t":"p","fort":1}},
             "c":{}}
            """);
        Military.SiegeTick(state);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        Assert.Equal(0.3889063750523039, Js.Num(army["siege"]), 12);
        Assert.Equal(270369.0, state.G["seed"]);
        Assert.Equal("OTH", ((JsObject)state.Prov["IRE"]!)["ctl"]);
    }

    [Fact]
    public void NavalEmptyAndMovingArmiesAreSkipped()
    {
        var state = State.FromCore(
            """
            {"seed":77,"t":0,"armies":[
              {"o":"TST","loc":"IRE","naval":true,"path":[],"u":[{"k":"inf","str":0.5,"org":0.5}]},
              {"o":"TST","loc":"IRE","path":[],"u":[]},
              {"o":"TST","loc":"IRE","path":["OTH"],"u":[{"k":"inf","str":0.5,"org":0.5}]}],
             "prov":{"IRE":{"id":"IRE","n":"Tir","o":"TST","ctl":"OTH","t":"p","fort":0}},"c":{}}
            """);
        Military.SiegeTick(state);
        foreach (var army in ((List<object?>)state.G["armies"]!).Cast<JsObject>())
            Assert.False(army.ContainsKey("siege"));
        Assert.Equal(77.0, state.G["seed"]);
    }

    [Fact]
    public void OwnHolderAndOwnerlessProvinceAreSkipped()
    {
        var home = State.FromCore(
            """
            {"seed":77,"t":0,"armies":[{"o":"TST","loc":"IRE","path":[],"u":[{"k":"inf","str":0.5,"org":0.5}]}],
             "prov":{"IRE":{"id":"IRE","n":"Tir","o":"TST","ctl":"TST","t":"p","fort":0}},"c":{}}
            """);
        Military.SiegeTick(home);
        var army = (JsObject)((List<object?>)home.G["armies"]!)[0]!;
        Assert.False(army.ContainsKey("siege"));
        Assert.Equal(77.0, home.G["seed"]);
        var ownerless = State.FromCore(
            """
            {"seed":77,"t":0,"armies":[{"o":"TST","loc":"IRE","path":[],"u":[{"k":"inf","str":0.5,"org":0.5}]}],
             "prov":{"IRE":{"id":"IRE","n":"Tir","ctl":"OTH","t":"p","fort":0}},"c":{}}
            """);
        Military.SiegeTick(ownerless);
        var ownerlessArmy = (JsObject)((List<object?>)ownerless.G["armies"]!)[0]!;
        Assert.False(ownerlessArmy.ContainsKey("siege"));
        Assert.Equal(77.0, ownerless.G["seed"]);
    }

    [Fact]
    public void HostileArmyInSameProvinceBlocksSiege()
    {
        var state = State.FromCore(
            """
            {"seed":5,"t":0,"wars":[{"id":1,"att":["TST"],"def":["OTH"]}],
             "armies":[
               {"o":"TST","loc":"IRE","path":[],"u":[{"k":"inf","str":0.5,"org":0.5}]},
               {"o":"OTH","loc":"IRE","path":["OTH"],"u":[{"k":"inf","str":0.5,"org":0.5}]}],
             "prov":{"IRE":{"id":"IRE","n":"Tir","o":"TST","ctl":"OTH","t":"p","fort":0}},
             "c":{"TST":{"tag":"TST","ally":[],"war":[1]},"OTH":{"tag":"OTH","ally":[],"war":[1],"alive":true}}}
            """);
        Military.SiegeTick(state);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        Assert.False(army.ContainsKey("siege"));
        Assert.Equal("OTH", ((JsObject)state.Prov["IRE"]!)["ctl"]);
        Assert.Equal(5.0, state.G["seed"]);
    }

    [Fact]
    public void NonRebelCannotBesiegeNeutralProvince()
    {
        var state = Build(
            """[{"o":"TST","loc":"IRE","path":[],"u":[{"k":"inf","str":0.5,"org":0.5}]}]""",
            """{"IRE":{"id":"IRE","n":"Tir","o":"OTH","ctl":"OTH","t":"p","fort":0}}""");
        Military.SiegeTick(state);
        Assert.False(((JsObject)((List<object?>)state.G["armies"]!)[0]!).ContainsKey("siege"));
        Assert.Equal(5.0, state.G["seed"]);
    }

    [Fact]
    public void RebelArmyMustTargetTheProvinceOwner()
    {
        var state = Build(
            """[{"o":"OTH","loc":"IRE","reb":{"vs":"OTH"},"path":[],"u":[{"k":"inf","str":0.5,"org":0.5}]}]""",
            """{"IRE":{"id":"IRE","n":"Tir","o":"TST","ctl":"TST","t":"p","fort":0}}""");
        Military.SiegeTick(state);
        Assert.False(((JsObject)((List<object?>)state.G["armies"]!)[0]!).ContainsKey("siege"));
        Assert.Equal(5.0, state.G["seed"]);
    }

    [Fact]
    public void RebelCaptureChangesControlBoostsUnrestAndMessages()
    {
        var state = Build(
            $$"""
            [{"o":"TST","loc":"IRE","reb":{"vs":"TST"},"path":[],"siege":0,
              "u":[{{UnitList(12, 2)}}]}]
            """,
            """{"IRE":{"id":"IRE","n":"Tir","o":"TST","ctl":"TST","t":"p","fort":0,"un":50,"pop":100}}""",
            "{}", ""","player":"TST","msgs":[]""");
        Military.SiegeTick(state);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        var province = (JsObject)state.Prov["IRE"]!;
        Assert.Equal(0.0, army["siege"]);
        Assert.Equal(NationTags.Rebels, province["ctl"]);
        Assert.Equal(60.0, province["un"]);
        var message = (JsObject)((List<object?>)state.G["msgs"]!)[0]!;
        Assert.Equal("Tir falls to the rebels.", message["txt"]);
    }

    [Fact]
    public void RetakenProvinceCaptureRecordsFrontsAndCapsUnrest()
    {
        var state = Build(
            $$"""
            [{"o":"TST","loc":"IRE","path":[],"siege":0,"u":[{{UnitList(12, 2)}}]}]
            """,
            """{"IRE":{"id":"IRE","n":"Tir","o":"TST","ctl":"OTH","t":"p","fort":0,"un":95,"pop":100}}""",
            """{"TST":{"tag":"TST","n":"Testland","ally":[],"war":[]},"OTH":{"tag":"OTH","n":"Otherland","alive":true,"ally":[],"war":[]}}""",
            ""","player":"TST","msgs":[]""");
        Military.SiegeTick(state);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        var province = (JsObject)state.Prov["IRE"]!;
        Assert.Equal(0.0, army["siege"]);
        Assert.Equal("TST", province["ctl"]);
        Assert.Equal(100.0, province["un"]);
        var region = Theatre.RegionOf("IRE");
        var thr = (JsObject)state.G["thr"]!;
        var tFront = (JsObject)((JsObject)((JsObject)thr["TST"]!)[region]!)["fr"]!;
        var taken = (JsObject)tFront[region]!;
        Assert.Contains((object?)"Tir", (List<object?>)taken["taken"]!);
        Assert.Equal(1.0, taken["sg"]);
        Assert.Equal("our guns shortened the siege of Tir", taken["why"]);
        var oFront = (JsObject)((JsObject)((JsObject)thr["OTH"]!)[region]!)["fr"]!;
        var lost = (JsObject)oFront[region]!;
        Assert.Contains((object?)"Tir", (List<object?>)lost["lostP"]!);
        var message = (JsObject)((List<object?>)state.G["msgs"]!)[0]!;
        Assert.Equal("Tir is retaken.", message["txt"]);
    }

    [Fact]
    public void WarCaptureScoresWarAndReportsFallsToAttacker()
    {
        var state = Build(
            $$"""
            [{"o":"TST","loc":"IRE","path":[],"siege":0,"u":[{{UnitList(12, 2)}}]}]
            """,
            """{"IRE":{"id":"IRE","n":"Tir","o":"OTH","ctl":"OTH","t":"p","fort":0,"un":50,"pop":100}}""",
            """{"TST":{"tag":"TST","n":"Testland","ally":[],"war":[1]},"OTH":{"tag":"OTH","n":"Otherland","alive":true,"ally":[],"war":[1]}}""",
            ""","player":"TST","msgs":[],"wars":[{"id":1,"att":["TST"],"def":["OTH"],"ws":0}]""");
        Military.SiegeTick(state);
        var province = (JsObject)state.Prov["IRE"]!;
        Assert.Equal("TST", province["ctl"]);
        Assert.Equal(60.0, province["un"]);
        var war = (JsObject)((List<object?>)state.G["wars"]!)[0]!;
        Assert.Equal(25.0, war["ws"]);
        var message = (JsObject)((List<object?>)state.G["msgs"]!)[0]!;
        Assert.Equal("Tir falls to Testland.", message["txt"]);
        var region = Theatre.RegionOf("IRE");
        var thr = (JsObject)state.G["thr"]!;
        var tFront = (JsObject)((JsObject)((JsObject)thr["TST"]!)[region]!)["fr"]!;
        var taken = (JsObject)tFront[region]!;
        Assert.Contains((object?)"Tir", (List<object?>)taken["taken"]!);
        Assert.Equal(1.0, taken["sg"]);
    }
}
