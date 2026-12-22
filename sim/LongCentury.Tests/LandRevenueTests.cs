#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B531: pin the current behaviour of LandRevenue (GD9h2 #802).</summary>
public sealed class LandRevenueTests
{
    private static JsObject Country(string tag) => new()
    {
        ["tag"] = tag, ["n"] = tag, ["alive"] = true, ["ai"] = true, ["rel"] = new JsObject(),
        ["war"] = new List<object?>(),
    };

    private static JsObject Pop(string type, double n, double tax = 0, double cash = 0) => new()
    {
        ["t"] = type, ["n"] = n, ["_tax"] = tax, ["cash"] = cash, ["mil"] = 1.0,
    };

    private static JsObject Province(string id, string? owner, string? ctl, params JsObject[] pops) => new()
    {
        ["id"] = id, ["n"] = id, ["o"] = owner, ["ctl"] = ctl,
        ["pops"] = pops.Cast<object?>().ToList(),
    };

    private static State MakeState(double t, params JsObject[] countries)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = t, ["seed"] = 7.0, ["player"] = null, ["price"] = new JsObject(),
            ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
            ["armies"] = new List<object?>(), ["wars"] = new List<object?>(),
            ["ev"] = new JsObject(), ["gp"] = new List<object?>(), ["c"] = nations, ["prov"] = new JsObject(),
        });
    }

    private static void Add(State state, params JsObject[] provinces)
    {
        foreach (var province in provinces) state.Prov[Js.Str(province.Get("id"))] = province;
        state.RebuildPList();
    }

    private static string District(int index) => Js.Str(((List<object?>)Tables.Get("COMPANY_DISTRICTS"))[index]!);

    [Fact]
    public void VoteCountsRuralClassesAndComputesYesAndAdministration()
    {
        var tag = NationDataIds.Gbr;
        var other = NationDataIds.Usa;
        var s = MakeState(0, Country(tag));
        Add(s,
            Province("P1", tag, tag,
                Pop(NationDataIds.Ari, 10), Pop(NationDataIds.Far, 100), Pop(NationDataIds.Cra, 20),
                Pop(NationDataIds.Art, 10), Pop(NationDataIds.Cap, 5), Pop(NationDataIds.Bur, 8)),
            Province("P2", tag, other, Pop(NationDataIds.Far, 999)),
            Province("P3", other, other, Pop(NationDataIds.Ari, 999)));
        var country = Helpers.C(s, tag)!;
        var vote = LandRevenue.Vote(s, country, false);
        Assert.Equal(100.0, Js.Num(vote.Get("landholders")));
        Assert.Equal(100.0, Js.Num(vote.Get("cultivators")));
        Assert.Equal(100.0, Js.Num(vote.Get("towns")));
        Assert.Equal(8.0, Js.Num(vote.Get("staff")));
        Assert.Equal((100 * .2 + 100 * .68 + 100 * .61) / 300, Js.Num(vote.Get("yes")), 12);
        Assert.Equal(1.0, Js.Num(vote.Get("administration")));
        Assert.False(Js.Truthy(vote.Get("passes")));

        var amended = LandRevenue.Vote(s, country, true);
        Assert.Equal((100 * .8 + 100 * .48 + 100 * .61) / 300, Js.Num(amended.Get("yes")), 12);
        Assert.True(Js.Truthy(amended.Get("passes")));

        var empty = MakeState(0, Country(tag));
        Add(empty, Province("P1", tag, tag));
        var none = LandRevenue.Vote(empty, Helpers.C(empty, tag)!, false);
        Assert.Equal(0.0, Js.Num(none.Get("yes")));
        Assert.Equal(0.0, Js.Num(none.Get("administration")));
        Assert.False(Js.Truthy(none.Get("passes")));
    }

    [Fact]
    public void RateAppliesOnlyToEnactedReformInControlledProvince()
    {
        var tag = NationDataIds.Gbr;
        var other = NationDataIds.Usa;
        var country = new JsObject { ["tag"] = tag };
        var province = new JsObject { ["ctl"] = tag };
        var far = new JsObject { ["t"] = NationDataIds.Far };
        var ari = new JsObject { ["t"] = NationDataIds.Ari };
        var bur = new JsObject { ["t"] = NationDataIds.Bur };

        Assert.Equal(0.0, LandRevenue.Rate(country, province, far, 5.0));
        country["landRevenue"] = new JsObject { ["enacted"] = false, ["amended"] = false };
        Assert.Equal(0.0, LandRevenue.Rate(country, province, far, 5.0));
        country["landRevenue"] = new JsObject { ["enacted"] = true, ["amended"] = false };
        Assert.Equal(-.06, LandRevenue.Rate(country, province, far, 5.0), 12);
        Assert.Equal(.1, LandRevenue.Rate(country, province, ari, 5.0), 12);
        Assert.Equal(0.0, LandRevenue.Rate(country, province, bur, 5.0));
        province["ctl"] = other;
        Assert.Equal(0.0, LandRevenue.Rate(country, province, far, 5.0));
        province["ctl"] = tag;
        country["landRevenue"] = new JsObject { ["enacted"] = true, ["amended"] = true };
        Assert.Equal(-.03, LandRevenue.Rate(country, province, far, 5.0), 12);
        Assert.Equal(.04, LandRevenue.Rate(country, province, ari, 5.0), 12);
    }

    [Fact]
    public void IndiaAdministratorChecksOwnershipDistrictControlAndTransfer()
    {
        var gbr = NationDataIds.Gbr;
        var other = NationDataIds.Usa;
        var threshold = Js.Num(Tables.Get("COMPANY_TRANSFER"));
        var district = District(0);
        var s = MakeState(0, Country(gbr));
        var p = Province(district, gbr, gbr);
        Add(s, p);
        Assert.Null(LandRevenue.IndiaAdministrator(s, null));
        Assert.Equal("East India Company", LandRevenue.IndiaAdministrator(s, p));
        p["ctl"] = other;
        Assert.Equal("Occupied", LandRevenue.IndiaAdministrator(s, p));
        p["ctl"] = gbr;
        p["o"] = other;
        Assert.Null(LandRevenue.IndiaAdministrator(s, p));
        p["o"] = gbr;
        var outside = Province("P1", gbr, gbr);
        Add(s, outside);
        Assert.Null(LandRevenue.IndiaAdministrator(s, outside));
        s.G["t"] = threshold;
        Assert.Equal("Crown administration", LandRevenue.IndiaAdministrator(s, p));
        s.G["t"] = threshold - 1;
        Assert.Equal("East India Company", LandRevenue.IndiaAdministrator(s, p));
    }

    [Fact]
    public void CompanyBudgetCollectsTaxesPaysOfficialsAndTransfersReserve()
    {
        var gbr = NationDataIds.Gbr;
        var bur = NationDataIds.Bur;
        var far = NationDataIds.Far;
        var threshold = Js.Num(Tables.Get("COMPANY_TRANSFER"));
        var country = Country(gbr);
        country["companyBudget"] = new JsObject { ["reserve"] = 30.0 };
        var s = MakeState(0, country);
        var d0 = District(0);
        var d1 = District(1);
        var p0 = Province(d0, gbr, gbr, Pop(bur, 10, 60), Pop(far, 90, 40));
        var p1 = Province(d1, gbr, gbr, Pop(bur, 5, 50));
        Add(s, p0, p1);
        var retained = LandRevenue.CompanyBudget(s, country);
        Assert.True(Steps.Ported.ContainsKey("companyBudget"));
        Assert.Equal(18.0, retained);
        var cb = (JsObject)country["companyBudget"]!;
        Assert.Equal(0.0, Js.Num(cb.Get("month")));
        Assert.Equal(150.0, Js.Num(cb.Get("taxes")));
        Assert.Equal(18.0, Js.Num(cb.Get("retained")));
        Assert.Equal(13.5, Js.Num(cb.Get("spent")));
        Assert.Equal(132.0, Js.Num(cb.Get("remitted")));
        Assert.Equal(34.5, Js.Num(cb.Get("reserve")));
        Assert.Equal(0.0, Js.Num(cb.Get("transferred")));
        Assert.Equal(9.0, Js.Num(((JsObject)((List<object?>)p0["pops"]!)[0]!).Get("cash")));
        Assert.Equal(4.5, Js.Num(((JsObject)((List<object?>)p1["pops"]!)[0]!).Get("cash")));

        s.G["t"] = threshold;
        var transfer = LandRevenue.CompanyBudget(s, country);
        Assert.Equal(-34.5, transfer);
        var cb2 = (JsObject)country["companyBudget"]!;
        Assert.Equal(0.0, Js.Num(cb2.Get("taxes")));
        Assert.Equal(0.0, Js.Num(cb2.Get("retained")));
        Assert.Equal(0.0, Js.Num(cb2.Get("spent")));
        Assert.Equal(0.0, Js.Num(cb2.Get("remitted")));
        Assert.Equal(34.5, Js.Num(cb2.Get("transferred")));
        Assert.Equal(0.0, Js.Num(cb2.Get("reserve")));
        Assert.Equal(9.0, Js.Num(((JsObject)((List<object?>)p0["pops"]!)[0]!).Get("cash")));
        Assert.Equal(4.5, Js.Num(((JsObject)((List<object?>)p1["pops"]!)[0]!).Get("cash")));

        var emptyCountry = Country(gbr);
        var empty = MakeState(0, emptyCountry);
        Add(empty, Province(d0, gbr, gbr, Pop(far, 100, 50)));
        Assert.Equal(6.0, LandRevenue.CompanyBudget(empty, emptyCountry));
        var cb3 = (JsObject)emptyCountry["companyBudget"]!;
        Assert.Equal(0.0, Js.Num(cb3.Get("spent")));
        Assert.Equal(6.0, Js.Num(cb3.Get("reserve")));
    }
}
