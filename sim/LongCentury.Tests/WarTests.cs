#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-War (B559): pins the War lookups in sim/LongCentury.Sim/War.cs.</summary>
public sealed class WarTests
{
    private static State StateWith(params JsObject[] wars)
    {
        return new State(new JsObject
        {
            ["wars"] = wars.Cast<object?>().ToList(),
            ["c"] = new JsObject(),
        });
    }

    private static JsObject MakeWar(object id, string[] att, string[] def)
    {
        return new JsObject
        {
            ["id"] = id,
            ["att"] = att.Cast<object?>().ToList(),
            ["def"] = def.Cast<object?>().ToList(),
        };
    }

    private static void AddNation(State state, string tag, params string[] wars)
    {
        state.Nations[tag] = new JsObject { ["war"] = wars.Cast<object?>().ToList() };
    }

    [Fact]
    public void WarOfReturnsTheMatchingWarObject()
    {
        var first = MakeWar("w1", new[] { "alpha" }, new[] { "beta" });
        var second = MakeWar("w2", new[] { "gamma" }, new[] { "delta" });
        var state = StateWith(first, second);

        Assert.Same(second, War.WarOf(state, "w2"));
        Assert.Same(first, War.WarOf(state, "w1"));
    }

    [Fact]
    public void WarOfReturnsNullWhenAbsentOrOfAnotherType()
    {
        var textState = StateWith(MakeWar("7", new[] { "alpha" }, new[] { "beta" }));
        var numberState = StateWith(MakeWar(7.0, new[] { "alpha" }, new[] { "beta" }));

        Assert.Null(War.WarOf(textState, "missing"));
        Assert.Null(War.WarOf(textState, 7.0));
        Assert.NotNull(War.WarOf(textState, "7"));
        var numberWar = (JsObject)((List<object?>)numberState.G["wars"]!)[0]!;
        Assert.Same(numberWar, War.WarOf(numberState, 7.0));
        Assert.Null(War.WarOf(numberState, "7"));
    }

    [Fact]
    public void WarSideReturnsOneForAttackerTwoForDefenderAndZeroForOthers()
    {
        var state = StateWith(MakeWar("w1", new[] { "alpha" }, new[] { "beta" }));

        Assert.Equal(1, War.WarSide(state, "w1", "alpha"));
        Assert.Equal(2, War.WarSide(state, "w1", "beta"));
        Assert.Equal(0, War.WarSide(state, "w1", "gamma"));
    }

    [Fact]
    public void WarSideReturnsZeroForUnknownWarAndAttackerWinsWhenListedOnBothSides()
    {
        var state = StateWith(MakeWar("w1", new[] { "alpha", "both" }, new[] { "both" }));

        Assert.Equal(0, War.WarSide(state, "nope", "alpha"));
        Assert.Equal(1, War.WarSide(state, "w1", "both"));
    }

    [Fact]
    public void HostileIsFalseForTheSameTagAndTrueForEitherRebelTag()
    {
        var state = StateWith();
        AddNation(state, "alpha", "w1");

        Assert.False(War.Hostile(state, "alpha", "alpha"));
        Assert.False(War.Hostile(state, War.Ids.Reb, War.Ids.Reb));
        Assert.True(War.Hostile(state, War.Ids.Reb, "alpha"));
        Assert.True(War.Hostile(state, "alpha", War.Ids.Reb));
    }

    [Fact]
    public void HostileIsFalseWhenANationIsMissingOrNotAStateObject()
    {
        var state = StateWith(MakeWar("w1", new[] { "alpha" }, new[] { "beta" }));
        AddNation(state, "alpha", "w1");
        state.Nations["notObject"] = "value";

        Assert.False(War.Hostile(state, "alpha", "missing"));
        Assert.False(War.Hostile(state, "missing", "alpha"));
        Assert.False(War.Hostile(state, "alpha", "notObject"));
    }

    [Fact]
    public void HostileIsTrueOnOppositeSidesOfASharedWar()
    {
        var state = StateWith(MakeWar("w1", new[] { "alpha" }, new[] { "beta", "gamma" }));
        AddNation(state, "alpha", "w1", "extra");
        AddNation(state, "beta", "w1");
        AddNation(state, "gamma", "w1");

        Assert.True(War.Hostile(state, "alpha", "beta"));
        Assert.True(War.Hostile(state, "beta", "alpha"));
        Assert.False(War.Hostile(state, "beta", "gamma"));
    }

    [Fact]
    public void HostileIsFalseWithoutASharedWarOrWhenTheSharedWarHasNoKnownSide()
    {
        var state = StateWith(MakeWar("w1", new[] { "alpha" }, new[] { "beta" }));
        AddNation(state, "alpha", "w1", "unknownWar");
        AddNation(state, "beta", "unknownWar");

        Assert.False(War.Hostile(state, "alpha", "beta"));
        Assert.False(War.Hostile(state, "alpha", "gamma"));
    }
}


