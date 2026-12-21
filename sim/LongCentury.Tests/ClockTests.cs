#nullable enable
using System;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class ClockTests
{
    [Fact]
    public void DefaultIsSpeedOneAndPaused()
    {
        var clock = new GameClock();
        Assert.Equal(1, clock.Speed);
        Assert.True(clock.Paused);
        Assert.Equal(0, clock.MonthsDue(100.0));
    }

    [Fact]
    public void SetSpeedThreeThenResumeGivesOneMonthAtOneSecond()
    {
        var clock = new GameClock();
        clock.SetSpeed(3);
        clock.Resume();
        Assert.Equal(1, clock.MonthsDue(1.0));
        Assert.Equal(0, clock.MonthsDue(0.9));
    }

    [Fact]
    public void PausedAlwaysGivesZero()
    {
        var clock = new GameClock();
        clock.SetSpeed(3);
        clock.Pause();
        Assert.Equal(0, clock.MonthsDue(100.0));
        clock.Resume();
        clock.TogglePause();
        Assert.True(clock.Paused);
        Assert.Equal(0, clock.MonthsDue(100.0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void InvalidSpeedThrows(int speed)
    {
        var clock = new GameClock();
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.SetSpeed(speed));
        Assert.Equal(1, clock.Speed);
        Assert.True(clock.Paused);
    }

    [Fact]
    public void MonthsDueIsCappedAtOne()
    {
        var clock = new GameClock();
        clock.SetSpeed(3);
        clock.Resume();
        Assert.Equal(1, clock.MonthsDue(100.0));
    }
}
