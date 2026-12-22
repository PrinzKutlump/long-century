#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B535: pin the current behaviour of Regional (helpers, choices and dispatch registrations).</summary>
public sealed class RegionalTests
{
    private static State MakeState() => new(new JsObject
    {
        ["t"] = 10.0, ["seed"] = 7.0, ["player"] = null, ["price"] = new JsObject(),
        ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
        ["armies"] = new List<object?>(), ["wars"] = new List<object?>(),
        ["ev"] = new JsObject(), ["gp"] = new List<object?>(), ["c"] = new JsObject(), ["prov"] = new JsObject(),
    });

    private static List<object?> Msgs(State state) => (List<object?>)state.G["msgs"]!;

    private static string Message(State state, int index) =>
        Js.Str(((JsObject)Msgs(state)[index]!).Get("txt"));

    [Fact]
    public void HasIndiaConcessionChecksTheIndiaTalksSignatoryTag()
    {
        var uk = NationTags.Of("United Kingdom");
        var fra = NationTags.Of("France");
        Assert.True(Regional.HasIndiaConcession(new JsObject { ["tag"] = uk }));
        Assert.False(Regional.HasIndiaConcession(new JsObject { ["tag"] = fra }));
        Assert.False(Regional.HasIndiaConcession(new JsObject()));
    }

    [Fact]
    public void GovernedIndiaReturnsOwnedControlledDelhiAndBombayInFixedOrder()
    {
        var uk = NationTags.Of("United Kingdom");
        var fra = NationTags.Of("France");
        var s = MakeState();
        s.Prov["BOM"] = new JsObject { ["id"] = "BOM", ["o"] = uk, ["ctl"] = uk };
        s.Prov["DEL"] = new JsObject { ["id"] = "DEL", ["o"] = uk, ["ctl"] = uk };
        s.Prov["OTH"] = new JsObject { ["id"] = "OTH", ["o"] = uk, ["ctl"] = uk };
        s.RebuildPList();
        var country = new JsObject { ["tag"] = uk };
        var governed = Regional.GovernedIndia(s, country);
        Assert.Equal(2, governed.Count);
        Assert.Equal("DEL", Js.Str(governed[0].Get("id")));
        Assert.Equal("BOM", Js.Str(governed[1].Get("id")));
        ((JsObject)s.Prov["BOM"]!)["ctl"] = fra;
        Assert.Equal("DEL", Js.Str(Assert.Single(Regional.GovernedIndia(s, country)).Get("id")));
        ((JsObject)s.Prov["DEL"]!)["o"] = fra;
        Assert.Empty(Regional.GovernedIndia(s, country));
    }

    [Fact]
    public void OrderBuildingRefusesDuplicateProvinceAndKindInQueue()
    {
        var s = MakeState();
        var country = new JsObject
        {
            ["bq"] = new List<object?> { new JsObject { ["p"] = "P1", ["b"] = "school" } },
        };
        var province = new JsObject { ["id"] = "P1" };
        var calls = 0;
        var result = Regional.OrderBuilding(s, country, province, "school",
            (_, _, _) => { calls++; return new JsObject(); },
            (_, _, _) => { calls++; return new JsObject(); });
        Assert.False(Js.Truthy(result.Get("ok")));
        Assert.Equal("Already in the queue.", Js.Str(result.Get("txt")));
        Assert.Equal(0, calls);
        var msg = Assert.Single(Msgs(s));
        Assert.Equal("economy", Js.Str(((JsObject)msg!).Get("cat")));
        Assert.Equal("Already in the queue.", Message(s, 0));
    }

    [Fact]
    public void OrderBuildingStartsQueuesAndLogsOutcome()
    {
        var s = MakeState();
        var country = new JsObject();
        var province = new JsObject { ["id"] = "P1" };
        var started = new JsObject { ["ok"] = true, ["txt"] = "Started." };
        var starts = 0;
        var first = Regional.OrderBuilding(s, country, province, "school",
            (_, _, _) => { starts++; return started; },
            (_, _, _) => new JsObject { ["txt"] = "unexpected" });
        Assert.Same(started, first);
        Assert.Equal(1, starts);
        Assert.Equal("Started.", Message(s, 0));

        var full = new JsObject { ["full"] = true };
        var queued = new JsObject { ["ok"] = true, ["txt"] = "Queued." };
        JsObject? queueCountry = null;
        string? queueProvince = null;
        string? queueKind = null;
        var second = Regional.OrderBuilding(s, country, province, "school",
            (_, _, _) => full,
            (c, p, k) =>
            {
                queueCountry = c;
                queueProvince = p;
                queueKind = k;
                return queued;
            });
        Assert.Same(queued, second);
        Assert.Same(country, queueCountry);
        Assert.Equal("P1", queueProvince);
        Assert.Equal("school", queueKind);
        Assert.Equal("Queued.", Message(s, 0));

        var failed = new JsObject { ["ok"] = false, ["why"] = "Blocked." };
        var third = Regional.OrderBuilding(s, country, province, "school",
            (_, _, _) => failed,
            (_, _, _) => new JsObject { ["txt"] = "unexpected" });
        Assert.Same(failed, third);
        Assert.Equal("Blocked.", Message(s, 0));
        Assert.Equal(3, Msgs(s).Count);
    }

    [Fact]
    public void RememberChoiceCreatesAndUpdatesRegionalChoices()
    {
        var s = MakeState();
        Regional.RememberChoice(s, "a", "one");
        var choices = Assert.IsType<JsObject>(s.G.Get("regionalChoices"));
        Assert.Equal("one", Js.Str(choices.Get("a")));
        Regional.RememberChoice(s, "a", "two");
        Assert.Equal("two", Js.Str(choices.Get("a")));
        Assert.Single(choices);
        Regional.RememberChoice(s, "b", "three");
        Assert.Equal("two", Js.Str(choices.Get("a")));
        Assert.Equal("three", Js.Str(choices.Get("b")));
        Assert.Equal(2, choices.Count);
        Assert.Same(choices, s.G.Get("regionalChoices"));
    }

    [Fact]
    public void ModuleInitializersRegisterRegionalDispatchHandlers()
    {
        foreach (var id in new[]
                 {
                     "companyLahore", "bombayRailway", "india1858", "india1858Rail", "punjabTrade",
                     "punjab1849", "punjab1849Independent", "wichale", "wichaleDenounced", "wichaleUnsigned",
                     "brazilTransition", "bowring1855", "siam1856", "siam1893", "siam1896", "pacific1879",
                     "pacific1883", "persianBudget", "persianPetition", "koreanNeutrality", "koreanMovement",
                     "pacific1883Claims", "ethiopianMissions", "saltProtests", "indiaTalks", "chileDepression",
                 })
        {
            Assert.True(Events.Handlers.ContainsKey(id), "missing handler " + id);
            Assert.True(Events.EventChoiceBuilders.ContainsKey(id), "missing builder " + id);
        }
        Assert.True(History.AdviceById.ContainsKey("wichale"));
    }

    [Fact]
    public void WichaleAdviceChecksSardiniaRelationsAndReserve()
    {
        var sardinia = NationTags.Of("Sardinia-Piedmont");
        var country = new JsObject
        {
            ["rel"] = new JsObject(),
            ["tr"] = 1500.0,
            ["stat"] = new JsObject { ["inc"] = 1000.0 },
        };
        ((JsObject)country["rel"]!)[sardinia] = 10.0;
        var advice = History.AdviceById["wichale"](MakeState(), country);
        Assert.Equal(0, advice.Option);
        Assert.Equal("Italy is a valued partner and the treasury has a reserve.", advice.Reason);

        ((JsObject)country["rel"]!)[sardinia] = 9.99;
        advice = History.AdviceById["wichale"](MakeState(), country);
        Assert.Equal(1, advice.Option);
        Assert.Equal("The cabinet values freedom of action more than closer ties on these terms.",
            advice.Reason);

        ((JsObject)country["rel"]!)[sardinia] = 10.0;
        country["tr"] = 999.0;
        advice = History.AdviceById["wichale"](MakeState(), country);
        Assert.Equal(1, advice.Option);
    }
}
