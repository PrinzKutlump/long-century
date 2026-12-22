#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B538: pin the ported step registry and its argument routing in Steps.cs.</summary>
public sealed class StepsTests
{
    private static State MakeState(params JsObject[] countries)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = 0.0, ["seed"] = 7.0, ["player"] = null, ["price"] = new JsObject(),
            ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
            ["armies"] = new List<object?>(), ["wars"] = new List<object?>(),
            ["ev"] = new JsObject(), ["gp"] = new List<object?>(), ["c"] = nations, ["prov"] = new JsObject(),
        });
    }

    [Fact]
    public void PortedRegistryContainsTheExpectedStepNamesAndOrdinalComparer()
    {
        var expected = new[]
        {
            "execCommand", "eventsMonth", "battleTick", "siegeTick", "moveTick", "blockadeMonth", "thGet",
            "navRun", "thSync", "thMonth", "armyMonth", "rankPowers", "diploMonth", "owesMonth", "peaceMonth",
            "coalMonth", "aiGuarantees", "colonizeMonth", "aiWarMonth", "crisisResolve", "purgeWars", "declareWar",
            "endWar", "nsTransfer", "theatreOrders", "thTransfer", "mobMonth", "aiMob", "aiRecruit", "recruitTick",
            "genMonth", "polMonth", "unify", "movements", "uprisings", "rebelWin", "transferProv", "election",
            "setRuling", "socMonth", "researchMonth", "acceptCultures", "emigrate",
        };
        // Steps.Ported is shared static state: other tests (e.g. Turn.Register in StepTests) add keys,
        // so pin that every expected name is present rather than an exact count.
        foreach (var name in expected) Assert.True(Steps.Ported.ContainsKey(name), $"missing step {name}");
        Assert.Same(StringComparer.Ordinal, Steps.Ported.Comparer);
        Assert.All(Steps.Ported.Values, handler => Assert.NotNull(handler));
    }

    [Fact]
    public void TransferProvStepResolvesTheProvinceIdAndNewOwnerArguments()
    {
        var state = MakeState();
        var province = new JsObject
        {
            ["id"] = "P1", ["o"] = "owner-a", ["ctl"] = "owner-a",
            ["core"] = new List<object?> { "owner-a" }, ["build"] = new List<object?>(),
        };
        state.Prov["P1"] = province;
        state.RebuildPList();
        var argument = new JsObject { ["id"] = "P1" };
        Steps.Ported["transferProv"](state, new List<object?> { argument, "owner-b" });
        Assert.Equal("owner-b", Js.Str(province.Get("o")));
        Assert.Equal("owner-b", Js.Str(province.Get("ctl")));
        Assert.Equal(new object?[] { "owner-a", "owner-b" }, (List<object?>)province["core"]!);
        Assert.Empty((List<object?>)province["build"]!);
    }

    [Fact]
    public void SetRulingStepReadsCountryAndIdeologyAndClampsTariff()
    {
        var tag = "owner-a";
        var country = new JsObject { ["tag"] = tag, ["tariff"] = 999.0 };
        var state = MakeState(country);
        var argument = new JsObject { ["tag"] = tag };
        Steps.Ported["setRuling"](state, new List<object?> { argument, NationDataIds.Lib });
        var stored = Helpers.C(state, tag)!;
        var party = (JsObject)((JsObject)Tables.Get("PARTY_OF"))[NationDataIds.Lib]!;
        var trade = (JsObject)((JsObject)Tables.Get("TRADE"))[Js.Str(party.Get("trade"))!]!;
        Assert.Equal(NationDataIds.Lib, Js.Str(stored.Get("ideo")));
        Assert.Equal(Js.Str(party.Get("econ")), Js.Str(stored.Get("econ")));
        Assert.Equal(Js.Str(party.Get("trade")), Js.Str(stored.Get("trade")));
        Assert.Equal(Js.Str(party.Get("cit")), Js.Str(stored.Get("cit")));
        Assert.Equal(Js.Num(trade.Get("max")), Js.Num(stored.Get("tariff")));
    }

    [Fact]
    public void ResearchMonthStepRunsWithoutArguments()
    {
        var tag = "owner-a";
        var country = new JsObject
        {
            ["tag"] = tag, ["n"] = tag, ["alive"] = true, ["ai"] = false, ["civ"] = true,
            ["rp"] = 0.0, ["resQ"] = new List<object?>(), ["res"] = null,
            ["stat"] = new JsObject { ["pop"] = 10000.0, ["lit"] = .5, ["inc"] = 100.0, ["N"] = new JsObject() },
            ["reforms"] = new JsObject(), ["tech"] = new JsObject(), ["gwx"] = new JsObject(),
            ["_bx"] = new JsObject { ["rp"] = 0.0 }, ["lit"] = .5,
        };
        var state = MakeState(country);
        Steps.Ported["researchMonth"](state, new List<object?>());
        var points = Js.Num(((JsObject)country["stat"]!).Get("rp"));
        Assert.True(points > 0);
        Assert.Equal(points, Js.Num(country.Get("rp")));
        Assert.NotNull(country.Get("resQ"));
    }
}
