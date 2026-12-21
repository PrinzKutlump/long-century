#nullable enable
using System.Collections.Generic;
using Xunit;

namespace LongCentury.Tests;

/// <summary>H4b (B323): widen the resume harness to three player/seed cases, 100 checks each.</summary>
public sealed class ResumeBroadTests
{
    private const int Checks = 100;

    private static void AssertNoDivergences(int seed, string player)
    {
        var results = ResumeTests.RunHarness(Checks, seed, player);
        Assert.Equal(Checks, results.Count);
        var divergences = results.FindAll(check => !check.Ok);
        var message = divergences.Count == 0
            ? ""
            : $"{divergences.Count} of {results.Count} checks diverged; first at month {divergences[0].Month}: {divergences[0].Detail}";
        Assert.True(divergences.Count == 0, message);
    }

    [Fact]
    public void FirstCaseResumesHundredChecksWithoutDivergence()
    {
        AssertNoDivergences(7, "GBR");
    }

    [Fact]
    public void SecondCaseResumesHundredChecksWithoutDivergence()
    {
        AssertNoDivergences(7, "CHI");
    }

    [Fact]
    public void ThirdCaseResumesHundredChecksWithoutDivergence()
    {
        AssertNoDivergences(11, "SWI");
    }
}
