#nullable enable
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>
/// NG3 (B261): State.NewGame builds month 0 in C#, byte-identical to the JS dump for the same seed.
/// The expected hashes are the JS game as the player meets it: newGame(null, seed), then the nation pick (ui.js pick)
/// sets the player and the ai flags. Before the start-money fix (B600) the JS dump set the player before the warm-up,
/// which gave 69727f19... (seed 7) and 787897ad... (seed 11); the player-first path no longer matches the game.
/// </summary>
public sealed class NewGameMonthZeroTests
{
    [Theory]
    [InlineData(7, "c7589c9a3bbf6a77500c032615d4a2e79c56c5c1783c5317397a649b2b0db604")]
    [InlineData(11, "1690cb067b32be8274dad5bec9946e3409b1a1e1f343578a8f4058699db10cbf")]
    public void NewGameMatchesTheJsMonthZeroDump(int seed, string expected)
    {
        var state = State.NewGame(seed);

        Assert.Equal(0, state.T);
        Assert.Equal("SWI", state.Player);
        Assert.Equal(expected, Canon.Sha256(state.CoreText()));
    }
}
