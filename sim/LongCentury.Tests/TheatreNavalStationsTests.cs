#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class TheatreNavalStationsTests
{
    private const string Tag = "testland";

    private static State NewState(params JsObject[] armies) => new(new JsObject
    {
        ["t"] = 0.0, ["seed"] = 7.0, ["player"] = null,
        ["armies"] = armies.Cast<object?>().ToList(),
        ["c"] = new JsObject { [Tag] = new JsObject { ["tag"] = Tag, ["alive"] = true } },
    });

    private static JsObject Fleet(string tag, string location, params string[] kinds)
    {
        var units = new List<object?>();
        foreach (var kind in kinds) units.Add(new JsObject { ["k"] = kind, ["str"] = 1.0 });
        return new JsObject
        {
            ["o"] = tag, ["loc"] = location, ["naval"] = true, ["path"] = new List<object?>(), ["u"] = units,
        };
    }

    [Fact]
    public void GetStationWithoutMakeReturnsNullAndCreatesEmptyMaps()
    {
        var state = NewState();
        Assert.Null(Theatre.GetStation(state, Tag, "balt", false));
        var stations = Assert.IsType<JsObject>(state.G["ns"]);
        var own = Assert.IsType<JsObject>(stations[Tag]);
        Assert.False(own.ContainsKey("balt"));
    }

    [Fact]
    public void GetStationWithMakeCreatesPortStationAndReusesIt()
    {
        var state = NewState();
        var created = Theatre.GetStation(state, Tag, "nort", true);
        Assert.NotNull(created);
        Assert.Equal("port", Js.Str(created!.Get("m")));
        Assert.Equal("", Js.Str(created.Get("tg")));
        Assert.Same(created, Theatre.GetStation(state, Tag, "nort", false));
        Assert.Same(created, Theatre.GetStation(state, Tag, "nort", true));
    }

    [Fact]
    public void GetStationKeysStationsByTagAndRegion()
    {
        var state = NewState();
        var first = Theatre.GetStation(state, Tag, "nort", true)!;
        var second = Theatre.GetStation(state, "otherland", "nort", true)!;
        var third = Theatre.GetStation(state, Tag, "balt", true)!;
        Assert.NotSame(first, second);
        Assert.NotSame(first, third);
        first["m"] = "blockade";
        Assert.Equal("port", Js.Str(second.Get("m")));
        Assert.Equal("port", Js.Str(third.Get("m")));
    }

    [Fact]
    public void GetStationWithMakeDoesNotOverwriteAnExistingStation()
    {
        var state = NewState();
        var custom = new JsObject { ["m"] = "blockade", ["tg"] = "otherland" };
        state.G["ns"] = new JsObject { [Tag] = new JsObject { ["nort"] = custom } };
        var got = Theatre.GetStation(state, Tag, "nort", true);
        Assert.Same(custom, got);
        Assert.Equal("blockade", Js.Str(got!.Get("m")));
        Assert.Equal("otherland", Js.Str(got.Get("tg")));
    }

    [Fact]
    public void SyncFleetsFillsMissingRegionFromPortOrDefault()
    {
        var spb = Fleet(Tag, "SPB", "frig");
        var mrs = Fleet(Tag, "MRS", "bb");
        var unknown = Fleet(Tag, "ZZZ", "frig");
        var state = NewState(spb, mrs, unknown);
        var fleets = Theatre.SyncFleets(state, Tag);
        Assert.Equal(3, fleets.Length);
        Assert.Equal("balt", Js.Str(spb.Get("sr")));
        Assert.Equal("wmed", Js.Str(mrs.Get("sr")));
        Assert.Equal("nort", Js.Str(unknown.Get("sr")));
    }

    [Fact]
    public void SyncFleetsKeepsValidRegionAndReplacesInvalidOne()
    {
        var kept = Fleet(Tag, "SPB", "frig");
        kept["sr"] = "wmed";
        var invalid = Fleet(Tag, "SPB", "frig");
        invalid["sr"] = "bogus";
        var state = NewState(kept, invalid);
        var fleets = Theatre.SyncFleets(state, Tag);
        Assert.Equal(2, fleets.Length);
        Assert.Equal("wmed", Js.Str(kept.Get("sr")));
        Assert.Equal("balt", Js.Str(invalid.Get("sr")));
    }

    [Fact]
    public void SyncFleetsReturnsOnlyOwnFleetsWithWarships()
    {
        var other = Fleet("otherland", "LON", "frig");
        var land = Fleet(Tag, "LON", "frig");
        land["naval"] = false;
        var rebel = Fleet(Tag, "LON", "frig");
        rebel["reb"] = new JsObject();
        var transportOnly = Fleet(Tag, "LON", "clip");
        var empty = Fleet(Tag, "LON");
        var own1 = Fleet(Tag, "LON", "frig");
        var own2 = Fleet(Tag, "LON", "bb");
        var state = NewState(other, land, rebel, transportOnly, empty, own1, own2);
        var fleets = Theatre.SyncFleets(state, Tag);
        Assert.Equal(2, fleets.Length);
        Assert.Same(own1, fleets[0]);
        Assert.Same(own2, fleets[1]);
        Assert.Equal("nort", Js.Str(own1.Get("sr")));
        Assert.Equal("nort", Js.Str(own2.Get("sr")));
    }

    [Fact]
    public void TransferFleetRejectsSameSeaRegion()
    {
        var fleet = Fleet(Tag, "SPB", "frig");
        var state = NewState(fleet);
        var result = Theatre.TransferFleet(state, Tag, "balt", "balt", 1);
        Assert.Equal(0.0, Js.Num(result.Get("ok")));
        Assert.Equal("They are already there.", Js.Str(result.Get("txt")));
    }

    [Fact]
    public void TransferFleetWithoutFreeShipsAtOriginReportsError()
    {
        var elsewhere = Fleet(Tag, "MRS", "frig");
        var state = NewState(elsewhere);
        var result = Theatre.TransferFleet(state, Tag, "nort", "balt", 1);
        Assert.Equal(0.0, Js.Num(result.Get("ok")));
        Assert.Equal("No ships are free to sail from there.", Js.Str(result.Get("txt")));
    }

    [Fact]
    public void TransferFleetSkipsFleetsThatAreNotIdle()
    {
        var busy = Fleet(Tag, "SPB", "frig");
        busy["path"] = new List<object?> { "balt" };
        var state = NewState(busy);
        var result = Theatre.TransferFleet(state, Tag, "balt", "wmed", 1);
        Assert.Equal(0.0, Js.Num(result.Get("ok")));
        Assert.Equal("No ships are free to sail from there.", Js.Str(result.Get("txt")));
    }
}
