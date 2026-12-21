#nullable enable
using System;
using System.Linq;
using System.Reflection;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class DifficultyTests
{
    [Fact]
    public void FreshStateIsNormalAndUnknownValuesFallBackToNormal()
    {
        Assert.Equal("normal", Difficulty.Get(new State(new JsObject())));
        Assert.Equal("normal", Difficulty.Get(new State(new JsObject { ["difficulty"] = "insane" })));
    }

    [Theory]
    [InlineData("easy")]
    [InlineData("normal")]
    [InlineData("hard")]
    public void SetAndGetRoundTripEveryLevel(string level)
    {
        var state = new State(new JsObject());
        Difficulty.Set(state, level);
        Assert.Equal(level, Difficulty.Get(state));
    }

    [Fact]
    public void SetRejectsUnknownLevel()
    {
        var state = new State(new JsObject());
        Assert.Throws<ArgumentException>(() => Difficulty.Set(state, "insane"));
        Assert.Equal("normal", Difficulty.Get(state));
    }

    [Fact]
    public void HorizonMonthsAreStrictlyIncreasingEasyNormalHard()
    {
        var state = new State(new JsObject());
        var months = new int[Difficulty.Levels.Length];
        for (var i = 0; i < Difficulty.Levels.Length; i++)
        {
            Difficulty.Set(state, Difficulty.Levels[i]);
            months[i] = AiEvaluateSettings.Months(AiEvaluateSettings.Horizon(state));
        }
        Assert.Equal(new[] { 3, 12, 60 }, months);
        Assert.True(months[0] < months[1] && months[1] < months[2]);
    }

    [Fact]
    public void PublicMembersAreExactlyLevelsGetAndSet()
    {
        Assert.Equal(new[] { "easy", "normal", "hard" }, Difficulty.Levels);
        var names = typeof(Difficulty)
            .GetMembers(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Select(member => member.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(new[] { "Get", "Levels", "Set" }, names);
    }
}
