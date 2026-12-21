#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>OC-T03 (B477): pins JsObject key order, accessors and enumeration.</summary>
public sealed class JsObjectTests
{
    [Fact]
    public void IndexerSetsAndReadsValues()
    {
        var obj = new JsObject { ["text"] = "hello", ["number"] = 3.5, ["flag"] = true };

        Assert.Equal("hello", obj["text"]);
        Assert.Equal(3.5, obj["number"]);
        Assert.Equal(true, obj["flag"]);
        Assert.Null(obj["missing"]);
    }

    [Fact]
    public void OverwriteUpdatesValueWithoutMovingTheKey()
    {
        var obj = new JsObject { ["a"] = 1.0, ["b"] = 2.0, ["c"] = 3.0 };

        obj["b"] = 20.0;

        Assert.Equal(20.0, obj["b"]);
        Assert.Equal(new[] { "a", "b", "c" }, obj.Keys.ToArray());
        Assert.Equal(3, obj.Count);
    }

    [Fact]
    public void MissingKeyReadsAsUndefinedThroughGet()
    {
        var obj = new JsObject { ["empty"] = null };

        Assert.Null(obj["empty"]);
        Assert.Null(obj.Get("empty"));
        Assert.Same(JsUndefined.Value, obj.Get("absent"));
        Assert.True(obj.ContainsKey("empty"));
        Assert.False(obj.ContainsKey("absent"));
    }

    [Fact]
    public void TryGetValueReportsWhetherTheKeyExists()
    {
        var obj = new JsObject { ["x"] = "value" };

        Assert.True(obj.TryGetValue("x", out var found));
        Assert.Equal("value", found);
        Assert.False(obj.TryGetValue("y", out var missing));
        Assert.Null(missing);
    }

    [Fact]
    public void CountTracksAddsAndRemoves()
    {
        var obj = new JsObject();
        Assert.Equal(0, obj.Count);

        obj["a"] = 1.0;
        obj["b"] = 2.0;
        Assert.Equal(2, obj.Count);
        Assert.True(obj.Remove("a"));
        Assert.Equal(1, obj.Count);
        Assert.False(obj.Remove("a"));
        Assert.False(obj.Remove("missing"));
        Assert.Equal(1, obj.Count);
    }

    [Fact]
    public void EnumerationPutsArrayIndexKeysFirstInNumericOrder()
    {
        var obj = new JsObject();
        foreach (var key in new[] { "b", "2", "a", "0", "1", "01", "4294967294", "4294967295" })
            obj[key] = key;

        Assert.Equal(new[] { "0", "1", "2", "4294967294", "b", "a", "01", "4294967295" }, obj.Keys.ToArray());
    }

    [Fact]
    public void EnumeratorFollowsKeyOrderAndMatchesPairs()
    {
        var obj = new JsObject { ["a"] = 1.0, ["b"] = 2.0, ["c"] = 3.0 };
        obj.Remove("b");
        obj["b"] = 4.0;

        var pairs = new List<KeyValuePair<string, object?>>(obj);

        Assert.Equal(new[] { "a", "c", "b" }, pairs.Select(pair => pair.Key).ToArray());
        Assert.Equal(new object?[] { 1.0, 3.0, 4.0 }, pairs.Select(pair => pair.Value).ToArray());
    }

    [Fact]
    public void IsArrayIndexAcceptsOnlyCanonicalIndexesBelowMax()
    {
        Assert.True(JsObject.IsArrayIndex("0", out var zero));
        Assert.Equal(0u, zero);
        Assert.True(JsObject.IsArrayIndex("42", out var fortyTwo));
        Assert.Equal(42u, fortyTwo);
        Assert.True(JsObject.IsArrayIndex("4294967294", out var last));
        Assert.Equal(4294967294u, last);

        foreach (var key in new[] { "", "00", "01", "-1", "1.5", "a", "4294967295", "12345678901" })
            Assert.False(JsObject.IsArrayIndex(key, out _));
    }
}
