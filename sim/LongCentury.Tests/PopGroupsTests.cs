#nullable enable
using System.Collections.Generic;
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
}
