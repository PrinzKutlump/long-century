#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class PopGroupsTests
{
    private static JsObject Province(params JsObject[] groups) => new()
    {
        ["pops"] = new List<object?>(groups),
    };

    private static JsObject Group(string type, string culture, double size) => new()
    {
        ["t"] = type,
        ["c"] = culture,
        ["n"] = size,
    };

    [Fact]
    public void GroupsInStoredOrderCountTotalAndByTypeMatch()
    {
        var province = Province(
            Group("FAR", "test", 100.0),
            Group("LAB", "other", 50.0),
            Group("FAR", "other", 25.0));

        var groups = PopGroups.Of(province);
        Assert.Equal(3, groups.Count);
        Assert.Equal(3, PopGroups.Count(province));
        Assert.Equal(new PopGroup("FAR", "test", 100.0), groups[0]);
        Assert.Equal(new PopGroup("LAB", "other", 50.0), groups[1]);
        Assert.Equal(new PopGroup("FAR", "other", 25.0), groups[2]);
        Assert.Equal(175.0, PopGroups.Total(province));

        var byType = PopGroups.ByType(province);
        Assert.Equal(2, byType.Count);
        Assert.Equal(125.0, byType["FAR"]);
        Assert.Equal(50.0, byType["LAB"]);
    }

    [Fact]
    public void EmptyPopsGivesZeroGroupsTotalAndNoTypes()
    {
        var province = Province();
        Assert.Empty(PopGroups.Of(province));
        Assert.Equal(0, PopGroups.Count(province));
        Assert.Equal(0.0, PopGroups.Total(province));
        Assert.Empty(PopGroups.ByType(province));
    }

    [Fact]
    public void CapturedCopyEqualsJsObjectForEveryProvinceAtMonth1200()
    {
        var state = Month1200State();
        Assert.Equal(1200, state.T);
        PopStore.Build(state);

        Assert.NotEmpty(state.PList);
        foreach (var province in state.PList)
        {
            Assert.True(PopStore.TryGet(province, out var snapshot), "missing province snapshot");
            var direct = ReadDirect(province);
            Assert.Equal(direct.Count, snapshot!.Groups.Length);
            for (var i = 0; i < direct.Count; i++)
            {
                var expected = direct[i];
                var actual = snapshot.Groups[i];
                Assert.Equal(expected.Type, actual.Type);
                Assert.Equal(expected.Culture, actual.Culture);
                Assert.Equal(expected.Size, actual.Size);
            }
            Assert.Equal(direct, PopGroups.Of(province));
        }
    }

    [Fact]
    public void OfReadsCapturedCopyUntilItIsBuiltAgain()
    {
        var province = Province(Group("FAR", "test", 100.0));
        PopStore.Build(province);
        ((JsObject)((List<object?>)province["pops"]!)[0]!)["n"] = 999.0;

        Assert.Equal(new PopGroup("FAR", "test", 100.0), Assert.Single(PopGroups.Of(province)));
        PopStore.Build(province);
        Assert.Equal(new PopGroup("FAR", "test", 999.0), Assert.Single(PopGroups.Of(province)));
    }

    private static List<PopGroup> ReadDirect(JsObject province)
    {
        var groups = new List<PopGroup>();
        if (province.Get("pops") is not List<object?> pops) return groups;
        foreach (var item in pops)
        {
            if (item is not JsObject pop) continue;
            groups.Add(new PopGroup(Js.Str(pop.Get("t")), Js.Str(pop.Get("c")), Js.Num(pop.Get("n"))));
        }
        return groups;
    }

    private static State Month1200State()
    {
        var snapshotPath = Environment.GetEnvironmentVariable("LC_CAMPAIGN_1936");
        if (!string.IsNullOrEmpty(snapshotPath) && File.Exists(snapshotPath))
            return State.FromCore(File.ReadAllText(snapshotPath));
        var state = State.NewGame(7);
        while (state.T < 1200)
        {
            if (Js.Truthy(state.G.Get("card"))) Events.CardDefault(state);
            if (!Turn.AdvanceCampaign(state)) Turn.Month(state, headless: true);
        }
        return state;
    }
}
