#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class AiEvaluateSettingsTests
{
    private static State StateWith(string? difficulty)
    {
        var g = new JsObject();
        if (difficulty != null) g["difficulty"] = difficulty;
        return new State(g);
    }

    [Theory]
    [InlineData("easy", "short")]
    [InlineData("normal", "medium")]
    [InlineData("hard", "long")]
    public void HorizonFollowsDifficulty(string difficulty, string expected)
    {
        Assert.Equal(expected, AiEvaluateSettings.Horizon(StateWith(difficulty)));
    }

    [Fact]
    public void MissingDifficultyActsAsNormal()
    {
        Assert.Equal("medium", AiEvaluateSettings.Horizon(StateWith(null)));
    }

    [Theory]
    [InlineData("brutal")]
    [InlineData("HARD")]
    public void UnknownDifficultyActsAsNormal(string difficulty)
    {
        Assert.Equal("medium", AiEvaluateSettings.Horizon(StateWith(difficulty)));
    }

    [Fact]
    public void MonthsPerHorizonAreThreeTwelveSixty()
    {
        Assert.Equal(3, AiEvaluateSettings.Months("short"));
        Assert.Equal(12, AiEvaluateSettings.Months("medium"));
        Assert.Equal(60, AiEvaluateSettings.Months("long"));
        Assert.Equal(3, AiEvaluateSettings.Months(AiEvaluateSettings.Horizon(StateWith("easy"))));
        Assert.Equal(12, AiEvaluateSettings.Months(AiEvaluateSettings.Horizon(StateWith("normal"))));
        Assert.Equal(60, AiEvaluateSettings.Months(AiEvaluateSettings.Horizon(StateWith("hard"))));
    }

    [Fact]
    public void EveryGovernmentTypeHasTheFiveMetricWeights()
    {
        var governments = (JsObject)Tables.Get("GOVS");
        var expected = new Dictionary<string, double[]>
        {
            ["abs"] = [1.0, 0.4, 1.2, 1.0, 0.8],
            ["const"] = [1.0, 0.7, 1.0, 0.8, 0.8],
            ["dem"] = [1.0, 1.2, 0.9, 0.6, 0.6],
            ["pres"] = [1.0, 0.6, 1.0, 0.9, 1.0],
            ["prol"] = [0.8, 1.0, 0.8, 1.0, 0.8],
            ["fasc"] = [0.8, 0.3, 0.8, 1.0, 1.4],
        };
        foreach (var (govId, _) in governments)
        {
            Assert.True(expected.ContainsKey(govId), "GOVS id has no expected weights: " + govId);
            var weights = AiEvaluateSettings.Weights(govId);
            Assert.Equal(new[] { "money", "welfare", "legitimacy", "autonomy", "prestige" }, weights.Keys);
            Assert.Equal(expected[govId], new[]
            {
                weights["money"], weights["welfare"], weights["legitimacy"], weights["autonomy"], weights["prestige"],
            });
        }
        foreach (var govId in expected.Keys)
            Assert.True(governments.ContainsKey(govId), "Weight row is not a GOVS id: " + govId);
    }

    [Fact]
    public void UnitRulesScaleIncomeByTwelveAndIndexPointsByOneHundred()
    {
        var country = new JsObject { ["stat"] = new JsObject { ["inc"] = 500.0 } };
        Assert.Equal(6000.0, AiEvaluateSettings.MoneyUnit(country));
        Assert.Equal(0.0, AiEvaluateSettings.MoneyUnit(new JsObject()));
        Assert.Equal(2.5, AiEvaluateSettings.IndexUnit(250.0));
        Assert.Equal(0.25, AiEvaluateSettings.IndexUnit(25.0));
    }
}
