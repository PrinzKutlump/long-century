#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class MilitaryLandTests
{
    [Fact]
    public void AdjacentLandOrderMovesAfterTheRecordedTravelTime()
    {
        var start = World.Map.Order.First(id => World.Map.Adj[id].Count > 0);
        var destination = World.Map.Adj[start][0];
        JsObject Place(string id) => new()
        {
            ["id"] = id, ["o"] = "TST", ["ctl"] = "TST", ["t"] = "p", ["rail"] = 0.0, ["fort"] = 0.0,
        };
        var army = new JsObject
        {
            ["o"] = "TST", ["loc"] = start, ["hold"] = 1.0, ["dig"] = 2.0, ["siege"] = .5, ["_ic"] = "old",
            ["u"] = new List<object?> { new JsObject { ["k"] = "inf" } },
        };
        var provinces = new JsObject();
        foreach (var id in World.Map.Order) provinces[id] = Place(id);
        var state = new State(new JsObject
        {
            ["c"] = new JsObject(),
            ["armies"] = new List<object?> { army },
            ["prov"] = provinces,
        });

        Assert.True(Military.OrderLandMove(state, army, destination));
        var duration = Assert.IsType<double>(army["eta"]);
        Assert.True(duration >= 1);
        Assert.Equal(destination, army["dest"]);
        Assert.Equal(destination, Assert.Single(Assert.IsType<List<object?>>(army["path"])));

        Military.MoveLandArmies(state);
        Assert.Equal(start, army["loc"]);
        Assert.Equal(duration, army["eta"]);
        Assert.Equal(0.0, army["hold"]);
        Assert.Equal(2.0, army["dig"]);
        for (var i = 1; i < duration; i++)
        {
            Military.MoveLandArmies(state);
            Assert.Equal(start, army["loc"]);
        }
        Military.MoveLandArmies(state);
        Assert.Equal(destination, army["loc"]);
        Assert.Null(army["dest"]);
        Assert.Empty(Assert.IsType<List<object?>>(army["path"]));
        Assert.Equal(0.0, army["eta"]);
        Assert.Equal(0.0, army["dig"]);
        Assert.Equal(0.0, army["siege"]);
        Assert.Equal(1.0, army["_mv"]);
        Assert.Null(army["_ic"]);
        Assert.Equal(0, Military.LandSupplyHops(state, army));
    }

    [Theory]
    [InlineData("HOM", null, false, true)]
    [InlineData("ALLY", null, false, true)]
    [InlineData("FOE", null, false, true)]
    [InlineData("NEUTRAL", null, false, false)]
    [InlineData(null, null, false, true)]
    [InlineData("HOM", null, true, false)]
    [InlineData("FOE", "FOE", false, true)]
    [InlineData("HOM", "FOE", false, false)]
    public void ProvinceEntryRespectsWarAlliancesNeutralityAndRebelTarget(
        string? owner, string? rebelTarget, bool waste, bool expected)
    {
        var state = State.FromCore("""
            {"c":{"HOM":{"ally":["ALLY"],"war":[1]},"FOE":{"ally":[],"war":[1]},
                  "ALLY":{"ally":[],"war":[]},"NEUTRAL":{"ally":[],"war":[]}},
             "wars":[{"id":1,"att":["HOM"],"def":["FOE"]}]}
            """);
        var province = new JsObject { ["o"] = owner, ["waste"] = waste };
        Assert.Equal(expected, Military.CanEnterLand(state, "HOM", province, rebelTarget));
    }

    [Fact]
    public void HostileArmyCutsTheOnlyInlandSupplyRoute()
    {
        var start = World.Map.Order.First(id => World.Map.Adj[id].Count > 0);
        var depot = World.Map.Adj[start][0];
        var state = State.FromCore("""
            {"armies":[],"prov":{},"c":{"HOM":{"ally":[],"war":[1]},"FOE":{"ally":[],"war":[1]}},
             "wars":[{"id":1,"att":["HOM"],"def":["FOE"]}]}
            """);
        foreach (var id in World.Map.Order)
            state.Prov[id] = new JsObject { ["o"] = "FOE", ["ctl"] = "FOE", ["waste"] = id != start && id != depot };
        ((JsObject)state.Prov[depot]!)["ctl"] = "HOM";
        var army = new JsObject { ["o"] = "HOM", ["loc"] = start };
        Assert.Equal(1, Military.LandSupplyHops(state, army));

        ((List<object?>)state.G["armies"]!).Add(new JsObject
        {
            ["o"] = "FOE", ["loc"] = depot, ["u"] = new List<object?> { new JsObject { ["k"] = "inf" } },
        });
        Assert.Null(Military.LandSupplyHops(state, army));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RetreatMatchesFrozenJsWithThreatenedOrBlockedExits(bool blocked)
    {
        var start = World.Map.Order.First(id => World.Map.Adj[id].Count >= 2);
        var threatened = World.Map.Adj[start][0];
        var safe = World.Map.Adj[start][1];
        var state = State.FromCore("""
            {"seed":7,"armies":[],"prov":{},"c":{"HOM":{"ally":[],"war":[1]},"FOE":{"ally":[],"war":[1]}},
             "wars":[{"id":1,"att":["HOM"],"def":["FOE"]}]}
            """);
        foreach (var id in World.Map.Adj[start])
            state.Prov[id] = new JsObject { ["ctl"] = "HOM", ["waste"] = blocked || (id != threatened && id != safe) };

        var unit = new JsObject { ["str"] = .8 };
        var army = new JsObject
        {
            ["o"] = "HOM", ["loc"] = start, ["path"] = new List<object?> { threatened },
            ["dig"] = 2.0, ["bt"] = 3.0, ["u"] = new List<object?> { unit },
        };
        var armies = (List<object?>)state.G["armies"]!;
        armies.Add(army);
        armies.Add(new JsObject { ["o"] = "FOE", ["loc"] = threatened });

        Military.RetreatLandArmy(state, army, start);

        Assert.Equal(blocked ? start : safe, army["loc"]);
        Assert.Empty(Assert.IsType<List<object?>>(army["path"]));
        Assert.Equal(1.0, army["_lost"]);
        Assert.Equal(0.0, army["dig"]);
        Assert.Equal(0.0, army["bt"]);
        Assert.Equal(blocked ? .24 : .8, unit["str"]);
    }

    [Fact]
    public void CasualtiesReduceSoldierGroupsProportionallyAndRaiseWarExhaustion()
    {
        var state = State.FromCore("""
            {"c":{"TST":{"stat":{"pop":10000},"we":4}},"prov":{"A":{"o":"TST","pops":[{"t":"SOL","n":30},{"t":"FAR","n":50}]},
                "B":{"o":"TST","pops":[{"t":"SOL","n":70}]}}}
            """);
        Military.ApplyLandCasualties(state, "TST", 10);
        var a = (List<object?>)((JsObject)state.Prov["A"]!)["pops"]!;
        var b = (List<object?>)((JsObject)state.Prov["B"]!)["pops"]!;
        Assert.Equal(27.0, ((JsObject)a[0]!)["n"]);
        Assert.Equal(50.0, ((JsObject)a[1]!)["n"]);
        Assert.Equal(63.0, ((JsObject)b[0]!)["n"]);
        Assert.Equal(4.2, ((JsObject)state.Nations["TST"]!)["we"]);
    }

    // O19 (#2201): the Adj pairs that are a step over open water, not a land border, and the real land borders that
    // look similar but must stay open (the game's map has land between them).
    private static readonly (string From, string To)[] OpenWaterSteps =
    {
        ("ADD", "YEM"), ("ALG", "AND"), ("AND", "MOR"), ("ATH", "CAI"), ("ATH", "TRP"), ("BKH", "TIF"),
        ("COP", "NOR"), ("COP", "STO"), ("ERZ", "ODE"), ("JIN", "SEO"), ("KHA", "MEC"), ("MOG", "YEM"),
        ("MUS", "SHI"), ("MUS", "SND"),
    };

    private static readonly (string From, string To)[] RealLandBorders =
    {
        ("ANK", "IST"), ("IST", "SMY"), ("ASW", "DAM"), ("ASW", "MEC"), ("COP", "SLH"), ("COP", "PSN"),
        ("PEK", "SEO"), ("RIY", "SHI"),
    };

    private static JsObject LandArmy(string location) => new()
    {
        ["o"] = "TST", ["loc"] = location, ["path"] = new List<object?>(),
        ["u"] = new List<object?> { new JsObject { ["k"] = "inf", ["str"] = 1.0 } },
    };

    /// <summary>Every province exists (Adj readers dereference Helpers.P); only the open ids are walkable land.</summary>
    private static State LandState(string[] openIds, params JsObject[] armies)
    {
        var open = new HashSet<string>(openIds, StringComparer.Ordinal);
        var provinces = new JsObject();
        foreach (var id in World.Map.Order)
            provinces[id] = new JsObject
            {
                ["id"] = id, ["n"] = id, ["o"] = "TST", ["ctl"] = "TST", ["t"] = "p", ["rail"] = 0.0,
                ["fort"] = 0.0, ["sea"] = 1.0, ["waste"] = !open.Contains(id),
            };
        return new State(new JsObject
        {
            ["t"] = 1.0, ["seed"] = 7.0, ["player"] = "TST", ["wars"] = new List<object?>(),
            ["armies"] = armies.Cast<object?>().ToList(), ["prov"] = provinces, ["c"] = new JsObject(),
        });
    }

    [Fact]
    public void IstanbulToAnkaraIsAOneStepLandRouteBothWays()
    {
        var army = LandArmy("IST");
        var state = LandState(World.Map.Order.ToArray(), army);
        Assert.True(Military.OrderLandMove(state, army, "ANK"));
        Assert.Equal(new List<object?> { "ANK" }, Assert.IsType<List<object?>>(army["path"]));
        army["loc"] = "ANK";
        Assert.True(Military.OrderLandMove(state, army, "IST"));
        Assert.Equal(new List<object?> { "IST" }, Assert.IsType<List<object?>>(army["path"]));
    }

    [Fact]
    public void NoOneStepLandRouteCrossesOpenWaterButTheLandBordersStayOpen()
    {
        var state = LandState(World.Map.Order.ToArray());
        foreach (var (from, to) in OpenWaterSteps)
        {
            // A mistyped code in the list fails here: the pair must be a real Adj step.
            Assert.Contains(to, World.Map.Adj[from]);
            Assert.Contains(from, World.Map.Adj[to]);
            foreach (var (start, end) in new[] { (from, to), (to, from) })
            {
                var route = Military.FindLandPath(state, LandArmy(start), end);
                Assert.True(route is null || route.Count > 1, $"{start} to {end} still has a one-step land route");
            }
        }

        foreach (var (from, to) in RealLandBorders)
            foreach (var (start, end) in new[] { (from, to), (to, from) })
                Assert.Equal(new List<string> { end }, Military.FindLandPath(state, LandArmy(start), end));
    }

    [Fact]
    public void TheStraitOfGibraltarNeedsTransportsAndThenEmbarksTheArmy()
    {
        var army = LandArmy("AND");
        var state = LandState(new[] { "AND", "MOR" }, army);
        Assert.False(Military.OrderLandMove(state, army, "MOR"));
        Assert.False(Military.OrderMove(state, army, "MOR"));
        Assert.Empty(Assert.IsType<List<object?>>(army["path"]!));

        ((List<object?>)state.G["armies"]!).Add(new JsObject
        {
            ["o"] = "TST", ["loc"] = "AND", ["naval"] = true, ["path"] = new List<object?>(),
            ["u"] = new List<object?> { new JsObject { ["k"] = "steam", ["str"] = 1.0 } },
        });
        var check = Military.SeaCheck(state, army, "MOR");
        Assert.Equal(1.0, check["ok"]);
        Assert.Equal(1.0, check["sea"]);
        Assert.Equal("AND", check["port"]);
        Assert.True(Military.OrderMove(state, army, "MOR"));
        Assert.Equal(new List<object?> { "MOR" }, Assert.IsType<List<object?>>(army["path"]));
        var transport = Assert.IsType<JsObject>(army["tr"]);
        Assert.Equal("AND", transport["p"]);
        Assert.Equal(1.0, transport["n"]);
    }

    [Fact]
    public void ALosingArmyNeverRetreatsAcrossOpenWater()
    {
        foreach (var (from, to) in OpenWaterSteps)
            foreach (var (field, shore) in new[] { (from, to), (to, from) })
            {
                var unit = new JsObject { ["k"] = "inf", ["str"] = 1.0 };
                var army = new JsObject
                {
                    ["o"] = "TST", ["loc"] = field, ["path"] = new List<object?>(),
                    ["u"] = new List<object?> { unit },
                };
                // The far shore is the only friendly, unwasted exit; the army must still not take it.
                var state = LandState(new[] { field, shore }, army);
                Military.RetreatLandArmy(state, army, field);
                Assert.Equal(field, army["loc"]);
                Assert.Equal(.3, unit["str"]);
            }
    }
}
