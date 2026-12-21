#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class CivilWarCheckTests
{
    private static string Num(double value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Pop(string culture, double size, double mil, string support = "{}") =>
        "{\"t\":\"FAR\",\"c\":\"" + culture + "\",\"n\":" + Num(size) + ",\"mil\":" + Num(mil) +
        ",\"id\":" + support + "}";

    private static string Prov(string id, string pops) =>
        "\"" + id + "\":{\"id\":\"" + id + "\",\"n\":\"" + id + "\",\"o\":\"Testland\",\"ctl\":\"Testland\","
        + "\"pop\":1,\"un\":0,\"core\":[\"Testland\"],\"build\":[],\"pops\":[" + pops + "]}";

    private static State Build(string provinces, double statPop) => State.FromCore(
        "{\"t\":0,\"seed\":7,\"player\":\"Testland\","
        + "\"c\":{\"Testland\":{\"tag\":\"Testland\",\"n\":\"Testland\",\"gov\":\"abs\",\"ideo\":\"CON\","
        + "\"cul\":\"test\",\"acc\":[],\"war\":[],\"stat\":{\"pop\":" + Num(statPop) + "},"
        + "\"reforms\":{\"parties\":0},\"alive\":true,\"cap\":\"P\",\"tariff\":0.2}},"
        + "\"prov\":{" + provinces + "},"
        + "\"armies\":[],\"msgs\":[],\"price\":{\"grain\":2},\"ext\":{},\"nextArmyId\":1,"
        + "\"saveSchema\":3,\"ruleset\":\"classic\"}");

    private static JsObject Country(State state) => Helpers.C(state, "Testland")!;
    private static List<object?> Armies(State state) => (List<object?>)state.G["armies"]!;

    private static State ThresholdState(double size)
    {
        var pops = Pop("polish", size, 6.0);
        return Build(Prov("P", pops), 1000.0);
    }

    [Fact]
    public void FourteenPercentIsQuietAndSixteenPercentStarts()
    {
        var quiet = ThresholdState(700.0);
        CivilWarCheck.Month(quiet, Country(quiet));
        Assert.False(Js.Truthy(Country(quiet).Get("cw")));
        Assert.Empty(Armies(quiet));

        var angry = ThresholdState(800.0);
        var seed = angry.G["seed"];
        CivilWarCheck.Month(angry, Country(angry));
        var cw = Assert.IsType<JsObject>(Country(angry).Get("cw"));
        Assert.Equal("N:polish", Js.Str(cw.Get("key")));
        Assert.Equal(0.0, Js.Num(cw.Get("t")));
        Assert.Single(Armies(angry));
        Assert.Equal(4, UnitCount(angry));
        Assert.Equal(seed, angry.G["seed"]);
    }

    [Fact]
    public void ReformAimNeverStartsACivilWar()
    {
        var pops = Pop("test", 2500.0, 8.0, "{\"LIB\":1}");
        var state = Build(Prov("P", pops), 5000.0);
        CivilWarCheck.Month(state, Country(state));
        Assert.False(Js.Truthy(Country(state).Get("cw")));
        Assert.Empty(Armies(state));
    }

    [Fact]
    public void CivilWarUsesAtMostThreeProvincesAndTheUnitFormula()
    {
        var provinces = Prov("P1", Pop("polish", 500.0, 6.0)) + ","
            + Prov("P2", Pop("polish", 1000.0, 6.0)) + ","
            + Prov("P3", Pop("polish", 1500.0, 6.0)) + ","
            + Prov("P4", Pop("polish", 1000.0, 6.0));
        var state = Build(provinces, 5000.0);
        var country = Country(state);
        CivilWarCheck.Month(state, country);
        Assert.NotNull(country.Get("cw"));
        var armies = Armies(state).Cast<JsObject>().ToList();
        Assert.Equal(3, armies.Count);
        Assert.Equal(13, UnitCount(state));
        Assert.All(armies, army => Assert.Equal(War.Ids.Reb, Js.Str(army.Get("o"))));
        Assert.All(armies, army =>
        {
            var reb = Assert.IsType<JsObject>(army.Get("reb"));
            Assert.Equal("N:polish", Js.Str(reb.Get("key")));
            Assert.Equal("Testland", Js.Str(reb.Get("vs")));
        });
        var locations = armies.Select(army => Js.Str(army.Get("loc"))).ToList();
        Assert.Equal(3, locations.Distinct().Count());
        Assert.DoesNotContain("P1", locations);
        Assert.Equal(5, ((List<object?>)armies[0]["u"]!).Count);
    }

    [Fact]
    public void CooldownAndClearingFollowTheWarState()
    {
        var state = ThresholdState(800.0);
        var country = Country(state);
        CivilWarCheck.Month(state, country);
        Assert.NotNull(country.Get("cw"));

        state.G["t"] = 30.0;
        Armies(state).Clear();
        CivilWarCheck.Month(state, country);
        Assert.Null(country.Get("cw"));
        Assert.Empty(Armies(state));

        state.G["t"] = 60.0;
        CivilWarCheck.Month(state, country);
        var cw = Assert.IsType<JsObject>(country.Get("cw"));
        Assert.Equal(60.0, Js.Num(cw.Get("t")));
        Assert.Equal(4, UnitCount(state));
    }

    [Fact]
    public void CivilWarClearsOnlyWhenTheLastRebelArmyIsGone()
    {
        var provinces = Prov("P2", Pop("polish", 1000.0, 6.0)) + ","
            + Prov("P3", Pop("polish", 1500.0, 6.0)) + ","
            + Prov("P4", Pop("polish", 1500.0, 6.0));
        var state = Build(provinces, 5000.0);
        var country = Country(state);
        CivilWarCheck.Month(state, country);
        Assert.NotNull(country.Get("cw"));

        Armies(state).RemoveAt(0);
        CivilWarCheck.Month(state, country);
        Assert.NotNull(country.Get("cw"));

        Armies(state).Clear();
        CivilWarCheck.Month(state, country);
        Assert.Null(country.Get("cw"));
        Assert.Empty(Armies(state));
    }

    private static int UnitCount(State state) =>
        Armies(state).Cast<JsObject>().Sum(army => ((List<object?>)army["u"]!).Count);
}
