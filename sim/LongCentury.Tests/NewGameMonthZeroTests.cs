#nullable enable
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>NG3 (B261): State.NewGame builds month 0 in C#, byte-identical to the JS dump for the same seed.</summary>
public sealed class NewGameMonthZeroTests
{
    [Theory]
    [InlineData(7, "69727f191ab31203d186f1007d745102c84bdd7a11afc25da8647bce39a44a2c")]
    [InlineData(11, "787897ad20bcdce8b1648eacfcfefdace50a660a62b390910f9cf9bb7e771076")]
    public void NewGameMatchesTheJsMonthZeroDump(int seed, string expected)
    {
        var state = State.NewGame(seed);

        Assert.Equal(0, state.T);
        Assert.Equal("SWI", state.Player);
        Assert.Equal(expected, Canon.Sha256(state.CoreText()));
    }
}
