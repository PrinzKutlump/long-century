#nullable enable
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>OC-T01 (#1712, B477): pinned outputs of Canon.Number for each layout branch.</summary>
public sealed class CanonNumberTests
{
    [Fact]
    public void ZeroAndNegativeZeroAreZero()
    {
        Assert.Equal("0", Canon.Number(0.0));
        Assert.Equal("0", Canon.Number(-0.0));
    }

    [Fact]
    public void OneAndMinusOne()
    {
        Assert.Equal("1", Canon.Number(1.0));
        Assert.Equal("-1", Canon.Number(-1.0));
    }

    [Fact]
    public void HalfIsPlainFraction()
    {
        Assert.Equal("0.5", Canon.Number(0.5));
        Assert.Equal("-0.5", Canon.Number(-0.5));
    }

    [Fact]
    public void LargeIntegerIsPlainNotation()
    {
        Assert.Equal("123456789", Canon.Number(123456789.0));
    }

    [Fact]
    public void SmallExponentUsesNegativeExponentForm()
    {
        Assert.Equal("1e-7", Canon.Number(1e-7));
        Assert.Equal("1.5e-7", Canon.Number(1.5e-7));
    }

    [Fact]
    public void HugeNumberUsesPositiveExponentForm()
    {
        Assert.Equal("1e+21", Canon.Number(1e21));
        Assert.Equal("1.5e+21", Canon.Number(1.5e+21));
    }

    [Fact]
    public void PlainFractionInsideRange()
    {
        Assert.Equal("123.45", Canon.Number(123.45));
        Assert.Equal("1.25", Canon.Number(1.25));
    }

    [Fact]
    public void PlainDecimalWithLeadingZeros()
    {
        Assert.Equal("0.000001", Canon.Number(1e-6));
        Assert.Equal("0.001", Canon.Number(0.001));
    }

    [Fact]
    public void PlainIntegerBranchAddsTrailingZeros()
    {
        Assert.Equal("1000000", Canon.Number(1e6));
        Assert.Equal("100000000000000000000", Canon.Number(1e20));
    }

    [Fact]
    public void NegativeFractionAndExponentKeepSign()
    {
        Assert.Equal("-123.45", Canon.Number(-123.45));
        Assert.Equal("-2.5e+21", Canon.Number(-2.5e21));
    }
}
