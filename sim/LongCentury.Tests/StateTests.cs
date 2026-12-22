#nullable enable
using System;
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B537: pin the current behaviour of State (constants, PList, FromCore and text writers).</summary>
public sealed class StateTests
{
    [Fact]
    public void ConstantsAndDefaultStateValuesMatchTheSource()
    {
        Assert.Equal(5, State.ModelRev);
        Assert.Equal(3, State.SaveSchema);
        Assert.Equal("classic", State.SaveRuleset);
        Assert.Equal(18, State.SaveSkip.Count);
        Assert.Contains("plist", State.SaveSkip);
        Assert.Contains("_n", State.SaveSkip);
        Assert.Contains("grainFreight", State.SaveSkip);
        Assert.Contains("_gdp", State.SaveSkip);
        Assert.Equal(new HashSet<string> { "localMarket", "landUse" }, State.SaveOwnOnly);

        var g = (JsObject)Canon.Parse("{\"t\":7.9,\"player\":null,\"c\":{},\"prov\":{}}")!;
        var state = new State(g);
        Assert.Same(g, state.G);
        Assert.Equal(7, state.T);
        Assert.Null(state.Player);
        Assert.Same(g["prov"], state.Prov);
        Assert.Same(g["c"], state.Nations);
        Assert.Equal(1.0, state.Uid);
        Assert.Empty(state.PList);
    }

    [Fact]
    public void RebuildPListFollowsProvinceKeyOrderAndMarksProvinces()
    {
        var g = (JsObject)Canon.Parse("""
            {"t":0,"c":{},"prov":{"P2":{"id":"P2"},"P1":{"id":"P1"}}}
            """)!;
        var state = new State(g);
        Assert.Equal(2, state.PList.Count);
        Assert.Equal("P2", Js.Str(state.PList[0].Get("id")));
        Assert.Equal("P1", Js.Str(state.PList[1].Get("id")));
        Assert.True(state.PList[0].IsProvince);
        Assert.True(state.PList[1].IsProvince);

        ((JsObject)g["prov"]!)["P3"] = new JsObject { ["id"] = "P3" };
        Assert.Equal(2, state.PList.Count);
        state.RebuildPList();
        Assert.Equal(3, state.PList.Count);
        Assert.Equal("P3", Js.Str(state.PList[2].Get("id")));
        Assert.True(state.PList[2].IsProvince);
        state.OwnerCache = new Dictionary<string, List<JsObject>>();
        state.RebuildPList();
        Assert.Null(state.OwnerCache);
    }

    [Fact]
    public void FromCoreExtractsSaveFieldsAndRemovesThemFromG()
    {
        var state = State.FromCore(
            "{\"t\":12,\"player\":\"player-a\",\"c\":{},\"prov\":{},\"keep\":1," +
            "\"nextArmyId\":42,\"saveSchema\":3,\"ruleset\":\"classic\"}");
        Assert.Equal(12, state.T);
        Assert.Equal("player-a", state.Player);
        Assert.Equal(42.0, state.Uid);
        Assert.Equal(1.0, Js.Num(state.G.Get("keep")));
        Assert.False(state.G.ContainsKey("nextArmyId"));
        Assert.False(state.G.ContainsKey("saveSchema"));
        Assert.False(state.G.ContainsKey("ruleset"));

        var missing = State.FromCore("{\"t\":0,\"c\":{},\"prov\":{},\"nextArmyId\":\"bad\"}");
        Assert.Equal(1.0, missing.Uid);
        Assert.Throws<FormatException>(() => State.FromCore("[]"));
    }

    [Fact]
    public void CoreTextWritesSaveFieldsAndAppliesSkipFilters()
    {
        var g = (JsObject)Canon.Parse("""
            {"t":0,"seed":7,"player":"player-a","plist":[1],"_n":9,"grainFreight":2,
             "prov":{"A":{"o":"player-a","pop":10,"localMarket":1,"landUse":2,"ext":{"x":1},"_gdp":3},
                     "B":{"o":"other","pop":5,"localMarket":4,"landUse":5,"ext":{"y":2}}},
             "c":{},"q":{"landUse":4}}
            """)!;
        var state = new State(g) { Uid = 12 };
        Assert.Equal(
            "{\"t\":0,\"seed\":7,\"player\":\"player-a\",\"prov\":{\"A\":{\"o\":\"player-a\",\"pop\":10," +
            "\"localMarket\":1,\"landUse\":2},\"B\":{\"o\":\"other\",\"pop\":5}}," +
            "\"c\":{},\"q\":{},\"nextArmyId\":12,\"saveSchema\":3,\"ruleset\":\"classic\"}",
            state.CoreText());
    }

    [Fact]
    public void FullTextDropsOnlyPlistAndKeepsCachesAndExt()
    {
        var g = (JsObject)Canon.Parse("""
            {"t":1,"plist":[1],"_n":9,"ext":{"top":1},
             "prov":{"A":{"o":"player-a","pop":10,"localMarket":1,"landUse":2,"ext":{"x":1}}},
             "c":{}}
            """)!;
        var state = new State(g) { Uid = 5 };
        Assert.Equal(
            "{\"t\":1,\"_n\":9,\"ext\":{\"top\":1}," +
            "\"prov\":{\"A\":{\"o\":\"player-a\",\"pop\":10,\"localMarket\":1,\"landUse\":2,\"ext\":{\"x\":1}}}," +
            "\"c\":{},\"nextArmyId\":5,\"saveSchema\":3,\"ruleset\":\"classic\"}",
            state.FullText());
    }

    [Fact]
    public void NewGameBuildsMonthZeroWithTheDefaultPlayer()
    {
        var state = State.NewGame(7);
        Assert.Equal(0, state.T);
        Assert.Equal(NationTags.Of("Switzerland"), state.Player);
        Assert.Equal(3835194077.0, Js.Num(state.G.Get("seed")));
        Assert.NotEmpty(state.PList);
        Assert.True(state.Uid >= 1.0);
    }
}
