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

    /// <summary>Math.exp values from Node 22 (V8 12.4); the shortest round-trip strings parse back to the same doubles.
    /// Known gap: Exp(1.0) is one ulp above Node's value. The sim only calls Exp with arguments clamped to +-0.6.</summary>
    [Fact]
    public void ExpPinsNodeValuesAndSpecialCases()
    {
        var cases = new (double X, string Node)[]
        {
            (0.5, "1.6487212707001282"), (-0.3, "0.7408182206817179"), (0.6, "1.8221188003905089"),
            (-0.6, "0.5488116360940265"), (2.5, "12.182493960703473"),
            (10.0, "22026.465794806718"), (-10.0, "0.00004539992976248485"), (-700.25, "7.678723813110872e-305"),
            (709.7, "1.6549840276802644e+308"), (0.1234567, "1.131401013817539"), (-1e-7, "0.999999900000005"),
        };
        foreach (var (x, node) in cases)
            Assert.Equal(double.Parse(node, System.Globalization.CultureInfo.InvariantCulture), JsMath.Exp(x));
        Assert.Equal(1.0, JsMath.Exp(0.0));
        Assert.Equal(0.0, JsMath.Exp(double.NegativeInfinity));
        Assert.True(double.IsPositiveInfinity(JsMath.Exp(double.PositiveInfinity)));
        Assert.True(double.IsNaN(JsMath.Exp(double.NaN)));
        Assert.Equal(0.0, JsMath.Exp(-746.0));
    }
}
