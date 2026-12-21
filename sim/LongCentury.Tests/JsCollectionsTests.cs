#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class JsCollectionsTests
{
    [Fact]
    public void JsSetContainsUsesValueEqualityAndFindsPresentValues()
    {
        var shared = new JsObject { ["k"] = "v" };
        var set = new JsSet(new List<object?> { "alpha", 2.5, shared, null });
        Assert.Equal(4, set.Items.Count);
        Assert.True(set.Contains("alpha"));
        Assert.True(set.Contains("al" + "pha"));
        Assert.True(set.Contains(2.5));
        Assert.True(set.Contains(shared));
        Assert.True(set.Contains(null));
        Assert.False(set.Contains("beta"));
        Assert.False(set.Contains(3.5));
        Assert.False(set.Contains(new JsObject { ["k"] = "v" }));
    }

    [Fact]
    public void JsSetEmptyDoesNotContainAnything()
    {
        var set = new JsSet(new List<object?>());
        Assert.Empty(set.Items);
        Assert.False(set.Contains("alpha"));
        Assert.False(set.Contains(null));
    }

    [Fact]
    public void JsMapKeepsPairsInInsertionOrder()
    {
        var pairs = new List<KeyValuePair<object?, object?>>
        {
            new("second", 2.0),
            new("first", 1.0),
            new(3.0, "three"),
        };
        var map = new JsMap(pairs);
        Assert.Equal(3, map.Pairs.Count);
        Assert.Equal("second", map.Pairs[0].Key);
        Assert.Equal(2.0, map.Pairs[0].Value);
        Assert.Equal("first", map.Pairs[1].Key);
        Assert.Equal(3.0, map.Pairs[2].Key);
        Assert.Equal("three", map.Pairs[2].Value);
        Assert.Same(pairs, map.Pairs);
    }
}
