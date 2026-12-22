#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B536: pin the current behaviour of Research (points, cost, availability, orders, picking and month).</summary>
public sealed class ResearchTests
{
    private static JsObject Country(string tag, double rp = 1000, bool civ = true, bool ai = false,
        JsObject? tech = null) => new()
    {
        ["tag"] = tag, ["n"] = tag, ["alive"] = true, ["ai"] = ai, ["civ"] = civ,
        ["rp"] = rp, ["resQ"] = new List<object?>(), ["res"] = null,
        ["stat"] = new JsObject
        {
            ["pop"] = 10000.0, ["lit"] = .5, ["inc"] = 100.0, ["N"] = new JsObject(),
        },
        ["reforms"] = new JsObject(), ["tech"] = tech ?? new JsObject(), ["gwx"] = new JsObject(),
        ["_bx"] = new JsObject { ["rp"] = 0.0 }, ["units"] = new List<object?>(),
        ["lit"] = .5, ["modern"] = 20.0,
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

    private static void AddProvince(State state, JsObject province)
    {
        state.Prov[Js.Str(province.Get("id"))] = province;
        state.RebuildPList();
    }

    private static JsObject Tech(string id) =>
        Tables.List("TECHS").Cast<JsObject>().First(row => Js.Str(row.Get("id")) == id);

    private static JsObject Command(string tech, string? op = null, object? direction = null)
    {
        var command = new JsObject { ["tech"] = tech };
        if (op is not null) command["op"] = op;
        if (direction is not null) command["direction"] = direction;
        return command;
    }

    private static List<object?> Msgs(State state) => (List<object?>)state.G["msgs"]!;

    [Fact]
    public void PointsCombinesPopLiteracyClergyResearchBuildingsAndReforms()
    {
        var tag = NationDataIds.Gbr;
        var country = Country(tag);
        ((JsObject)country["stat"]!)["N"] = new JsObject { ["CLE"] = 200.0 };
        country["gwx"] = new JsObject { ["research"] = .1 };
        country["_bx"] = new JsObject { ["rp"] = 5.0 };
        country["reforms"] = new JsObject { ["press"] = 0.0 };
        var s = MakeState(0, country);
        AddProvince(s, new JsObject
        {
            ["id"] = "P1", ["o"] = tag, ["uni"] = 2.0, ["bx"] = new JsObject { ["school"] = 1.0 },
            ["factories"] = new List<object?>
            {
                new JsObject { ["lv"] = 2.0 }, new JsObject { ["lv"] = 1.0 },
            },
        });
        var basePoints = 3 + 6 * .5 + 4 * 1 * .5 + JsMath.Log10(1 + 10000 / 1000.0) * 8 +
            1.6 * Math.Sqrt(3) + 2 * 3 + 1 * 1 * .5 + 5;
        Assert.Equal(basePoints * 1.1, Research.Points(s, country), 12);

        country["civ"] = false;
        country["modern"] = 50.0;
        ((JsObject)country["reforms"]!)["press"] = 2.0;
        Assert.Equal(basePoints * (.5 + .5 * 50 / 100) * 1.1 * 1.08, Research.Points(s, country), 12);
    }

    [Fact]
    public void CostRoundsBaseCostForAheadYearsAndCivilisationStatus()
    {
        var country = Country(NationDataIds.Gbr, civ: true);
        var tech = new JsObject { ["y"] = 1846.0, ["c"] = 100.0 };
        var s = MakeState(0, country);
        Assert.Equal(350.0, Research.Cost(s, country, tech));
        s.G["t"] = 168.0;
        Assert.Equal(100.0, Research.Cost(s, country, tech));
        country["civ"] = false;
        country["modern"] = 20.0;
        Assert.Equal(124.0, Research.Cost(s, country, tech));
    }

    [Fact]
    public void AvailableReadyAndChainCheckYearsOwnershipAndPrerequisites()
    {
        var tag = NationDataIds.Gbr;
        var country = Country(tag, tech: new JsObject { ["mil_drill"] = 1.0 });
        var s = MakeState(108, country);
        Assert.True(Research.Available(s, country, Tech("percussion")));
        Assert.False(Research.Available(s, country, Tech("mil_drill")));
        Assert.False(Research.Available(s, country, Tech("staff")));
        Assert.True(Research.Ready(s, country, "percussion", Array.Empty<string>()));
        Assert.False(Research.Ready(s, country, "mil_drill", Array.Empty<string>()));
        Assert.False(Research.Ready(s, country, "unknown", Array.Empty<string>()));
        ((JsObject)country["tech"]!).Remove("mil_drill");
        Assert.False(Research.Ready(s, country, "percussion", Array.Empty<string>()));
        Assert.True(Research.Ready(s, country, "percussion", new[] { "mil_drill" }));
        Assert.False(Research.Ready(s, country, "percussion", new[] { "percussion" }));
        Assert.True(Research.ChainOk(s, country, null, new[] { "mil_drill", "percussion" }));
        Assert.False(Research.ChainOk(s, country, null, new[] { "percussion", "mil_drill" }));
        Assert.True(Research.ChainOk(s, country, "mil_drill", new[] { "percussion" }));
    }

    [Fact]
    public void OrderStartsQueuesMovesRemovesAndRefusesInvalidOrders()
    {
        var tag = NationDataIds.Gbr;
        var country = Country(tag, tech: new JsObject { ["mil_drill"] = 1.0 });
        var s = MakeState(108, country);
        Assert.Equal("Unknown study.", Js.Str(Research.Order(s, country, Command("missing"), false).Get("why")));
        Assert.Equal("That study is already complete.",
            Js.Str(Research.Order(s, country, Command("mil_drill"), true).Get("why")));
        Assert.Equal("That study cannot be started yet.",
            Js.Str(Research.Order(s, country, Command("steamer"), true).Get("why")));

        var started = Research.Order(s, country, Command("percussion"), true);
        Assert.True(Js.Truthy(started.Get("ok")));
        Assert.Equal("The scholars begin Percussion caps.", Js.Str(started.Get("txt")));
        Assert.Equal("percussion", Js.Str(country.Get("res")));
        Assert.Equal("The scholars are already working on that.",
            Js.Str(Research.Order(s, country, Command("percussion"), true).Get("why")));
        Assert.Equal("That study is already under way or queued.",
            Js.Str(Research.Order(s, country, Command("percussion", "add"), false).Get("why")));

        var added = Research.Order(s, country, Command("clipper", "add"), false);
        Assert.Equal("Clipper design is queued.", Js.Str(added.Get("txt")));
        Assert.Equal("clipper", Js.Str(((List<object?>)country["resQ"]!)[0]));
        Assert.Equal("That study is already under way or queued.",
            Js.Str(Research.Order(s, country, Command("clipper", "add"), false).Get("why")));

        var queue = (List<object?>)country["resQ"]!;
        queue.Clear();
        queue.AddRange(new object?[] { "clipper", "army_mass" });
        Assert.Equal("It cannot move farther.",
            Js.Str(Research.Order(s, country, Command("clipper", "move", -1.0), false).Get("why")));
        var moved = Research.Order(s, country, Command("clipper", "move", 1.0), false);
        Assert.Equal("Queue updated.", Js.Str(moved.Get("txt")));
        queue = (List<object?>)country["resQ"]!;
        Assert.Equal(new object?[] { "army_mass", "clipper" }, queue);
        var removed = Research.Order(s, country, Command("army_mass", "remove"), false);
        Assert.Equal("Removed from the queue.", Js.Str(removed.Get("txt")));
        queue = (List<object?>)country["resQ"]!;
        Assert.Equal(new object?[] { "clipper" }, queue);
        Assert.Equal("That study is not in the queue.",
            Js.Str(Research.Order(s, country, Command("army_mass", "remove"), false).Get("why")));
        Assert.Equal("Unknown research order.",
            Js.Str(Research.Order(s, country, Command("clipper", "bogus"), false).Get("why")));

        queue.Clear();
        queue.AddRange(new object?[] { "clipper", "army_mass", "clipper", "clipper", "clipper" });
        Assert.Equal("Queue full (5).",
            Js.Str(Research.Order(s, country, Command("percussion", "add"), false).Get("why")));

        country["res"] = null;
        queue.Clear();
        queue.AddRange(new object?[] { "clipper", "percussion", "army_mass" });
        var restarted = Research.Order(s, country, Command("percussion"), true);
        Assert.True(Js.Truthy(restarted.Get("ok")));
        Assert.Equal("percussion", Js.Str(country.Get("res")));
        queue = (List<object?>)country["resQ"]!;
        Assert.Equal(new object?[] { "clipper", "army_mass" }, queue);
    }

    [Fact]
    public void PickChoosesCheapestWeightedReadyStudyAndHonoursBias()
    {
        var tag = NationDataIds.Gbr;
        var country = Country(tag);
        var s = MakeState(108, country);
        Assert.Equal("water", Research.Pick(s, country));
        country["aiResearchBias"] = new JsObject { ["army"] = 10.0 };
        Assert.Equal("mil_drill", Research.Pick(s, country));
        country["aiResearchBias"] = new JsObject { ["navy"] = 10.0 };
        Assert.Equal("clipper", Research.Pick(s, country));
    }

    [Fact]
    public void MonthAddsPointsStartsCompletesUnitsAndDropsInvalidQueue()
    {
        var tag = NationDataIds.Gbr;
        var country = Country(tag, rp: 1000);
        ((List<object?>)country["resQ"]!).Add("mil_drill");
        var s = MakeState(108, country);
        s.G["player"] = tag;
        var points = Research.Points(s, country);
        Research.Month(s);
        Assert.Equal(points, Js.Num(((JsObject)country["stat"]!).Get("rp")));
        Assert.Equal(1000 + points - 400, Js.Num(country.Get("rp")));
        Assert.Equal(108.0, Js.Num(((JsObject)country["tech"]!).Get("mil_drill")));
        Assert.False(Js.Truthy(country.Get("res")));
        Assert.Empty((List<object?>)country["resQ"]!);
        var completion = Assert.Single(Msgs(s));
        Assert.Equal("Our scholars master Post-Napoleonic drill.", Js.Str(((JsObject)completion!).Get("txt")));

        var dropTag = NationDataIds.Gbr;
        var dropCountry = Country(dropTag, rp: 0);
        ((List<object?>)dropCountry["resQ"]!).Add("percussion");
        var drop = MakeState(108, dropCountry);
        drop.G["player"] = dropTag;
        Research.Month(drop);
        Assert.Equal(0, ((JsObject)dropCountry["tech"]!).Count);
        Assert.False(Js.Truthy(dropCountry.Get("res")));
        Assert.Contains("Percussion caps can no longer be started and is dropped from the queue.",
            Js.Str(((JsObject)Assert.Single(Msgs(drop))!).Get("txt")));

        var unitCountry = Country(dropTag, rp: 1000,
            tech: new JsObject { ["clipper"] = 1.0, ["steam_eng"] = 1.0 });
        unitCountry["res"] = "steamer";
        var unitState = MakeState(108, unitCountry);
        Research.Month(unitState);
        Assert.Equal("steam", Assert.Single((List<object?>)unitCountry["units"]!));
        Assert.Equal(108.0, Js.Num(((JsObject)unitCountry["tech"]!).Get("steamer")));
    }
}
