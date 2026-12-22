#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B488: read-only equality checks for the TS2 typed province arrays.</summary>
[Collection("Static event tables")]
public sealed class ProvinceStoreTests
{
    private static JsObject Province(string id, string? owner, object? pop) => new()
    {
        ["id"] = id, ["o"] = owner, ["pop"] = pop,
    };

    private static State MakeState(params JsObject[] provinces)
    {
        var map = new JsObject();
        foreach (var province in provinces) map[Js.Str(province.Get("id"))] = province;
        var state = new State(new JsObject
        {
            ["t"] = 0.0, ["seed"] = 7.0, ["player"] = null, ["price"] = new JsObject(),
            ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
            ["armies"] = new List<object?>(), ["wars"] = new List<object?>(),
            ["ev"] = new JsObject(), ["gp"] = new List<object?>(), ["c"] = new JsObject(), ["prov"] = map,
        });
        state.RebuildPList();
        return state;
    }

    [Fact]
    public void CapturedArraysMatchJsObjectForEveryProvince()
    {
        var state = State.NewGame(7);
        Assert.False(ProvinceStore.TryGet(state, out _));
        ProvinceStore.Build(state);
        Assert.True(ProvinceStore.TryGet(state, out var snapshot));
        Assert.NotEmpty(state.PList);
        Assert.Equal(state.PList.Count, snapshot!.Count);
        Assert.Equal(snapshot.Count, snapshot.Provinces.Length);
        Assert.Equal(snapshot.Count, snapshot.Population.Length);
        Assert.Equal(snapshot.Count, snapshot.OwnerId.Length);
        for (var i = 0; i < state.PList.Count; i++)
        {
            var province = state.PList[i];
            Assert.Same(province, snapshot.Provinces[i]);
            Assert.Equal(Js.Num(province.Get("pop")), snapshot.Population[i]);
            Assert.True(Js.StrictEquals(province.Get("o"), snapshot.OwnerId[i]));
            Assert.True(snapshot.TryIndexOf(province, out var index));
            Assert.Equal(i, index);
        }
    }

    [Fact]
    public void BuildReadsPopulationOwnerAndMissingValuesLikeJsNum()
    {
        var state = MakeState(
            Province("P1", "owner-a", 1200.5),
            Province("P2", null, 0.0),
            Province("P3", "owner-a", null),
            new JsObject { ["id"] = "P4", ["o"] = null });
        ProvinceStore.Build(state);
        Assert.True(ProvinceStore.TryGet(state, out var snapshot));
        Assert.Equal(new[] { "P1", "P2", "P3", "P4" },
            snapshot!.Provinces.Select(province => Js.Str(province.Get("id"))));
        Assert.Equal(1200.5, snapshot.Population[0]);
        Assert.Equal(0.0, snapshot.Population[1]);
        Assert.Equal(0.0, snapshot.Population[2]);
        Assert.True(double.IsNaN(snapshot.Population[3]));
        Assert.Equal("owner-a", snapshot.OwnerId[0]);
        Assert.Null(snapshot.OwnerId[1]);
        Assert.Equal("owner-a", snapshot.OwnerId[2]);
        Assert.Null(snapshot.OwnerId[3]);
        Assert.False(snapshot.TryIndexOf(new JsObject(), out _));
    }

    [Fact]
    public void RebuildRefreshesTheCapturedValues()
    {
        var state = MakeState(Province("P1", null, 100.0));
        ProvinceStore.Build(state);
        Assert.True(ProvinceStore.TryGet(state, out var first));
        var province = state.PList[0];
        province["pop"] = 250.0;
        province["o"] = "owner-b";
        Assert.Equal(100.0, first!.Population[0]);
        Assert.Null(first.OwnerId[0]);
        ProvinceStore.Build(state);
        Assert.True(ProvinceStore.TryGet(state, out var second));
        Assert.NotSame(first, second);
        Assert.Equal(250.0, second!.Population[0]);
        Assert.Equal("owner-b", second.OwnerId[0]);
        Assert.True(second.TryIndexOf(province, out var index));
        Assert.Equal(0, index);
    }
}
