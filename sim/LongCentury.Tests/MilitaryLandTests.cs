#nullable enable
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
}
