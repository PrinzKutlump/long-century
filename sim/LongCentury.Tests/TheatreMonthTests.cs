#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-TheatreMonth (B513): pins Theatre.Synchronize and Theatre.Month.</summary>
public sealed class TheatreMonthTests
{
    private static JsObject Country(string tag, bool alive = true, bool ai = false) => new()
    {
        ["tag"] = tag, ["n"] = tag, ["alive"] = alive, ["ai"] = ai,
        ["war"] = new List<object?>(), ["ally"] = new List<object?>(), ["tech"] = new JsObject(),
    };

    private static JsObject Army(string id, string owner, string loc) => new()
    {
        ["id"] = id, ["o"] = owner, ["loc"] = loc, ["u"] = new List<object?>(),
        ["naval"] = false, ["reb"] = false, ["path"] = new List<object?>(), ["dest"] = null,
        ["eta"] = 0.0, ["xf"] = null, ["th"] = "brit",
    };

    private static State Build(JsObject countries, List<object?>? armies = null, double t = 10, object? player = null)
    {
        var g = new JsObject
        {
            ["t"] = t, ["seed"] = 7.0, ["player"] = player, ["c"] = countries, ["prov"] = new JsObject(),
            ["armies"] = armies ?? new List<object?>(), ["msgs"] = new List<object?>(),
            ["log"] = new List<object?>(), ["wars"] = new List<object?>(),
        };
        return new State(g);
    }

    [Fact]
    public void SynchronizeCreatesTheatreObject()
    {
        var state = Build(new JsObject());
        Theatre.Synchronize(state);
        var theatres = Assert.IsType<JsObject>(state.G["th"]);
        Assert.Empty(theatres.Keys);
        Assert.False(state.G.ContainsKey("gid"));
    }

    [Fact]
    public void SynchronizeAssignsLeaderIdsWithRunningSerial()
    {
        var first = new JsObject { ["n"] = "First" };
        var existing = new JsObject { ["id"] = "g9" };
        var third = new JsObject();
        var leaders = new List<object?> { first, existing, third };
        var country = Country("HOM");
        country["leaders"] = leaders;
        var general = new JsObject();
        var army = Army("a1", "HOM", "MID");
        army["gen"] = general;
        var state = Build(new JsObject { ["HOM"] = country }, new List<object?> { army });
        state.G["gid"] = 4.0;
        Theatre.Synchronize(state);
        Assert.Equal("g5", Js.Str(first.Get("id")));
        Assert.Equal("g9", Js.Str(existing.Get("id")));
        Assert.Equal("g6", Js.Str(third.Get("id")));
        Assert.Equal("g7", Js.Str(general.Get("id")));
        Assert.Equal(7.0, Js.Num(state.G.Get("gid")));
    }

    [Fact]
    public void SynchronizeClearsStationaryTransferFlagOnly()
    {
        var stationary = Army("a1", "HOM", "MID");
        stationary["xf"] = 1.0;
        var marching = Army("a2", "HOM", "MID");
        marching["xf"] = 1.0;
        marching["path"] = new List<object?> { "MID" };
        var fleet = Army("a3", "HOM", "MID");
        fleet["xf"] = 1.0;
        fleet["naval"] = true;
        var rebel = Army("a4", "HOM", "MID");
        rebel["xf"] = 1.0;
        rebel["reb"] = true;
        var state = Build(new JsObject { ["HOM"] = Country("HOM") },
            new List<object?> { stationary, marching, fleet, rebel });
        Theatre.Synchronize(state);
        Assert.Null(stationary["xf"]);
        Assert.Equal(1.0, Js.Num(marching["xf"]));
        Assert.Equal(1.0, Js.Num(fleet["xf"]));
        Assert.Equal(1.0, Js.Num(rebel["xf"]));
    }

    [Fact]
    public void SynchronizeSetsTheatreFromLocationOrUndefined()
    {
        var fromLoc = Army("a1", "HOM", "MID");
        fromLoc.Remove("th");
        var reserved = Army("a2", "HOM", "MID");
        reserved["th"] = "res";
        var unknown = Army("a3", "HOM", "ZZZ");
        unknown["th"] = "nowhere";
        var known = Army("a4", "HOM", "MID");
        var state = Build(new JsObject { ["HOM"] = Country("HOM") },
            new List<object?> { fromLoc, reserved, unknown, known });
        Theatre.Synchronize(state);
        Assert.Equal("brit", Js.Str(fromLoc.Get("th")));
        Assert.Equal("res", Js.Str(reserved.Get("th")));
        Assert.Same(JsUndefined.Value, unknown.Get("th"));
        Assert.Equal("brit", Js.Str(known.Get("th")));
    }

    [Fact]
    public void MonthSkipsDeadNationAndDropsOldReports()
    {
        var dead = Country("HOM", alive: false);
        var state = Build(new JsObject { ["HOM"] = dead }, null, 100);
        state.G["thr"] = new JsObject
        {
            ["HOM"] = new JsObject
            {
                ["brit"] = new JsObject { ["t"] = 75.0 },
                ["fran"] = new JsObject { ["t"] = 76.0 },
                ["lowc"] = new JsObject { ["t"] = 100.0 },
            },
        };
        Theatre.Month(state);
        Assert.False(state.G.ContainsKey("th"));
        var reports = Assert.IsType<JsObject>(((JsObject)state.G["thr"]!)["HOM"]);
        Assert.Equal(2, reports.Keys.Count());
        Assert.False(reports.ContainsKey("brit"));
        Assert.True(reports.ContainsKey("fran"));
        Assert.True(reports.ContainsKey("lowc"));
    }

    [Fact]
    public void MonthCreatesTheatreAndRunsHumanNavalPath()
    {
        var country = Country("HOM", alive: true, ai: false);
        var state = Build(new JsObject { ["HOM"] = country }, null, 12);
        Theatre.Month(state);
        var theatres = Assert.IsType<JsObject>(state.G["th"]);
        Assert.Empty(theatres.Keys);
        Assert.True(Js.Truthy(country.Get("alive")));
        Assert.Same(JsUndefined.Value, state.G.Get("gid"));
        Assert.Empty((List<object?>)state.G["armies"]!);
    }
}
