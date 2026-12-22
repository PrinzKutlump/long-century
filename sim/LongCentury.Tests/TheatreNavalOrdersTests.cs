#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-TheatreNavalOrders (B513): pins naval station/mission order behaviour.</summary>
public sealed class TheatreNavalOrdersTests
{
    private const string Tag = "testland";
    private const string Enemy = "otherland";

    private static State NewState(JsObject? provinces, params JsObject[] armies)
    {
        var nations = new JsObject
        {
            [Tag] = new JsObject
            {
                ["tag"] = Tag, ["alive"] = true, ["ai"] = false, ["cap"] = "LON",
                ["war"] = new List<object?>(),
            },
        };
        return new State(new JsObject
        {
            ["t"] = 0.0, ["seed"] = 7.0, ["player"] = null,
            ["prov"] = provinces ?? new JsObject(),
            ["armies"] = armies.Cast<object?>().ToList(),
            ["wars"] = new List<object?>(),
            ["c"] = nations,
        });
    }

    private static JsObject PortProvince(string id, string owner)
    {
        return new JsObject
        {
            ["id"] = id, ["sea"] = true, ["o"] = owner, ["ctl"] = owner,
            ["port"] = 1.0, ["pop"] = 100.0, ["waste"] = false,
            ["x"] = 10.0, ["y"] = 20.0,
        };
    }

    private static JsObject Fleet(string tag, string location, string region, params string[] kinds)
    {
        var units = kinds.Select(kind => (object?)new JsObject
        {
            ["k"] = kind, ["str"] = 1.0, ["org"] = 1.0,
        }).ToList();
        return new JsObject
        {
            ["o"] = tag, ["loc"] = location, ["naval"] = true, ["sr"] = region,
            ["path"] = new List<object?>(), ["u"] = units,
        };
    }

    [Fact]
    public void ExecuteNavalOrdersWithoutFleetsCreatesPortStation()
    {
        var state = NewState(null);
        var country = Helpers.C(state, Tag)!;
        Theatre.ExecuteNavalOrders(state, country, "nort");
        var station = Theatre.GetStation(state, Tag, "nort", false)!;
        Assert.Equal("port", Js.Str(station.Get("m")));
        Assert.Equal("", Js.Str(station.Get("tg")));
        Assert.Empty((List<object?>)state.G["armies"]!);
    }

    [Fact]
    public void ExecuteNavalOrdersMarksMissionAndReturnsWhenNoFleetIsIdle()
    {
        var fleet = Fleet(Tag, "SPB", "nort", "frig");
        fleet["path"] = new List<object?> { "SPB" };
        var state = NewState(null, fleet);
        state.G["ns"] = new JsObject
        {
            [Tag] = new JsObject
            {
                ["nort"] = new JsObject { ["m"] = "patrol", ["tg"] = "" },
            },
        };
        Theatre.ExecuteNavalOrders(state, Helpers.C(state, Tag)!, "nort");
        Assert.Equal("patrol", Js.Str(fleet.Get("ms")));
        Assert.Equal(new object?[] { "SPB" }, (List<object?>)fleet["path"]!);
        Assert.Single((List<object?>)state.G["armies"]!);
    }

    [Fact]
    public void ApplyAiStationsWithoutEnemiesResetsStationsAndHomesFleets()
    {
        var provinces = new JsObject { ["LON"] = PortProvince("LON", Tag) };
        var fleet = Fleet(Tag, "LON", "balt", "frig");
        var state = NewState(provinces, fleet);
        state.G["ns"] = new JsObject
        {
            [Tag] = new JsObject
            {
                ["nort"] = new JsObject { ["m"] = "blockade", ["tg"] = Enemy },
                ["balt"] = new JsObject { ["m"] = "patrol", ["tg"] = "x" },
            },
        };
        Theatre.ApplyAiStations(state, Helpers.C(state, Tag)!);
        var nx = Theatre.GetStation(state, Tag, "nort", false)!;
        var balt = Theatre.GetStation(state, Tag, "balt", false)!;
        Assert.Equal("port", Js.Str(nx.Get("m")));
        Assert.Equal("", Js.Str(nx.Get("tg")));
        Assert.Equal("port", Js.Str(balt.Get("m")));
        Assert.Equal("", Js.Str(balt.Get("tg")));
        Assert.Equal("nort", Js.Str(fleet.Get("sr")));
    }

    [Fact]
    public void RunNavalOrdersWithoutFleetsStopsAfterSync()
    {
        var state = NewState(null);
        Theatre.RunNavalOrders(state, Helpers.C(state, Tag)!);
        Assert.Empty((List<object?>)state.G["armies"]!);
        Assert.False(state.G.ContainsKey("ns"));
    }

    [Fact]
    public void RunNavalOrdersPortMissionLeavesFleetAtHomeBase()
    {
        var provinces = new JsObject { ["LON"] = PortProvince("LON", Tag) };
        var fleet = Fleet(Tag, "LON", "nort", "frig");
        var state = NewState(provinces, fleet);
        state.G["ns"] = new JsObject
        {
            [Tag] = new JsObject { ["nort"] = new JsObject { ["m"] = "port", ["tg"] = "" } },
        };
        Theatre.RunNavalOrders(state, Helpers.C(state, Tag)!);
        Assert.Equal("port", Js.Str(fleet.Get("ms")));
        Assert.Empty((List<object?>)fleet["path"]!);
        var station = Theatre.GetStation(state, Tag, "nort", false)!;
        Assert.Equal("port", Js.Str(station.Get("m")));
    }

    [Fact]
    public void ExecuteNavalOrdersPatrolTouchesSeaOrders()
    {
        var provinces = new JsObject { ["LON"] = PortProvince("LON", Tag) };
        var fleet = Fleet(Tag, "LON", "nort", "frig");
        var state = NewState(provinces, fleet);
        state.G["ns"] = new JsObject
        {
            [Tag] = new JsObject { ["nort"] = new JsObject { ["m"] = "patrol", ["tg"] = "" } },
        };
        Theatre.ExecuteNavalOrders(state, Helpers.C(state, Tag)!, "nort");
        Assert.Equal("patrol", Js.Str(fleet.Get("ms")));
        Assert.Empty((List<object?>)fleet["path"]!);
    }

    [Fact]
    public void ApplyAiStationsWithEnemyPortChoosesBlockadeAndTarget()
    {
        var provinces = new JsObject
        {
            ["LON"] = PortProvince("LON", Tag),
            ["PAR"] = PortProvince("PAR", Enemy),
        };
        ((JsObject)provinces["PAR"]!)["pop"] = 500.0;
        ((JsObject)provinces["PAR"]!)["x"] = 40.0;
        var fleet = Fleet(Tag, "LON", "balt", "frig");
        var state = NewState(provinces, fleet);
        state.Nations[Enemy] = new JsObject
        {
            ["tag"] = Enemy, ["alive"] = true, ["cap"] = "PAR",
            ["war"] = new List<object?> { 1.0 },
        };
        ((JsObject)state.Nations[Tag]!)["war"] = new List<object?> { 1.0 };
        state.G["wars"] = new List<object?>
        {
            new JsObject
            {
                ["id"] = 1.0, ["att"] = new List<object?> { Tag },
                ["def"] = new List<object?> { Enemy },
            },
        };
        Theatre.ApplyAiStations(state, Helpers.C(state, Tag)!);
        var station = Theatre.GetStation(state, Tag, "nort", true)!;
        Assert.Equal("blockade", Js.Str(station.Get("m")));
        Assert.Equal(Enemy, Js.Str(station.Get("tg")));
        Assert.Equal("nort", Js.Str(fleet.Get("sr")));
    }
}
