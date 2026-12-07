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
            ["o"] = "TST", ["loc"] = start,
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
        for (var i = 1; i < duration; i++)
        {
            Military.MoveLandArmies(state);
            Assert.Equal(start, army["loc"]);
        }
        Military.MoveLandArmies(state);
        Assert.Equal(destination, army["loc"]);
        Assert.Null(army["dest"]);
        Assert.Equal(0, Military.LandSupplyHops(state, army));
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
