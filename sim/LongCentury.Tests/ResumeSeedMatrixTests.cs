#nullable enable
using Xunit;

namespace LongCentury.Tests;

/// <summary>OC-T11 (B478): resume harness on a seed and player matrix, 6 checks per pair.</summary>
public sealed class ResumeSeedMatrixTests
{
    private const int Checks = 6;

    [Theory]
    [InlineData(1, "SWI")]
    [InlineData(2, "SWI")]
    [InlineData(3, "SWI")]
    [InlineData(7, "GBR")]
    [InlineData(11, "FRA")]
    public void ResumeHarnessKeepsStateOnSeedMatrix(int seed, string player)
    {
        var results = ResumeTests.RunHarness(Checks, seed, player);
        Assert.Equal(Checks, results.Count);
        var divergences = results.FindAll(check => !check.Ok);
        var message = divergences.Count == 0
            ? ""
            : $"seed {seed} player {player}: {divergences.Count} of {results.Count} checks diverged; " +
              $"first at month {divergences[0].Month}: {divergences[0].Detail}";
        Assert.True(divergences.Count == 0, message);
    }
}
