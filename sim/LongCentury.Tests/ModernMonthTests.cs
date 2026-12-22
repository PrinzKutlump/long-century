#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B532: pin the current behaviour of ModernMonth (modMonth, src/modern.js 56-62).</summary>
public sealed class ModernMonthTests
{
    private static JsObject Country(string tag, bool alive = true, bool ai = true, bool civ = false,
        double modern = 20, double rp = 10000, double? modLast = null)
    {
        var country = new JsObject
        {
            ["tag"] = tag, ["n"] = tag, ["alive"] = alive, ["ai"] = ai, ["civ"] = civ,
            ["modern"] = modern, ["rp"] = rp, ["modRef"] = new List<object?>(),
            ["reforms"] = new JsObject(), ["tech"] = new JsObject(), ["gwx"] = new JsObject(),
            ["stat"] = new JsObject { ["inc"] = 10.0, ["lit"] = 0.1, ["pop"] = 100.0, ["N"] = new JsObject() },
            ["pres"] = 10.0, ["tr"] = 100.0, ["cap"] = "CAP",
        };
        if (modLast is not null) country["modLast"] = modLast.Value;
        return country;
    }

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

    [Fact]
    public void CanEnactChecksIdCivilisationEnactedGapAndResearchPoints()
    {
        var s = MakeState(100, Country("owner-a"));
        var country = Helpers.C(s, "owner-a")!;
        Assert.False(ModernMonth.CanEnact(s, country, "unknown"));
        country["civ"] = true;
        Assert.False(ModernMonth.CanEnact(s, country, "a1"));
        country["civ"] = false;
        ((List<object?>)country["modRef"]!).Add("a1");
        Assert.False(ModernMonth.CanEnact(s, country, "a1"));
        ((List<object?>)country["modRef"]!).Clear();
        country["modLast"] = 95.0;
        Assert.False(ModernMonth.CanEnact(s, country, "a1"));
        country["modLast"] = 94.0;
        country["rp"] = 149.0;
        Assert.False(ModernMonth.CanEnact(s, country, "a1"));
        country["rp"] = 150.0;
        Assert.True(ModernMonth.CanEnact(s, country, "a1"));
        Assert.Equal(150.0, Js.Num(country.Get("rp")));
    }

    [Fact]
    public void RunSkipsIneligibleNationsWithoutTouchingTheRandomStream()
    {
        var dead = NationTags.Of("Qing China");
        var civil = NationTags.Of("United Kingdom");
        var human = NationTags.Of("France");
        var recent = NationTags.Of("Russia");
        var s = MakeState(200,
            Country(dead, alive: false),
            Country(civil, civ: true),
            Country(human, ai: false),
            Country(recent, modLast: 195));
        ModernMonth.Run(s);
        Assert.Equal(7.0, Js.Num(s.G.Get("seed")));
        foreach (var tag in new[] { dead, civil, human, recent })
        {
            var country = Helpers.C(s, tag)!;
            Assert.Empty((List<object?>)country["modRef"]!);
            Assert.Equal(10000.0, Js.Num(country.Get("rp")));
            Assert.Equal(20.0, Js.Num(country.Get("modern")));
        }
        Assert.True(Js.Truthy(Helpers.C(s, civil)!.Get("civ")));
        Assert.False(Js.Truthy(Helpers.C(s, dead)!.Get("civ")));
        Assert.False(Js.Truthy(Helpers.C(s, human)!.Get("civ")));
        Assert.False(Js.Truthy(Helpers.C(s, recent)!.Get("civ")));
        Assert.Equal(195.0, Js.Num(Helpers.C(s, recent)!.Get("modLast")));
        Assert.Empty((List<object?>)s.G["msgs"]!);
        Assert.Empty((List<object?>)s.G["log"]!);
    }

    [Fact]
    public void RunEnactsFirstAffordableReformForAiWhenRollPasses()
    {
        var tag = NationTags.Of("Qing China");
        var s = MakeState(961, Country(tag, modern: 20, rp: 10000));
        var country = Helpers.C(s, tag)!;
        ModernMonth.Run(s);
        var modRef = (List<object?>)country["modRef"]!;
        Assert.Equal("a1", Assert.Single(modRef));
        Assert.Equal(961.0, Js.Num(country.Get("modLast")));
        Assert.Equal(9850.0, Js.Num(country.Get("rp")));
        Assert.Equal(30.0, Js.Num(country.Get("modern")));
        Assert.Empty((List<object?>)s.G["msgs"]!);
        var log = (List<object?>)s.G["log"]!;
        var entry = Assert.IsType<JsObject>(Assert.Single(log));
        Assert.Contains("enacts:", Js.Str(entry.Get("txt")));
        Assert.Equal(7.0, Js.Num(s.G.Get("seed")));
    }

    [Fact]
    public void RunStaysIdleWhenTheRollFailsOrNoReformIsAffordable()
    {
        var tag = NationTags.Of("Qing China");
        var badRoll = MakeState(0, Country(tag, modern: 20, rp: 10000));
        ModernMonth.Run(badRoll);
        var badCountry = Helpers.C(badRoll, tag)!;
        Assert.Empty((List<object?>)badCountry["modRef"]!);
        Assert.Equal(10000.0, Js.Num(badCountry.Get("rp")));
        Assert.False(Js.Truthy(badCountry.Get("modLast")));

        var poor = MakeState(961, Country(tag, modern: 20, rp: 0));
        ModernMonth.Run(poor);
        var poorCountry = Helpers.C(poor, tag)!;
        Assert.Empty((List<object?>)poorCountry["modRef"]!);
        Assert.Equal(0.0, Js.Num(poorCountry.Get("rp")));
        Assert.False(Js.Truthy(poorCountry.Get("modLast")));
        Assert.Empty((List<object?>)poor.G["log"]!);
    }
}
