#nullable enable
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>NG3 (B261): State.NewGame builds month 0 in C#, byte-identical to the JS dump for the same seed.</summary>
public sealed class NewGameMonthZeroTests
{
    [Theory]
    [InlineData(7, "41a4bf22ca09fd2298682ce2b261370b8ea19ad8c696b5de0edd25c514742dc5")]
    [InlineData(11, "6b52d160ce296e519b09a121e6aa09543c5f87be7997e9ec116c20c65b8eed63")]
    public void NewGameMatchesTheJsMonthZeroDump(int seed, string expected)
    {
        var state = State.NewGame(seed);

        Assert.Equal(0, state.T);
        Assert.Equal("SWI", state.Player);
        Assert.Equal(expected, Canon.Sha256(state.CoreText()));
    }
}
