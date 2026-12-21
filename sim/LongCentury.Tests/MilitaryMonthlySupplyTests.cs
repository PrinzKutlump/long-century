#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class MilitaryMonthlySupplyTests
{
    private static readonly MethodInfo ApplyMethod =
        typeof(Military).GetMethod("ApplyMonthlySupply", BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly MethodInfo LimitMethod = typeof(Military).GetMethod(
        "SupplyLimit", BindingFlags.NonPublic | BindingFlags.Static, null,
        new[] { typeof(JsObject), typeof(JsObject) }, null)!;

    private static void ApplySupply(State state) => ApplyMethod.Invoke(null, new object?[] { state });

    private static double SupplyLimit(JsObject province, JsObject terrain) =>
        (double)LimitMethod.Invoke(null, new object?[] { province, terrain })!;

    private static State Build(string armies, string prov, string countries, string extra = "")
    {
        const string template =
            """{"t":0,"armies":__ARMIES__,"prov":__PROV__,"c":__COUNTRIES____EXTRA__}""";
        return State.FromCore(template.Replace("__ARMIES__", armies).Replace("__PROV__", prov)
            .Replace("__COUNTRIES__", countries).Replace("__EXTRA__", extra));
    }

    [Fact]
    public void SupplyLimitUsesTerrainRailFortDepotAndSixFallback()
    {
        var terrain = (JsObject)Tables.Get("TERRAIN")!;
        var rich = (JsObject)Canon.Parse(
            """{"t":"p","rail":2,"fort":1,"bx":{"depot":3}}""")!;
        var poor = (JsObject)Canon.Parse("""{"t":"d","rail":1,"fort":0}""")!;
        Assert.Equal(24.0, SupplyLimit(rich, terrain));
        Assert.Equal(6.0, SupplyLimit(poor, terrain));
        var custom = (JsObject)Canon.Parse("""{"x":{}}""")!;
        var bare = (JsObject)Canon.Parse("""{"t":"x","rail":0,"fort":0}""")!;
        Assert.Equal(6.0, SupplyLimit(bare, custom));
    }

    [Fact]
    public void OrphanLandArmyRecoversOrganizationWithSevenTenthsProvision()
    {
        var state = Build(
            """[{"o":"TST","loc":"IRE","path":[],"dc":0,"u":[{"k":"inf","str":0.5,"org":0.5}]}]""",
            """{"IRE":{"id":"IRE","t":"p","rail":0,"fort":0}}""", "{}");
        ApplySupply(state);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        var unit = (JsObject)((List<object?>)army["u"]!)[0]!;
        Assert.Equal(0.57872, Js.Num(unit["org"]), 10);
        Assert.Equal(0.5, Js.Num(unit["str"]));
        Assert.False(army.ContainsKey("cut"));
    }

    [Fact]
    public void NavalArmyUsesMinimumTimberFillForSupply()
    {
        var state = Build(
            """[{"o":"TST","loc":"IRE","naval":true,"path":[],"u":[{"k":"inf","str":0.5,"org":0.5}]}]""",
            """{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0}}""",
            """{"TST":{"tag":"TST","tech":{},"sp":{"mil":0.5},"fill":{"timber":0.5}}}""");
        ApplySupply(state);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        var unit = (JsObject)((List<object?>)army["u"]!)[0]!;
        Assert.Equal(0.563, Js.Num(unit["org"]), 10);
        Assert.Equal(0.525, Js.Num(unit["str"]), 10);
    }

    [Fact]
    public void NavalArmyWithoutFillUsesSevenTenthsProvision()
    {
        var state = Build(
            """[{"o":"TST","loc":"IRE","naval":true,"path":[],"u":[{"k":"inf","str":0.5,"org":0.5}]}]""",
            """{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0}}""",
            """{"TST":{"tag":"TST","tech":{},"sp":{"mil":0.5}}}""");
        ApplySupply(state);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        var unit = (JsObject)((List<object?>)army["u"]!)[0]!;
        Assert.Equal(0.5738, Js.Num(unit["org"]), 10);
        Assert.Equal(0.535, Js.Num(unit["str"]), 10);
    }

    [Fact]
    public void OverCapacityPenaltyIsReducedByDiggingIn()
    {
        const string template = """
            [{"o":"TST","loc":"IRE","path":[],"dc":__DC__,"u":[__UNITS__]}]
            """;
        var units = string.Join(",", Enumerable.Repeat("""{"k":"inf","str":0.5,"org":0.5}""", 12));
        var normal = Build(template.Replace("__DC__", "0").Replace("__UNITS__", units),
            """{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0}}""",
            """{"TST":{"tag":"TST","tech":{},"sp":{"mil":0.5},"fill":{}}}""");
        ApplySupply(normal);
        var normalUnit = (JsObject)((List<object?>)((JsObject)((List<object?>)normal.G["armies"]!)[0]!)
            ["u"]!)[0]!;
        Assert.Equal(0.53333333333, Js.Num(normalUnit["str"]), 10);
        Assert.Equal(0.59, Js.Num(normalUnit["org"]), 10);
        var dug = Build(template.Replace("__DC__", "4").Replace("__UNITS__", units),
            """{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0}}""",
            """{"TST":{"tag":"TST","tech":{},"sp":{"mil":0.5},"fill":{}}}""");
        ApplySupply(dug);
        var dugUnit = (JsObject)((List<object?>)((JsObject)((List<object?>)dug.G["armies"]!)[0]!)
            ["u"]!)[0]!;
        Assert.Equal(0.54, Js.Num(dugUnit["str"]), 10);
    }

    [Fact]
    public void RebelArmyLosesOnePercentAndSkipsCountrySupplyRules()
    {
        var state = Build(
            """[{"o":"TST","loc":"IRE","reb":true,"path":[],"u":[{"k":"inf","str":0.5,"org":0.5}]}]""",
            """{"IRE":{"id":"IRE","t":"p","rail":0,"fort":0}}""", "{}");
        ApplySupply(state);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        var unit = (JsObject)((List<object?>)army["u"]!)[0]!;
        Assert.Equal(0.57872, Js.Num(unit["org"]), 10);
        Assert.Equal(0.49, Js.Num(unit["str"]), 10);
    }

    [Fact]
    public void BrokenUnitsAtOrBelowEightHundredthsAreRemoved()
    {
        var state = Build(
            """[{"o":"TST","loc":"IRE","reb":true,"path":[],"u":[{"k":"inf","str":0.085,"org":0.5},{"k":"inf","str":0.1,"org":0.5}]}]""",
            """{"IRE":{"id":"IRE","t":"p","rail":0,"fort":0}}""", "{}");
        ApplySupply(state);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        var unit = (JsObject)Assert.Single((List<object?>)army["u"]!)!;
        Assert.Equal(0.09, Js.Num(unit["str"]), 10);
        Assert.Equal(0.57872, Js.Num(unit["org"]), 10);
    }

    [Fact]
    public void CutOffLandArmyLosesOrganizationEachMonth()
    {
        var state = Build(
            """[{"o":"TST","loc":"IRE","path":[],"dc":0,"u":[{"k":"inf","str":0.5,"org":0.9}]}]""",
            """{"IRE":{"id":"IRE","o":"OTH","ctl":"OTH","t":"p","rail":0,"fort":0}}""",
            """{"TST":{"tag":"TST","tech":{},"ally":[],"war":[],"fill":{"arms":0.8,"ammo":0.8,"canned":0.8}},"OTH":{"tag":"OTH","alive":true,"ally":[],"war":[]}}""");
        ApplySupply(state);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        var unit = (JsObject)((List<object?>)army["u"]!)[0]!;
        Assert.Equal(1.0, army["cut"]);
        Assert.Equal(0.66666666667, Js.Num(unit["org"]), 10);
        Assert.Equal(0.5, Js.Num(unit["str"]));
        ApplySupply(state);
        Assert.Equal(2.0, army["cut"]);
        Assert.Equal(0.33333333333, Js.Num(unit["org"]), 10);
    }

    [Fact]
    public void CutOffArmySurrendersWithPlayerMessage()
    {
        var state = Build(
            """[{"o":"TST","loc":"IRE","path":[],"cut":3,"u":[{"k":"inf","str":0.5,"org":0.5}]}]""",
            """{"IRE":{"id":"IRE","n":"Tir","o":"OTH","ctl":"OTH","t":"p","rail":0,"fort":0}}""",
            """{"TST":{"tag":"TST","n":"Testland","tech":{},"ally":[],"war":[],"fill":{}}}""",
            ""","player":"TST","msgs":[]""");
        ApplySupply(state);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        Assert.Empty((List<object?>)army["u"]!);
        Assert.Equal(4.0, army["cut"]);
        var message = (JsObject)((List<object?>)state.G["msgs"]!)[0]!;
        Assert.Equal("Our army at Tir is cut off and surrenders.", message["txt"]);
    }

    [Fact]
    public void CutOffArmySurrendersToLivingFoeAndScoresWar()
    {
        var state = Build(
            """[{"o":"TST","loc":"IRE","path":[],"cut":3,"u":[{"k":"inf","str":0.5,"org":0.5}]}]""",
            """{"IRE":{"id":"IRE","n":"Tir","o":"OTH","ctl":"OTH","t":"p","rail":0,"fort":0}}""",
            """{"TST":{"tag":"TST","n":"Testland","tech":{},"ally":[],"war":[1],"fill":{}},"OTH":{"tag":"OTH","n":"Otherland","alive":true,"ally":[],"war":[]}}""",
            ""","player":"OTH","msgs":[],"wars":[{"id":1,"att":["TST"],"def":["OTH"],"ws":0}]""");
        ApplySupply(state);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        Assert.Empty((List<object?>)army["u"]!);
        var war = (JsObject)((List<object?>)state.G["wars"]!)[0]!;
        Assert.Equal(-1.0, war["ws"]);
        var message = (JsObject)((List<object?>)state.G["msgs"]!)[0]!;
        Assert.Equal("Testland army at Tir is cut off and surrenders to us.", message["txt"]);
    }

    [Fact]
    public void SteamshipFarFromCoalRecoversAtHalfRate()
    {
        var far = Build(
            """[{"o":"TST","loc":"IRE","naval":true,"path":[],"u":[{"k":"iron","str":0.5,"org":0.5}]}]""",
            """{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0,"sea":false}}""",
            """{"TST":{"tag":"TST","tech":{},"sp":{"mil":0.5},"fill":{"timber":1}}}""");
        ApplySupply(far);
        var farUnit = (JsObject)((List<object?>)((JsObject)((List<object?>)far.G["armies"]!)[0]!)
            ["u"]!)[0]!;
        Assert.Equal(0.545, Js.Num(farUnit["org"]), 10);
        Assert.Equal(0.55, Js.Num(farUnit["str"]), 10);
        var home = Build(
            """[{"o":"TST","loc":"IRE","naval":true,"path":[],"u":[{"k":"iron","str":0.5,"org":0.5}]}]""",
            """{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0,"sea":true}}""",
            """{"TST":{"tag":"TST","tech":{},"sp":{"mil":0.5},"fill":{"timber":1}}}""");
        ApplySupply(home);
        var homeUnit = (JsObject)((List<object?>)((JsObject)((List<object?>)home.G["armies"]!)[0]!)
            ["u"]!)[0]!;
        Assert.Equal(0.59, Js.Num(homeUnit["org"]), 10);
    }
}
