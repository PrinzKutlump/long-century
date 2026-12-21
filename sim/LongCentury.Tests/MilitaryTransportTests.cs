#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class MilitaryTransportTests
{
    private static JsObject Unit(string kind, double str) => new() { ["k"] = kind, ["str"] = str };

    private static JsObject Army(string tag, string loc, bool naval, params JsObject[] units) =>
        new()
        {
            ["o"] = tag, ["loc"] = loc, ["naval"] = naval, ["path"] = new List<object?>(),
            ["u"] = units.Cast<object?>().ToList(), ["tr"] = null,
        };

    private static JsObject Country(string tag) =>
        new() { ["tag"] = tag, ["n"] = tag, ["war"] = new List<object?> { 1.0 }, ["tech"] = new JsObject(), ["ally"] = new List<object?>() };

    private static JsObject Province(string id) =>
        new()
        {
            ["id"] = id, ["o"] = "AAA", ["ctl"] = "AAA", ["t"] = "p", ["rail"] = 0.0,
            ["fort"] = 0.0, ["n"] = id, ["sea"] = false, ["waste"] = false,
            ["build"] = new List<object?>(), ["pops"] = new List<object?>(),
        };

    private static State Build(params JsObject[] armies)
    {
        var ids = new HashSet<string>(World.Map.Order);
        foreach (var (from, tos) in World.Map.Adj)
        {
            ids.Add(from);
            foreach (var to in tos) ids.Add(to);
        }
        foreach (var (from, edges) in World.Map.SeaAdj)
        {
            ids.Add(from);
            foreach (var (to, _) in edges) ids.Add(to);
        }
        var provinces = new JsObject();
        foreach (var id in ids) provinces[id] = Province(id);
        return new State(new JsObject
        {
            ["t"] = 1.0, ["seed"] = 7.0, ["player"] = "AAA", ["msgs"] = new List<object?>(),
            ["log"] = new List<object?>(), ["armies"] = armies.Cast<object?>().ToList(), ["prov"] = provinces,
            ["c"] = new JsObject { ["AAA"] = Country("AAA"), ["BBB"] = Country("BBB") },
            ["wars"] = new List<object?>
            {
                new JsObject { ["id"] = 1.0, ["att"] = new List<object?> { "AAA" }, ["def"] = new List<object?> { "BBB" } },
            },
        });
    }

    [Fact]
    public void TransportCapacitySumsOwnNavalUnitsOnly()
    {
        var state = Build(
            Army("AAA", "LON", true, Unit("steam", .5), Unit("inf", 10)),
            Army("BBB", "LON", true, Unit("steam", 1)),
            Army("AAA", "LON", false, Unit("steam", 1)));
        Assert.Equal(3.0, Military.TransportCapacity(state, "AAA"), 10);
        Assert.Equal(6.0, Military.TransportCapacity(state, "BBB"), 10);
        Assert.Equal(0.0, Military.TransportCapacity(state, "CCC"), 10);
    }

    [Fact]
    public void MovementPathFindsAdjacentLandRouteAndNullWhenBlocked()
    {
        var start = World.Map.Order.First(id => World.Map.Adj[id].Count > 0);
        var destination = World.Map.Adj[start][0];
        var state = Build();
        var army = Army("AAA", start, false, Unit("inf", 1));
        Assert.Equal([destination], Military.MovementPath(state, army, destination));
        ((JsObject)state.Prov[destination]!)["waste"] = true;
        Assert.Null(Military.MovementPath(state, army, destination));
    }

    [Fact]
    public void OrderMoveSetsPathDestinationAndEta()
    {
        var start = World.Map.Order.First(id => World.Map.Adj[id].Count > 0);
        var destination = World.Map.Adj[start][0];
        var state = Build();
        var army = Army("AAA", start, false, Unit("inf", 1));
        Assert.True(Military.OrderMove(state, army, destination));
        Assert.Equal(destination, army["dest"]);
        Assert.Equal([destination], ((List<object?>)army["path"]!).Cast<string>());
        Assert.Equal(1.0, army["eta"]);
        army["path"] = new List<object?> { "OLD" };
        ((JsObject)state.Prov[destination]!)["waste"] = true;
        Assert.False(Military.OrderMove(state, army, destination));
        Assert.Equal("OLD", Assert.Single((List<object?>)army["path"]!));
    }

    [Fact]
    public void OrderMoveToCurrentLocationGivesEmptyPath()
    {
        var start = World.Map.Order.First(id => World.Map.Adj[id].Count > 0);
        var state = Build();
        var army = Army("AAA", start, false, Unit("inf", 1));
        Assert.True(Military.OrderMove(state, army, start));
        Assert.Equal(start, army["dest"]);
        Assert.Empty((List<object?>)army["path"]!);
        Assert.Equal(0.0, army["eta"]);
    }

    [Fact]
    public void SeaCheckReportsLandRoute()
    {
        var start = World.Map.Order.First(id => World.Map.Adj[id].Count > 0);
        var destination = World.Map.Adj[start][0];
        var state = Build();
        var army = Army("AAA", start, false, Unit("inf", 1));
        var check = Military.SeaCheck(state, army, destination);
        Assert.Equal(1.0, check["ok"]);
        Assert.Equal(destination, Assert.Single((List<object?>)check["path"]!));
        Assert.Null(check["port"]);
        Assert.Null(check["sea"]);
    }

    [Fact]
    public void SeaCheckExplainsBlockedRoute()
    {
        var start = World.Map.Order.First(id => World.Map.Adj[id].Count > 0);
        var destination = World.Map.Adj[start][0];
        var state = Build();
        ((JsObject)state.Prov[destination]!)["waste"] = true;
        var army = Army("AAA", start, false, Unit("inf", 1));
        var check = Military.SeaCheck(state, army, destination);
        Assert.Equal(0.0, check["ok"]);
        Assert.Equal("No way through: the road is blocked by wasteland or foreign land.", check["txt"]);
    }

    [Fact]
    public void MovementEdgeTimeUsesLandTimeAndSeaMonthsWithOpposedLanding()
    {
        var start = World.Map.Order.First(id => World.Map.Adj[id].Count > 0);
        var land = World.Map.Adj[start][0];
        var state = Build();
        var landArmy = Army("AAA", start, false, Unit("inf", 1));
        Assert.Equal(1.0, Military.MovementEdgeTime(state, landArmy, land));

        var sea = World.Map.Order
            .SelectMany(from => World.Map.SeaAdj[from].Select(edge => (From: from, edge.To, edge.M)))
            .First();
        ((JsObject)state.Prov[sea.To]!)["o"] = "BBB";
        ((JsObject)state.Prov[sea.To]!)["ctl"] = "BBB";
        var friendly = Army("AAA", sea.From, false, Unit("inf", 1));
        friendly["path"] = new List<object?> { sea.To };
        Assert.Equal(sea.M + 1.0, Military.MovementEdgeTime(state, friendly, sea.To));
        friendly["naval"] = true;
        Assert.Equal(sea.M, Military.MovementEdgeTime(state, friendly, sea.To));
    }
}
