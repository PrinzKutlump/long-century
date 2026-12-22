#nullable enable
using System;
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B533: pin the current behaviour of the TS1 PopStore snapshot (B487).</summary>
[Collection("Static event tables")]
public sealed class PopStoreTests
{
    private static JsObject Province(params object?[] items) => new()
    {
        ["pops"] = new List<object?>(items),
    };

    private static JsObject Group(string type, string culture, double size) => new()
    {
        ["t"] = type, ["c"] = culture, ["n"] = size,
    };

    [Fact]
    public void BuildProvinceCopiesGroupsInStoredOrder()
    {
        var province = Province(
            Group(NationTags.FarPop, "test", 100.0),
            Group(NationTags.LabPop, "other", 50.0),
            Group(NationTags.FarPop, "other", 25.0));
        Assert.False(PopStore.TryGet(province, out _));
        PopStore.Build(province);
        Assert.True(PopStore.TryGet(province, out var snapshot));
        Assert.NotNull(snapshot);
        Assert.Equal(3, snapshot!.Groups.Length);
        Assert.Equal(NationTags.FarPop, snapshot.Groups[0].Type);
        Assert.Equal("test", snapshot.Groups[0].Culture);
        Assert.Equal(100.0, snapshot.Groups[0].Size);
        Assert.Equal(NationTags.LabPop, snapshot.Groups[1].Type);
        Assert.Equal("other", snapshot.Groups[1].Culture);
        Assert.Equal(50.0, snapshot.Groups[1].Size);
        Assert.Equal(NationTags.FarPop, snapshot.Groups[2].Type);
        Assert.Equal("other", snapshot.Groups[2].Culture);
        Assert.Equal(25.0, snapshot.Groups[2].Size);
    }

    [Fact]
    public void BuildProvinceSkipsNonObjectsAndConvertsMissingFieldsLikeJs()
    {
        var partial = new JsObject { ["t"] = NationTags.FarPop };
        var province = Province(
            null,
            "not a pop",
            42.0,
            partial,
            Group(NationTags.CraPop, "test", 7.5));
        PopStore.Build(province);
        Assert.True(PopStore.TryGet(province, out var snapshot));
        Assert.NotNull(snapshot);
        Assert.Equal(2, snapshot!.Groups.Length);
        Assert.Equal(NationTags.FarPop, snapshot.Groups[0].Type);
        Assert.Equal("undefined", snapshot.Groups[0].Culture);
        Assert.True(double.IsNaN(snapshot.Groups[0].Size));
        Assert.Equal(NationTags.CraPop, snapshot.Groups[1].Type);
        Assert.Equal("test", snapshot.Groups[1].Culture);
        Assert.Equal(7.5, snapshot.Groups[1].Size);

        var empty = new JsObject();
        PopStore.Build(empty);
        Assert.True(PopStore.TryGet(empty, out var emptySnapshot));
        Assert.Empty(emptySnapshot!.Groups);

        var notList = new JsObject { ["pops"] = "bad" };
        PopStore.Build(notList);
        Assert.True(PopStore.TryGet(notList, out var notListSnapshot));
        Assert.Empty(notListSnapshot!.Groups);
    }

    [Fact]
    public void BuildStateCapturesEveryProvinceInPlist()
    {
        var state = State.NewGame(7);
        Assert.NotEmpty(state.PList);
        Assert.False(PopStore.TryGet(state.PList[0], out _));
        PopStore.Build(state);
        foreach (var province in state.PList)
        {
            Assert.True(PopStore.TryGet(province, out var snapshot), "missing province snapshot");
            var direct = province.Get("pops") as List<object?>;
            var expected = direct is null ? 0 : direct.Count;
            Assert.Equal(expected, snapshot!.Groups.Length);
            for (var i = 0; i < expected; i++)
            {
                var pop = (JsObject)direct![i]!;
                Assert.Equal(Js.Str(pop.Get("t")), snapshot.Groups[i].Type);
                Assert.Equal(Js.Str(pop.Get("c")), snapshot.Groups[i].Culture);
                Assert.Equal(Js.Num(pop.Get("n")), snapshot.Groups[i].Size);
            }
        }
    }

    [Fact]
    public void RebuildReplacesTheCapturedGroups()
    {
        var province = Province(Group(NationTags.FarPop, "test", 100.0));
        PopStore.Build(province);
        Assert.True(PopStore.TryGet(province, out var first));
        ((JsObject)((List<object?>)province["pops"]!)[0]!)["n"] = 999.0;
        Assert.Equal(100.0, first!.Groups[0].Size);
        PopStore.Build(province);
        Assert.True(PopStore.TryGet(province, out var second));
        Assert.NotSame(first, second);
        Assert.Equal(999.0, second!.Groups[0].Size);
        province.Remove("pops");
        PopStore.Build(province);
        Assert.True(PopStore.TryGet(province, out var third));
        Assert.Empty(third!.Groups);
    }
}
