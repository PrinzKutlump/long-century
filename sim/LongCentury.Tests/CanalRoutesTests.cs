#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>Canal routes belong to one campaign: the shared map never changes and a loaded save has them back.</summary>
public sealed class CanalRoutesTests
{
    private static State Empty(string json = "{}") => new((JsObject)Canon.Parse(json)!);

    private static bool Linked(State state, string a, string b) =>
        state.SeaAdj[a].Any(e => e.To == b) && state.SeaAdj[b].Any(e => e.To == a);

    private static bool AllOpen(State state) => Buildings.CanalLanes.All(l => Linked(state, l.A, l.B));

    private static bool NoneOnSharedMap() =>
        Buildings.CanalLanes.All(l => World.Map.SeaAdj[l.A].All(e => e.To != l.B));

    private static State WithEveryCanal()
    {
        var state = Empty();
        foreach (var work in new[] { "suez", "kiel", "panama" }) Buildings.OpenCanal(state, work);
        return state;
    }

    [Fact]
    public void CanalStaysInItsOwnCampaign()
    {
        var built = WithEveryCanal();
        Assert.True(AllOpen(built));
        Assert.True(NoneOnSharedMap());
        Assert.Same(World.Map.SeaAdj, Empty().SeaAdj);
    }

    [Fact]
    public void RoutesComeBackFromTheSavedLanes()
    {
        var built = State.NewGame(7);
        foreach (var work in new[] { "suez", "kiel", "panama" }) Buildings.OpenCanal(built, work);
        var loaded = Save.Deserialize(Save.Serialize(built, "canal", "Canal")).State;
        Assert.True(AllOpen(loaded));
        foreach (var id in World.Map.Order) Assert.Equal(built.SeaAdj[id], loaded.SeaAdj[id]);
    }

    [Fact]
    public void OldSaveWithACanalButNoLanesGetsItsRoute()
    {
        var state = Empty("""{"gwDone":{"suez":["EGY"]}}""");
        Assert.True(Linked(state, "CAI", "BOM"));
        Assert.DoesNotContain(state.SeaAdj["SLH"], e => e.To == "LON");
    }

    [Fact]
    public void LanesAreRecordedOnceEvenWhenTheWorkIsAlreadyMarkedDone()
    {
        var state = Empty("""{"gwDone":{"suez":["EGY"]}}""");
        Assert.True(Linked(state, "CAI", "YEM"));
        Buildings.OpenCanal(state, "suez");
        Buildings.OpenCanal(state, "suez");
        Assert.Equal(3, ((List<object?>)state.G["lanes"]!).Count);
    }

    [Fact]
    public void RoutesOpenedAfterTheFirstReadAreSeen()
    {
        var state = Empty();
        Buildings.OpenCanal(state, "kiel");
        Assert.True(Linked(state, "SLH", "LON"));
        Buildings.OpenCanal(state, "suez");
        Assert.True(Linked(state, "CAI", "BOM"));
        Assert.True(Linked(state, "SLH", "LON"));
    }
}
