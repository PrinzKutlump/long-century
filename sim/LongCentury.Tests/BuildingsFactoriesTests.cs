#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class BuildingsFactoriesTests
{
    private static State NewState()
    {
        var country = new JsObject
        {
            ["tag"] = "realm", ["n"] = "Aland", ["alive"] = true, ["ai"] = false, ["civ"] = true,
            ["cul"] = "english", ["acc"] = new List<object?>(), ["tech"] = new JsObject(),
            ["rel"] = new JsObject(), ["cap"] = "P1", ["fill"] = new JsObject(),
            ["stat"] = new JsObject { ["inc"] = 10.0 }, ["tr"] = 1000.0,
        };
        var province = new JsObject
        {
            ["id"] = "P1", ["n"] = "Port", ["o"] = "realm", ["ctl"] = "realm", ["col"] = 1.0,
            ["pop"] = 1000.0, ["build"] = new List<object?>(), ["factories"] = new List<object?>(),
            ["pops"] = new List<object?>
            {
                new JsObject { ["t"] = "CRA", ["c"] = "english", ["n"] = 1000.0, ["lit"] = 1.0 },
            },
        };
        return new State(new JsObject
        {
            ["t"] = 0.0, ["seed"] = 7.0, ["player"] = null, ["msgs"] = new List<object?>(),
            ["log"] = new List<object?>(), ["c"] = new JsObject { ["realm"] = country },
            ["prov"] = new JsObject { ["P1"] = province },
        });
    }

    private static string Why(JsObject c, JsObject p, string good) =>
        Js.Str(Buildings.FactoryCan(c, p, good).Get("why"));

    [Fact]
    public void FactoryCanAcceptsAndRefusesOwnershipAndTech()
    {
        var state = NewState();
        var c = Helpers.C(state, "realm")!;
        var p = Helpers.P(state, "P1")!;
        Assert.True(Js.Truthy(Buildings.FactoryCan(c, p, "clothes").Get("ok")));
        p["o"] = "otherland";
        Assert.Equal("Only in provinces we hold.", Why(c, p, "clothes"));
        p["o"] = "realm";
        c["civ"] = false;
        Assert.Equal("We need State workshops and a first mill (a modernisation reform).", Why(c, p, "clothes"));
        c["civ"] = true;
        Assert.Equal("We lack the technology to make canned food.", Why(c, p, "canned"));
        p["col"] = 0.0;
        Assert.Equal("Colonies have too few business people to run a factory.", Why(c, p, "clothes"));
        p["col"] = 1.0;
        ((List<object?>)p["build"]!).Add(new JsObject { ["k"] = "fac", ["g"] = "clothes" });
        Assert.Equal("One is already being built here.", Why(c, p, "clothes"));
    }

    [Fact]
    public void FactoryCanChecksLiteracyWorkersAndInputs()
    {
        var state = NewState();
        var c = Helpers.C(state, "realm")!;
        var p = Helpers.P(state, "P1")!;
        p["pops"] = new List<object?> { new JsObject { ["t"] = "CRA", ["c"] = "english", ["n"] = 1000.0, ["lit"] = 0.0 } };
        Assert.Equal("No literate workers here: people must learn to read first (build a school).", Why(c, p, "clothes"));
        p["pops"] = new List<object?> { new JsObject { ["t"] = "CRA", ["c"] = "english", ["n"] = 1000.0, ["lit"] = 1.0 } };
        p["factories"] = new List<object?> { new JsObject { ["lv"] = 10.0 } };
        Assert.Equal("No literate workers to spare: this province can staff 4.78 levels of mills.", Why(c, p, "clothes"));
        p["factories"] = new List<object?>();
        p["pops"] = new List<object?> { new JsObject { ["t"] = "ARI", ["c"] = "english", ["n"] = 1000.0, ["lit"] = 1.0 } };
        Assert.Equal("No free craftsmen: everyone here who can work a mill is already employed.", Why(c, p, "clothes"));
        p["pops"] = new List<object?> { new JsObject { ["t"] = "CRA", ["c"] = "english", ["n"] = 1000.0, ["lit"] = 1.0 } };
        c["fill"] = new JsObject { ["fabric"] = 0.5 };
        Assert.Equal("Not enough fabric: the market is short, so the mill would stand idle.", Why(c, p, "clothes"));
        c["fill"] = new JsObject { ["fabric"] = 0.2 };
        Assert.Equal("No fabric: the market is short, so the mill would stand idle.", Why(c, p, "clothes"));
        c["fill"] = new JsObject { ["fabric"] = 1.0, ["machinery"] = 0.5 };
        Assert.Equal("Machine parts are too scarce to build with.", Why(c, p, "clothes"));
        c["fill"] = new JsObject { ["fabric"] = 1.0, ["machinery"] = 0.6 };
        Assert.True(Js.Truthy(Buildings.FactoryCan(c, p, "clothes").Get("ok")));
    }

    [Fact]
    public void OkWhyChecksCoastFarmAndMine()
    {
        var p = new JsObject();
        Assert.Equal("Needs a coast.", Buildings.OkWhy(p, "port"));
        Assert.Equal("Needs farmland.", Buildings.OkWhy(p, "irr"));
        Assert.Equal("Needs a mine.", Buildings.OkWhy(p, "minew"));
        Assert.Null(Buildings.OkWhy(p, "other"));
        p["sea"] = true;
        p["farm"] = true;
        p["mine"] = true;
        Assert.Null(Buildings.OkWhy(p, "port"));
        Assert.Null(Buildings.OkWhy(p, "irr"));
        Assert.Null(Buildings.OkWhy(p, "minew"));
    }

    [Fact]
    public void ChkWhyCoversEachBuildingRequirement()
    {
        var state = NewState();
        var c = Helpers.C(state, "realm")!;
        var p = Helpers.P(state, "P1")!;
        p["rail"] = 0.0;
        p["sea"] = false;
        p["port"] = 1.0;
        p["pop"] = 1999.0;
        p["pops"] = new List<object?> { new JsObject { ["n"] = 100.0, ["lit"] = 0.2 } };
        Assert.Equal("Needs a railway here first.", Buildings.ChkWhy(state, c, p, "depot"));
        p["rail"] = 1.0;
        Assert.Null(Buildings.ChkWhy(state, c, p, "depot"));
        Assert.Equal("Needs a coast.", Buildings.ChkWhy(state, c, p, "dock"));
        p["sea"] = true;
        Assert.Equal("Needs a naval base of level 2 here first.", Buildings.ChkWhy(state, c, p, "dock"));
        p["port"] = 2.0;
        Assert.Null(Buildings.ChkWhy(state, c, p, "dock"));
        Assert.Null(Buildings.ChkWhy(state, c, p, "coal"));
        Assert.Null(Buildings.ChkWhy(state, c, p, "customs"));
        p["sea"] = false;
        Assert.Equal("Needs a coast.", Buildings.ChkWhy(state, c, p, "coal"));
        Assert.Equal("Needs a coast.", Buildings.ChkWhy(state, c, p, "customs"));
        Assert.Equal("Needs the central bank decision.", Buildings.ChkWhy(state, c, p, "bank"));
        state.G["decDone"] = new JsObject { ["realm"] = new List<object?> { "bank" } };
        Assert.Null(Buildings.ChkWhy(state, c, p, "bank"));
        Assert.Null(Buildings.ChkWhy(state, c, p, "exchange"));
        p["id"] = "P2";
        Assert.Equal("Only in the capital.", Buildings.ChkWhy(state, c, p, "exchange"));
        p["id"] = "P1";
        Assert.Equal("Needs a literacy of 35% here.", Buildings.ChkWhy(state, c, p, "college"));
        p["pops"] = new List<object?> { new JsObject { ["n"] = 100.0, ["lit"] = 0.5 } };
        Assert.Null(Buildings.ChkWhy(state, c, p, "college"));
        Assert.Equal("Only in cities of two million people or more.", Buildings.ChkWhy(state, c, p, "water"));
        p["pop"] = 2000.0;
        Assert.Null(Buildings.ChkWhy(state, c, p, "water"));
        Assert.Equal("Needs a factory here.", Buildings.ChkWhy(state, c, p, "power"));
        ((List<object?>)p["factories"]!).Add(new JsObject { ["lv"] = 0.0 });
        Assert.Equal("Needs a factory here.", Buildings.ChkWhy(state, c, p, "power"));
        ((List<object?>)p["factories"]!).Add(new JsObject { ["lv"] = 1.0 });
        Assert.Null(Buildings.ChkWhy(state, c, p, "power"));
        Assert.Null(Buildings.ChkWhy(state, c, p, "other"));
    }

    [Fact]
    public void FactoriesFiltersJsObjectsAndFailBuildsError()
    {
        var p = new JsObject { ["factories"] = new List<object?> { new JsObject { ["lv"] = 1.0 }, null, 7.0, new JsObject { ["lv"] = 2.0 } } };
        var list = Buildings.Factories(p).ToArray();
        Assert.Equal(2, list.Length);
        Assert.Equal(1.0, Js.Num(list[0].Get("lv")));
        Assert.Equal(2.0, Js.Num(list[1].Get("lv")));
        var fail = Buildings.Fail("broken");
        Assert.False(Js.Truthy(fail.Get("ok")));
        Assert.Equal("broken", Js.Str(fail.Get("why")));
    }

    [Fact]
    public void PopAvgIsWeightedByPopulationAndEmptyIsZero()
    {
        var p = new JsObject
        {
            ["pops"] = new List<object?>
            {
                new JsObject { ["n"] = 100.0, ["lit"] = 0.2 },
                null,
                new JsObject { ["n"] = 300.0, ["lit"] = 0.6 },
            },
        };
        Assert.Equal(0.5, Buildings.PopAvg(p, "lit"), 12);
        p["pops"] = new List<object?>();
        Assert.Equal(0.0, Buildings.PopAvg(p, "lit"), 12);
        p["pops"] = new List<object?> { new JsObject { ["n"] = 0.0, ["lit"] = 0.6 } };
        Assert.Equal(0.0, Buildings.PopAvg(p, "lit"), 12);
    }

    [Fact]
    public void NeedTFormatsTheTechName()
    {
        Assert.Equal("Needs the telegraph.", Buildings.NeedT("telegraph"));
        Assert.Equal("Needs Post-Napoleonic drill.", Buildings.NeedT("mil_drill"));
    }
}
