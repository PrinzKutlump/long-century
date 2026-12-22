#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class TheatreMonthTests
{
    private static (string Region, string Province) FirstRegionProvince()
    {
        var region = Tables.List("REGIONS").Cast<JsObject>().First();
        var provinces = (List<object?>)region["p"]!;
        return (Js.Str(region.Get("id")), Js.Str(provinces[0]));
    }

    private static JsObject Army(string owner, object? th, string location, params string[] path)
    {
        var army = new JsObject
        {
            ["o"] = owner, ["loc"] = location, ["path"] = path.Cast<object?>().ToList(),
            ["u"] = new List<object?> { new JsObject { ["k"] = "inf", ["str"] = 1.0 } },
        };
        if (th != null) army["th"] = th;
        return army;
    }

    private static JsObject Fleet(string owner, string location)
    {
        return new JsObject
        {
            ["o"] = owner, ["loc"] = location, ["naval"] = true, ["path"] = new List<object?>(),
            ["u"] = new List<object?> { new JsObject { ["k"] = "frig", ["str"] = 1.0 } },
        };
    }

    [Fact]
    public void SynchronizeCreatesTheatreIdsLeadersAndFixesArmyFields()
    {
        var (region, province) = FirstRegionProvince();
        var existing = new JsObject { ["id"] = "g9" };
        var leaderA = new JsObject();
        var leaderB = new JsObject();
        var leaderC = new JsObject();
        var res = Army("AAA", "res", province);
        res["xf"] = true;
        var invalid = Army("AAA", "bogus", province);
        invalid["xf"] = true;
        invalid["gen"] = leaderC;
        var valid = Army("AAA", region, province, province);
        valid["xf"] = true;
        var unknown = Army("AAA", "bogus", "NOPE");
        var naval = Fleet("AAA", province);
        var rebel = Army("AAA", "bogus", province);
        rebel["reb"] = new JsObject { ["vs"] = "AAA" };
        var state = new State(new JsObject
        {
            ["t"] = 0.0, ["player"] = null, ["gid"] = 4.0, ["prov"] = new JsObject(),
            ["armies"] = new List<object?> { res, invalid, valid, unknown, naval, rebel },
            ["c"] = new JsObject
            {
                ["AAA"] = new JsObject
                {
                    ["tag"] = "AAA", ["alive"] = true,
                    ["leaders"] = new List<object?> { existing, leaderA },
                },
                ["BBB"] = new JsObject
                {
                    ["tag"] = "BBB", ["alive"] = true, ["leaders"] = new List<object?> { leaderB },
                },
            },
        });
        Theatre.Synchronize(state);
        Assert.IsType<JsObject>(state.G["th"]);
        Assert.Equal("g9", Js.Str(existing.Get("id")));
        Assert.Equal("g5", Js.Str(leaderA.Get("id")));
        Assert.Equal("g6", Js.Str(leaderB.Get("id")));
        Assert.Equal("g7", Js.Str(leaderC.Get("id")));
        Assert.Equal(7.0, Js.Num(state.G["gid"]));
        Assert.Equal("res", Js.Str(res.Get("th")));
        Assert.Null(res["xf"]);
        Assert.Equal(region, Js.Str(invalid.Get("th")));
        Assert.Null(invalid["xf"]);
        Assert.Equal(region, Js.Str(valid.Get("th")));
        Assert.Equal(true, valid["xf"]);
        Assert.Same(JsUndefined.Value, unknown.Get("th"));
        Assert.Equal("bogus", Js.Str(rebel.Get("th")));
        Assert.Same(JsUndefined.Value, naval.Get("th"));
        Assert.Same(JsUndefined.Value, naval.Get("sr"));
    }

    [Fact]
    public void SynchronizeKeepsExistingTheatreAndSyncsOnlyPlayerFleets()
    {
        var (_, province) = FirstRegionProvince();
        var theatre = new JsObject { ["marker"] = true };
        var playerFleet = Fleet("AAA", province);
        var otherFleet = Fleet("BBB", province);
        var state = new State(new JsObject
        {
            ["t"] = 0.0, ["player"] = "AAA", ["th"] = theatre, ["prov"] = new JsObject(),
            ["armies"] = new List<object?> { playerFleet, otherFleet },
            ["c"] = new JsObject
            {
                ["AAA"] = new JsObject { ["tag"] = "AAA", ["alive"] = true },
                ["BBB"] = new JsObject { ["tag"] = "BBB", ["alive"] = true },
            },
        });
        Theatre.Synchronize(state);
        Assert.Same(theatre, state.G["th"]);
        Assert.Equal("nort", Js.Str(playerFleet.Get("sr")));
        Assert.Same(JsUndefined.Value, otherFleet.Get("sr"));
        Assert.Same(JsUndefined.Value, state.G.Get("gid"));
    }

    [Fact]
    public void MonthSynchronizesAliveCountriesAndPrunesOldTheatreReports()
    {
        var leader = new JsObject();
        var dead = new JsObject { ["tag"] = "CCC", ["alive"] = false };
        var state = new State(new JsObject
        {
            ["t"] = 36.0, ["player"] = null, ["gid"] = 0.0, ["prov"] = new JsObject(),
            ["armies"] = new List<object?>(),
            ["thr"] = new JsObject
            {
                ["AAA"] = new JsObject
                {
                    ["old"] = new JsObject { ["t"] = 11.0 },
                    ["edge"] = new JsObject { ["t"] = 12.0 },
                    ["now"] = new JsObject { ["t"] = 36.0 },
                    ["missing"] = new JsObject(),
                },
                ["BBB"] = new JsObject { ["gone"] = new JsObject { ["t"] = 0.0 } },
            },
            ["c"] = new JsObject
            {
                ["AAA"] = new JsObject
                {
                    ["tag"] = "AAA", ["alive"] = true, ["ai"] = true, ["war"] = new List<object?>(),
                    ["leaders"] = new List<object?> { leader },
                },
                ["BBB"] = new JsObject
                {
                    ["tag"] = "BBB", ["alive"] = true, ["ai"] = false, ["war"] = new List<object?>(),
                },
                ["CCC"] = dead,
            },
        });
        Theatre.Month(state);
        Assert.IsType<JsObject>(state.G["th"]);
        Assert.Equal("g1", Js.Str(leader.Get("id")));
        Assert.Equal(1.0, Js.Num(state.G["gid"]));
        var reports = (JsObject)state.G["thr"]!;
        var aaa = (JsObject)reports["AAA"]!;
        Assert.Equal(new[] { "edge", "now", "missing" }, aaa.Keys.ToArray());
        Assert.Empty((JsObject)reports["BBB"]!);
    }

    [Fact]
    public void MonthRunsNavalOrdersOnlyForLivingHumanCountries()
    {
        var dead = new JsObject { ["tag"] = "CCC", ["alive"] = false };
        var state = new State(new JsObject
        {
            ["t"] = 0.0, ["player"] = null, ["prov"] = new JsObject(),
            ["armies"] = new List<object?>(),
            ["c"] = new JsObject
            {
                ["AAA"] = new JsObject
                {
                    ["tag"] = "AAA", ["alive"] = true, ["ai"] = false, ["war"] = new List<object?>(),
                },
                ["BBB"] = new JsObject
                {
                    ["tag"] = "BBB", ["alive"] = true, ["ai"] = true, ["war"] = new List<object?>(),
                },
                ["CCC"] = dead,
            },
        });
        Theatre.Month(state);
        Assert.IsType<JsObject>(state.G["th"]);
        Assert.False(dead.ContainsKey("th"));
        Assert.Same(JsUndefined.Value, state.G.Get("ns"));
    }
}
