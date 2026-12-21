#nullable enable
using System;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>OC-T09 (#1720, B477): pin Helpers.Clamp, Sum, R2 and Round, including exact .5 rounding.</summary>
public sealed class HelpersTests
{
    [Fact]
    public void ClampBoundsAndPassesNanThrough()
    {
        Assert.Equal(5.0, Helpers.Clamp(5.0, 0.0, 10.0));
        Assert.Equal(0.0, Helpers.Clamp(-1.0, 0.0, 10.0));
        Assert.Equal(10.0, Helpers.Clamp(11.0, 0.0, 10.0));
        Assert.True(double.IsNaN(Helpers.Clamp(double.NaN, 0.0, 10.0)));
    }

    [Fact]
    public void SumAddsLeftToRightFromZero()
    {
        Assert.Equal(6.0, Helpers.Sum(new[] { 1.0, 2.0, 3.0 }, x => x));
        Assert.Equal(0.0, Helpers.Sum(Array.Empty<double>(), x => x));
        Assert.Equal(3.0, Helpers.Sum(new[] { 1.0, 2.0 }, x => x * 1.0));
    }

    [Fact]
    public void R2RoundsHalvesUpAndToTwoDecimals()
    {
        Assert.Equal(0.13, Helpers.R2(0.125));
        Assert.Equal(-0.12, Helpers.R2(-0.125));
        Assert.Equal(1.23, Helpers.R2(1.234));
        Assert.Equal(1.24, Helpers.R2(1.236));
    }

    [Fact]
    public void RoundUsesJavascriptHalvesTowardPositiveInfinity()
    {
        Assert.Equal(3.0, Helpers.Round(2.5));
        Assert.Equal(-2.0, Helpers.Round(-2.5));
        Assert.Equal(0.0, Helpers.Round(0.49999999999999994));
        Assert.Equal(2.0, Helpers.Round(1.5));
        Assert.Equal(1.0, Helpers.Round(1.4));
    }
}
