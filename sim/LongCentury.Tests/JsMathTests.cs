#nullable enable
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>OC-T02 (B477): pins JsMath.Log10 and JsMath.Pow behaviour, including NaN and infinity cases.</summary>
public sealed class JsMathTests
{
    [Fact]
    public void Log10PinsExpectedValuesAndSpecialCases()
    {
        Assert.Equal(2.0, JsMath.Log10(100.0));
        Assert.Equal(0.0, JsMath.Log10(1.0));
        Assert.True(double.IsNegativeInfinity(JsMath.Log10(0.0)));
        Assert.True(double.IsNaN(JsMath.Log10(-1.0)));
        Assert.True(double.IsNaN(JsMath.Log10(double.NaN)));
        Assert.True(double.IsPositiveInfinity(JsMath.Log10(double.PositiveInfinity)));
        Assert.True(double.IsNaN(JsMath.Log10(double.NegativeInfinity)));
    }

    [Fact]
    public void PowPinsExpectedValuesAndSpecialCases()
    {
        Assert.Equal(1024.0, JsMath.Pow(2.0, 10.0));
        Assert.Equal(8.0, JsMath.Pow(2.0, 3.0));
        Assert.Equal(-8.0, JsMath.Pow(-2.0, 3.0));
        Assert.Equal(4.0, JsMath.Pow(-2.0, 2.0));
        Assert.True(double.IsNaN(JsMath.Pow(-2.0, 0.5)));
        Assert.Equal(1.0, JsMath.Pow(0.0, 0.0));
        Assert.Equal(1.0, JsMath.Pow(double.NaN, 0.0));
        Assert.True(double.IsNaN(JsMath.Pow(2.0, double.NaN)));
        Assert.Equal(0.0, JsMath.Pow(0.0, 2.0));
        Assert.True(double.IsPositiveInfinity(JsMath.Pow(0.0, -1.0)));
        Assert.True(double.IsPositiveInfinity(JsMath.Pow(2.0, double.PositiveInfinity)));
        Assert.Equal(0.0, JsMath.Pow(2.0, double.NegativeInfinity));
        Assert.True(double.IsNaN(JsMath.Pow(-1.0, double.PositiveInfinity)));
        Assert.True(double.IsNaN(JsMath.Pow(double.NaN, double.NaN)));
    }
}
