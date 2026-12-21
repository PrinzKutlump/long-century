#nullable enable
using System;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>OC-T04 (B477): pin the JavaScript value helpers in Js.</summary>
public sealed class JsHelpersTests
{
    [Fact]
    public void NumConvertsStateValuesLikeJsToNumber()
    {
        Assert.Equal(0.0, Js.Num(null));
        Assert.True(double.IsNaN(Js.Num(JsUndefined.Value)));
        Assert.Equal(1.0, Js.Num(true));
        Assert.Equal(0.0, Js.Num(false));
        Assert.Equal(2.5, Js.Num(2.5));
        Assert.Throws<InvalidOperationException>(() => Js.Num(""));
    }

    [Fact]
    public void TruthyUsesJsTruthiness()
    {
        Assert.False(Js.Truthy(null));
        Assert.False(Js.Truthy(""));
        Assert.False(Js.Truthy(JsUndefined.Value));
        Assert.False(Js.Truthy(0.0));
        Assert.False(Js.Truthy(double.NaN));
        Assert.False(Js.Truthy(false));
        Assert.True(Js.Truthy("x"));
        Assert.True(Js.Truthy(1.0));
        Assert.True(Js.Truthy(true));
    }

    [Fact]
    public void Or0FallsBackToZeroForFalsyValues()
    {
        Assert.Equal(0.0, Js.Or0(null));
        Assert.Equal(0.0, Js.Or0(""));
        Assert.Equal(0.0, Js.Or0(JsUndefined.Value));
        Assert.Equal(0.0, Js.Or0(0.0));
        Assert.Equal(0.0, Js.Or0(double.NaN));
        Assert.Equal(7.0, Js.Or0(7.0));
        Assert.Equal(1.0, Js.Or0(true));
    }

    [Fact]
    public void StrictEqualsChecksTypeAndValue()
    {
        Assert.True(Js.StrictEquals(null, null));
        Assert.True(Js.StrictEquals("", ""));
        Assert.False(Js.StrictEquals("", "x"));
        Assert.True(Js.StrictEquals(1.0, 1.0));
        Assert.False(Js.StrictEquals(1.0, "1"));
        Assert.False(Js.StrictEquals(double.NaN, double.NaN));
        Assert.False(Js.StrictEquals(null, JsUndefined.Value));
        Assert.True(Js.StrictEquals(JsUndefined.Value, JsUndefined.Value));
        var shared = new object();
        Assert.True(Js.StrictEquals(shared, shared));
        Assert.False(Js.StrictEquals(new object(), new object()));
    }

    [Fact]
    public void StrBuildsTextFromStateValues()
    {
        Assert.Equal("null", Js.Str(null));
        Assert.Equal("", Js.Str(""));
        Assert.Equal("text", Js.Str("text"));
        Assert.Equal("2.5", Js.Str(2.5));
        Assert.Equal("undefined", Js.Str(JsUndefined.Value));
        Assert.Equal("true", Js.Str(true));
        Assert.Equal("false", Js.Str(false));
        Assert.Throws<InvalidOperationException>(() => Js.Str(new object()));
    }
}
