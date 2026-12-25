#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class DiplomacyTests
{
    private static JsObject Country(string tag, string name, double pres = 0, bool alive = true, bool civ = false)
    {
        return new JsObject
        {
            ["tag"] = tag, ["n"] = name, ["alive"] = alive, ["civ"] = civ, ["pres"] = pres,
            ["tr"] = 0.0, ["rel"] = new JsObject(), ["war"] = new List<object?>(), ["ally"] = new List<object?>(),
        };
    }

    private static State NewState(params JsObject[] countries)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = 12.0, ["seed"] = 1.0, ["player"] = null,
            ["c"] = nations, ["prov"] = new JsObject(),
            ["armies"] = new List<object?>(), ["msgs"] = new List<object?>(),
        });
    }

    private static JsObject Infantry() => new() { ["k"] = "inf", ["str"] = 10.0, ["org"] = 1.0 };

    [Fact]
    public void PowerScoreSumsPrestigeIndustryAndArmyStrength()
    {
        var country = Country("AAA", "Aland", 7.5);
        var state = NewState(country, Country("BBB", "Bland", 900));
        state.Prov["P1"] = new JsObject
        {
            ["id"] = "P1", ["o"] = "AAA",
            ["factories"] = new List<object?> { new JsObject { ["g"] = "grain", ["lv"] = 1.0 } },
        };
        state.Prov["P2"] = new JsObject
        {
            ["id"] = "P2", ["o"] = "AAA",
            ["factories"] = new List<object?>() { new JsObject { ["g"] = "grain", ["lv"] = 9.0, ["_out"] = 3.0 } },
        };
        state.Prov["P3"] = new JsObject
        {
            ["id"] = "P3", ["o"] = "BBB",
            ["factories"] = new List<object?> { new JsObject { ["g"] = "grain", ["lv"] = 50.0 } },
        };
        state.RebuildPList();
        state.G["armies"] = new List<object?>
        {
            new JsObject { ["o"] = "AAA", ["u"] = new List<object?> { Infantry() } },
            new JsObject { ["o"] = "AAA", ["reb"] = true, ["u"] = new List<object?> { Infantry() } },
            new JsObject { ["o"] = "BBB", ["u"] = new List<object?> { Infantry() } },
        };

        var score = Diplomacy.PowerScore(state, country);

        Assert.Equal(7.5 + 556.0 / 300.0 + 10.0, score, 9);
        var rounded = Assert.IsType<JsObject>(country["score"]);
        Assert.Equal(new[] { "pres", "ind", "mil" }, rounded.Keys.ToArray());
        Assert.Equal(8.0, Js.Num(rounded.Get("pres")));
        Assert.Equal(2.0, Js.Num(rounded.Get("ind")));
        Assert.Equal(10.0, Js.Num(rounded.Get("mil")));
    }

    [Fact]
    public void RankPowersSortsLivingNationsAndSplitsGreatAndSecondaryPowers()
    {
        var countries = new List<JsObject>();
        for (var i = 1; i <= 10; i++)
            countries.Add(Country($"T{i:00}", $"Land {i}", 100 + i - 1, civ: i != 5));
        countries.Add(Country("T99", "Dead", 999, alive: false, civ: true));
        var state = NewState(countries.ToArray());

        Diplomacy.RankPowers(state);

        Assert.Equal(new[] { "T10", "T09", "T08", "T07", "T06", "T05", "T04", "T03", "T02", "T01" },
            ((List<object?>)state.G["rank"]!).Cast<string>().ToArray());
        Assert.Equal(new[] { "T10", "T09", "T08", "T07", "T06", "T04", "T03", "T02" },
            ((List<object?>)state.G["gp"]!).Cast<string>().ToArray());
        Assert.Equal(new[] { "T01" }, ((List<object?>)state.G["sec"]!).Cast<string>().ToArray());
        Assert.True(Diplomacy.IsGreatPower(state, "T10"));
        Assert.False(Diplomacy.IsGreatPower(state, "T05"));
        Assert.False(Diplomacy.IsGreatPower(state, "T01"));
        Assert.False(Diplomacy.IsGreatPower(NewState(), "AAA"));
        var top = Assert.IsType<JsObject>(countries[9]["score"]);
        Assert.Equal(109.0, Js.Num(top.Get("pres")));
        Assert.Equal(0.0, Js.Num(top.Get("ind")));
        Assert.Equal(0.0, Js.Num(top.Get("mil")));
    }

    [Fact]
    public void ImproveAskReportsRefusalReasonsAndPreviewText()
    {
        var country = Country("AAA", "Aland");
        var partner = Country("BBB", "Bland");
        var state = NewState(country, partner);
        country["tr"] = 2500.0;
        var rel = (JsObject)country["rel"]!;
        rel["BBB"] = 45.6;
        var preview = Diplomacy.ImproveAsk(state, country, "BBB");
        Assert.True(Js.Truthy(preview.Get("ok")));
        Assert.Equal(new[] { "ok", "why" }, preview.Keys.ToArray());
        Assert.Equal("Would accept: relations 46 to 61 (costs 1000).", Js.Str(preview.Get("why")));

        rel["BBB"] = 190.4;
        Assert.Equal("Relations are as good as they get.", Js.Str(Diplomacy.ImproveAsk(state, country, "BBB").Get("why")));

        rel["BBB"] = 50.0;
        ((List<object?>)country["war"]!).Add("war-1");
        ((List<object?>)partner["war"]!).Add("war-1");
        Assert.Equal("We are at war with them.", Js.Str(Diplomacy.ImproveAsk(state, country, "BBB").Get("why")));

        country["tr"] = 999.0;
        var poor = Diplomacy.ImproveAsk(state, country, "BBB");
        Assert.False(Js.Truthy(poor.Get("ok")));
        Assert.Equal("We cannot spare 1000 for gifts and embassies.", Js.Str(poor.Get("why")));
        Assert.Equal("We cannot spare 1000 for gifts and embassies.", Js.Str(Diplomacy.Improve(state, country, "BBB").Get("why")));
        Assert.Equal(999.0, Js.Num(country.Get("tr")));
    }

    [Fact]
    public void ImproveSpendsTreasuryAndRaisesRelationsBothWays()
    {
        var country = Country("AAA", "Aland");
        var partner = Country("BBB", "Bland");
        var state = NewState(country, partner);
        country["tr"] = 2500.0;
        ((JsObject)country["rel"]!)["BBB"] = 40.0;
        ((JsObject)partner["rel"]!)["AAA"] = 30.0;

        var answer = Diplomacy.Improve(state, country, "BBB");

        Assert.True(Js.Truthy(answer.Get("ok")));
        Assert.Equal("Relations with Bland improve.", Js.Str(answer.Get("txt")));
        Assert.Equal(new[] { "ok", "txt" }, answer.Keys.ToArray());
        Assert.Equal(1500.0, Js.Num(country.Get("tr")));
        Assert.Equal(55.0, Js.Num(((JsObject)country["rel"]!).Get("BBB")));
        Assert.Equal(45.0, Js.Num(((JsObject)partner["rel"]!).Get("AAA")));

        ((JsObject)country["rel"]!)["BBB"] = 189.0;
        ((JsObject)partner["rel"]!)["AAA"] = 100.0;
        state.G["t"] = 15.0;
        Diplomacy.Improve(state, country, "BBB");
        Assert.Equal(200.0, Js.Num(((JsObject)country["rel"]!).Get("BBB")));
        Assert.Equal(115.0, Js.Num(((JsObject)partner["rel"]!).Get("AAA")));
        Assert.Equal(500.0, Js.Num(country.Get("tr")));
    }

    [Fact]
    public void ASecondGiftWaitsAndGreatPowersCostMore()
    {
        var country = Country("AAA", "Aland");
        var state = NewState(country, Country("BBB", "Bland"), Country("CCC", "Cland"));
        country["tr"] = 9000.0;
        state.G["gp"] = new List<object?> { "BBB" };
        state.G["sec"] = new List<object?> { "CCC" };
        Assert.Equal(3000.0, Diplomacy.GiftCost(state, "BBB"));
        Assert.Equal(2000.0, Diplomacy.GiftCost(state, "CCC"));
        Assert.True(Js.Truthy(Diplomacy.Improve(state, country, "BBB").Get("ok")));
        state.G["t"] = 14.0;
        Assert.Equal("Our last gift is still fresh. They will take another in 1 month.",
            Js.Str(Diplomacy.Improve(state, country, "BBB").Get("why")));
        Assert.True(Js.Truthy(Diplomacy.ImproveAsk(state, country, "CCC").Get("ok")));
        state.G["t"] = 15.0;
        Assert.True(Js.Truthy(Diplomacy.Improve(state, country, "BBB").Get("ok")));
        Assert.Equal(3000.0, Js.Num(country.Get("tr")));
    }

    [Fact]
    public void NobodyAlliesWithAFriendOfTheirRivalOrAHatedConqueror()
    {
        var country = Country("AAA", "Aland");
        var partner = Country("BBB", "Bland");
        var state = NewState(country, partner, Country("CCC", "Cland"));
        ((JsObject)partner["rel"]!)["AAA"] = 80.0;
        ((JsObject)partner["rel"]!)["CCC"] = -50.0;
        ((List<object?>)country["ally"]!).Add("CCC");
        Assert.Equal("Would refuse: we are allied to their rival, Cland.",
            Js.Str(Diplomacy.AllianceAsk(state, country, "BBB").Get("why")));
        ((List<object?>)country["ally"]!).Clear();
        country["infamy"] = 26.0;
        Assert.True(Js.Truthy(Diplomacy.AllianceAsk(state, country, "BBB").Get("ok")));
        state.G["gp"] = new List<object?> { "BBB" };
        Assert.Equal("Would refuse: our conquests are too hated (infamy above 25).",
            Js.Str(Diplomacy.AllianceAsk(state, country, "BBB").Get("why")));
    }

    [Fact]
    public void AllianceAskChecksExistingAlliesWarStandingAndAllianceLimits()
    {
        var country = Country("AAA", "Aland");
        var partner = Country("BBB", "Bland");
        var state = NewState(country, partner);
        ((JsObject)partner["rel"]!)["AAA"] = 59.4;
        Assert.Equal("Would refuse: they rate us at 59 and want 60 for an alliance.",
            Js.Str(Diplomacy.AllianceAsk(state, country, "BBB").Get("why")));

        ((JsObject)partner["rel"]!)["AAA"] = 60.0;
        var open = Diplomacy.AllianceAsk(state, country, "BBB");
        Assert.True(Js.Truthy(open.Get("ok")));
        Assert.Equal("Would accept: they rate us at 60. Allies join each other's wars most of the time.",
            Js.Str(open.Get("why")));

        ((List<object?>)country["war"]!).Add("war-1");
        ((List<object?>)partner["war"]!).Add("war-1");
        Assert.Equal("We are at war with them.", Js.Str(Diplomacy.AllianceAsk(state, country, "BBB").Get("why")));
        ((List<object?>)country["war"]!).Clear();
        ((List<object?>)partner["war"]!).Clear();

        ((List<object?>)partner["ally"]!).AddRange(new object?[] { "X1", "X2", "X3" });
        Assert.Equal("Would refuse: they already have 3 allies.",
            Js.Str(Diplomacy.AllianceAsk(state, country, "BBB").Get("why")));
        ((List<object?>)partner["ally"]!).Clear();

        ((List<object?>)country["ally"]!).AddRange(new object?[] { "Y1", "Y2", "Y3" });
        Assert.Equal("We already have 3 allies.", Js.Str(Diplomacy.AllianceAsk(state, country, "BBB").Get("why")));
        ((List<object?>)country["ally"]!).Add("BBB");
        Assert.Equal("Already allied.", Js.Str(Diplomacy.AllianceAsk(state, country, "BBB").Get("why")));
    }

    [Fact]
    public void AllianceAskListsSharedRivalsIncludingRebels()
    {
        var country = Country("AAA", "Aland");
        var partner = Country("BBB", "Bland");
        var state = NewState(country, partner, Country("CCC", "Cland"), Country("DDD", "Dland"),
            Country(War.Ids.Reb, "Rebels"), Country("EEE", "Eland"));
        ((JsObject)partner["rel"]!)["AAA"] = 60.0;
        var countryRel = (JsObject)country["rel"]!;
        var partnerRel = (JsObject)partner["rel"]!;
        countryRel["CCC"] = -31.0; partnerRel["CCC"] = -31.0;
        countryRel["DDD"] = -40.0; partnerRel["DDD"] = -40.0;
        countryRel[War.Ids.Reb] = -50.0; partnerRel[War.Ids.Reb] = -50.0;
        countryRel["EEE"] = -60.0; partnerRel["EEE"] = -60.0;

        var answer = Diplomacy.AllianceAsk(state, country, "BBB");

        Assert.True(Js.Truthy(answer.Get("ok")));
        Assert.Equal("Would accept: they rate us at 60. Shared rivals: Cland, Dland, the rebels. " +
            "Allies join each other's wars most of the time.", Js.Str(answer.Get("why")));
    }

    [Fact]
    public void AllyAddsBothAlliesAnnouncesAndReturnsPreviewRefusals()
    {
        var country = Country("AAA", "Aland");
        var partner = Country("BBB", "Bland");
        var state = NewState(country, partner);
        ((JsObject)partner["rel"]!)["AAA"] = 10.0;
        var refused = Diplomacy.Ally(state, country, "BBB");
        Assert.False(Js.Truthy(refused.Get("ok")));
        Assert.Equal("Would refuse: they rate us at 10 and want 60 for an alliance.", Js.Str(refused.Get("why")));
        Assert.Empty((List<object?>)country["ally"]!);
        Assert.Empty((List<object?>)state.G["msgs"]!);

        ((JsObject)partner["rel"]!)["AAA"] = 60.0;
        var answer = Diplomacy.Ally(state, country, "BBB");

        Assert.True(Js.Truthy(answer.Get("ok")));
        Assert.Equal("An alliance with Bland.", Js.Str(answer.Get("txt")));
        Assert.Equal(new[] { "BBB" }, ((List<object?>)country["ally"]!).Cast<string>().ToArray());
        Assert.Equal(new[] { "AAA" }, ((List<object?>)partner["ally"]!).Cast<string>().ToArray());
        var msg = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["msgs"]!));
        Assert.Equal(12.0, Js.Num(msg.Get("t")));
        Assert.Equal("diplomacy", Js.Str(msg.Get("cat")));
        Assert.Equal("Aland and Bland sign an alliance.", Js.Str(msg.Get("txt")));
    }

    [Fact]
    public void EndAllianceRemovesBothSidesLowersRelationsAndAnnounces()
    {
        var country = Country("AAA", "Aland");
        var partner = Country("BBB", "Bland");
        var state = NewState(country, partner);
        ((List<object?>)country["ally"]!).AddRange(new object?[] { "CCC", "BBB" });
        ((List<object?>)partner["ally"]!).AddRange(new object?[] { "AAA", "DDD" });
        ((JsObject)country["rel"]!)["BBB"] = 20.0;
        ((JsObject)partner["rel"]!)["AAA"] = 5.0;

        var answer = Diplomacy.EndAlliance(state, country, "BBB");

        Assert.True(Js.Truthy(answer.Get("ok")));
        Assert.Equal("The alliance is over.", Js.Str(answer.Get("txt")));
        Assert.Equal(new[] { "ok", "txt" }, answer.Keys.ToArray());
        Assert.Equal(new[] { "CCC" }, ((List<object?>)country["ally"]!).Cast<string>().ToArray());
        Assert.Equal(new[] { "DDD" }, ((List<object?>)partner["ally"]!).Cast<string>().ToArray());
        Assert.Equal(-5.0, Js.Num(((JsObject)country["rel"]!).Get("BBB")));
        Assert.Equal(-20.0, Js.Num(((JsObject)partner["rel"]!).Get("AAA")));
        var msg = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["msgs"]!));
        Assert.Equal(12.0, Js.Num(msg.Get("t")));
        Assert.Equal("diplomacy", Js.Str(msg.Get("cat")));
        Assert.Equal("Aland ends its alliance with Bland.", Js.Str(msg.Get("txt")));
    }
}
