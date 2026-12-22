#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-PoliticsMonth (B513): pins Politics.Month, Unify, ModernisationOrder and TakeMeijiDecision.</summary>
public sealed class PoliticsMonthTests
{
    private static JsObject Province(string id, string owner, string? name = null) => new()
    {
        ["id"] = id, ["n"] = name ?? id, ["o"] = owner, ["ctl"] = owner,
        ["core"] = new List<object?> { owner }, ["build"] = new List<object?>(), ["pops"] = new List<object?>(),
        ["pop"] = 100.0,
    };

    private static JsObject Country(string tag, string name) => new()
    {
        ["tag"] = tag, ["n"] = name, ["alive"] = true, ["civ"] = false, ["gov"] = "abs", ["cul"] = "test",
        ["pres"] = 10.0, ["acc"] = new List<object?>(),
        ["stat"] = new JsObject { ["inc"] = 0.0, ["exp"] = 0.0, ["lit"] = 0.0 },
        ["reforms"] = new JsObject { ["press"] = 0.0, ["parties"] = 0.0 }, ["modRef"] = new List<object?>(),
    };

    private static State Build(JsObject countries, JsObject provinces, double t = 0, string player = "HOM")
    {
        var g = new JsObject
        {
            ["t"] = t, ["seed"] = 7.0, ["player"] = player, ["c"] = countries, ["prov"] = provinces,
            ["armies"] = new List<object?>(), ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
            ["wars"] = new List<object?>(),
        };
        return new State(g);
    }

    private static JsObject MeijiDecision() =>
        Tables.List("DEC").Cast<JsObject>().First(row => Js.StrictEquals(row.Get("id"), "meiji"));

    [Fact]
    public void MonthLeavesPeacefulFormedCountryUnchanged()
    {
        var country = Country("AAA", "Aland");
        country["formed"] = "AAA";
        var state = Build(new JsObject { ["AAA"] = country }, new JsObject(), 1);
        var before = state.FullText();
        Politics.Month(state);
        Assert.Equal(before, state.FullText());
    }

    [Fact]
    public void MonthSkipsDeadCountries()
    {
        var country = Country("AAA", "Aland");
        country["alive"] = false;
        var state = Build(new JsObject { ["AAA"] = country }, new JsObject(), 1);
        var before = state.FullText();
        Politics.Month(state);
        Assert.Equal(before, state.FullText());
        Assert.False(state.G.ContainsKey("uh"));
    }

    [Fact]
    public void UnifyReturnsForAlreadyFormedCountry()
    {
        var country = Country("SAR", "Sardinia");
        country["formed"] = "ITA";
        var state = Build(new JsObject { ["SAR"] = country }, new JsObject(), 0, "SAR");
        state.G["unif"] = new JsObject { ["ITA"] = "SAR" };
        var before = state.FullText();
        Politics.Unify(state, country);
        Assert.Equal("Sardinia", Js.Str(country.Get("n")));
        Assert.Equal(before, state.FullText());
    }

    [Fact]
    public void UnifyProclaimsItalyAndTransfersSphereProvince()
    {
        var sar = Country("SAR", "Sardinia");
        sar["cap"] = "PIE";
        sar["civ"] = true;
        var tus = Country("TUS", "Tus");
        tus["cap"] = "TUS";
        tus["civ"] = true;
        tus["sphere"] = "SAR";
        var aus = Country("AUS", "Austria");
        aus["cap"] = "LOM";
        aus["civ"] = true;
        var provinces = new JsObject
        {
            ["PIE"] = Province("PIE", "SAR"), ["TUS"] = Province("TUS", "TUS"),
            ["ROM"] = Province("ROM", "SAR"), ["NAP"] = Province("NAP", "SAR"),
            ["LOM"] = Province("LOM", "AUS"),
        };
        var state = Build(new JsObject { ["SAR"] = sar, ["TUS"] = tus, ["AUS"] = aus }, provinces, 0, "SAR");
        state.G["unif"] = new JsObject { ["ITA"] = "SAR" };
        Politics.Unify(state, sar);
        Assert.Equal("Italy", Js.Str(sar.Get("n")));
        Assert.Equal("Italian", Js.Str(sar.Get("adj")));
        Assert.Equal("#2a9d8f", Js.Str(sar.Get("col")));
        Assert.Equal("ITA", Js.Str(sar.Get("formed")));
        Assert.Contains("italian", (List<object?>)sar["acc"]!);
        Assert.Equal(30.0, Js.Num(sar.Get("pres")));
        var tuscany = (JsObject)provinces["TUS"]!;
        Assert.Equal("SAR", Js.Str(tuscany.Get("o")));
        Assert.Equal("SAR", Js.Str(tuscany.Get("ctl")));
        Assert.False(Js.Truthy(tus.Get("alive")));
        var messages = (List<object?>)state.G["msgs"]!;
        Assert.Equal(2, messages.Count);
        Assert.Equal("Unification! Italy is proclaimed.", Js.Str(((JsObject)messages[0]!).Get("txt")));
        Assert.Equal("Tus has ceased to exist.", Js.Str(((JsObject)messages[1]!).Get("txt")));
    }

    [Fact]
    public void ModernisationOrderRejectsBadIdCivilisedAndDuplicate()
    {
        var country = Country("HOM", "Home");
        var state = Build(new JsObject { ["HOM"] = country },
            new JsObject { ["PIE"] = Province("PIE", "HOM") }, 12);
        Assert.Equal("Unknown reform.", Js.Str(Politics.ModernisationOrder(state, country, "zz").Get("why")));
        Assert.Equal("Unknown reform.", Js.Str(Politics.ModernisationOrder(state, country, null).Get("why")));
        country["civ"] = true;
        Assert.Equal("We are already a modern state.",
            Js.Str(Politics.ModernisationOrder(state, country, "d2").Get("why")));
        country["civ"] = false;
        country["modRef"] = new List<object?> { "d2" };
        Assert.Equal("Already enacted.", Js.Str(Politics.ModernisationOrder(state, country, "d2").Get("why")));
    }

    [Fact]
    public void ModernisationOrderRejectsCooldownAndInsufficientPoints()
    {
        var country = Country("HOM", "Home");
        country["modLast"] = 7.0;
        var state = Build(new JsObject { ["HOM"] = country },
            new JsObject { ["PIE"] = Province("PIE", "HOM") }, 12);
        Assert.Equal("One reform every 6 months; next in 1.",
            Js.Str(Politics.ModernisationOrder(state, country, "d2").Get("why")));
        country["modLast"] = 0.0;
        country["rp"] = 100.0;
        Assert.Equal("Needs 250 research points; we hold 100.",
            Js.Str(Politics.ModernisationOrder(state, country, "d2").Get("why")));
    }

    [Fact]
    public void ModernisationOrderSpendsPointsAndAppliesEffects()
    {
        var country = Country("HOM", "Home");
        country["modRef"] = new List<object?> { "d1" };
        country["rp"] = 300.0;
        country["modern"] = 0.0;
        var province = Province("PIE", "HOM");
        var pop = new JsObject { ["t"] = "ARI", ["mil"] = 9.7, ["id"] = new JsObject() };
        province["pops"] = new List<object?> { pop };
        var state = Build(new JsObject { ["HOM"] = country }, new JsObject { ["PIE"] = province }, 12);
        var result = Politics.ModernisationOrder(state, country, "d2");
        Assert.True(Js.Truthy(result.Get("ok")));
        Assert.Equal("Land survey and tax reform.", Js.Str(result.Get("txt")));
        Assert.Equal(50.0, Js.Num(country.Get("rp")));
        Assert.Equal(new object?[] { "d1", "d2" }, ((List<object?>)country["modRef"]!).ToArray());
        Assert.Equal(10.0, Js.Num(country.Get("modern")));
        Assert.Equal(12.0, Js.Num(country.Get("modLast")));
        Assert.Equal(.1, Js.Num(((JsObject)country["gwx"]!).Get("tax")));
        Assert.Equal(10.0, Js.Num(pop.Get("mil")));
        var msg = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["msgs"]!));
        Assert.Equal("Home enacts: Land survey and tax reform (modernisation 10%).", Js.Str(msg.Get("txt")));
    }

    [Fact]
    public void TakeMeijiDecisionRejectsTooEarlyAndCivilisedCountries()
    {
        var decision = MeijiDecision();
        var country = Country("JAP", "Japan");
        var state = Build(new JsObject { ["JAP"] = country }, new JsObject(), 0);
        Assert.False(Politics.TakeMeijiDecision(state, country, decision));
        country["civ"] = true;
        var late = Build(new JsObject { ["JAP"] = country }, new JsObject(), 361);
        Assert.False(Politics.TakeMeijiDecision(late, country, decision));
    }

    [Fact]
    public void TakeMeijiDecisionAppliesReformsAndDecision()
    {
        var country = Country("JAP", "Japan");
        country["pres"] = 20.0;
        country["modern"] = 0.0;
        country["tariff"] = 0.4;
        country["hold"] = 0.0;
        var pop = new JsObject
        {
            ["t"] = "ARI", ["mil"] = 5.0,
            ["id"] = new JsObject { ["REA"] = 0.5, ["LIB"] = 0.2 },
        };
        var province = Province("P", "JAP");
        province["pops"] = new List<object?> { pop };
        var state = Build(new JsObject { ["JAP"] = country }, new JsObject { ["P"] = province }, 361, "JAP");
        Assert.True(Politics.TakeMeijiDecision(state, country, MeijiDecision()));
        Assert.Equal(new object?[] { "d1", "d2", "d3" }, ((List<object?>)country["modRef"]!).ToArray());
        Assert.Equal(30.0, Js.Num(country.Get("modern")));
        Assert.Equal(.1, Js.Num(((JsObject)country["gwx"]!).Get("tax")));
        Assert.Equal(17.0, Js.Num(country.Get("pres")));
        Assert.Equal("const", Js.Str(country.Get("gov")));
        Assert.Equal("CON", Js.Str(country.Get("ideo")));
        Assert.Equal(6.3, Js.Num(pop.Get("mil")));
        var decisions = (JsObject)state.G["decDone"]!;
        Assert.Equal(new object?[] { "meiji" }, ((List<object?>)decisions["JAP"]!).ToArray());
        Assert.Equal(1.0, Js.Num(state.G.Get("popV")));
        var msg = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["msgs"]!));
        Assert.Equal("Japan enacts: The Meiji Restoration.", Js.Str(msg.Get("txt")));
        var log = (List<object?>)state.G["log"]!;
        Assert.Equal("Japan enacts: The Meiji Restoration.", Js.Str(((JsObject)log[0]!).Get("txt")));
    }
}
