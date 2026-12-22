#nullable enable
using System;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B542: pin the current behaviour of the UI GameClock.</summary>
public sealed class GameClockTests
{
    [Fact]
    public void DefaultsToNormalSpeedAndPausedWithTheSpeedTable()
    {
        var clock = new GameClock();
        Assert.Equal(new[] { 0.0, 4.0, 2.0, 1.0 }, GameClock.SecondsPerMonth);
        Assert.Equal(1, clock.Speed);
        Assert.True(clock.Paused);
        Assert.Equal(0, clock.MonthsDue(100));
    }

    [Fact]
    public void SetSpeedAcceptsOneToThreeAndRejectsOthers()
    {
        var clock = new GameClock();
        clock.SetSpeed(2);
        Assert.Equal(2, clock.Speed);
        clock.SetSpeed(3);
        Assert.Equal(3, clock.Speed);
        clock.SetSpeed(1);
        Assert.Equal(1, clock.Speed);
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.SetSpeed(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.SetSpeed(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.SetSpeed(-1));
        Assert.Equal(1, clock.Speed);
    }

    [Fact]
    public void PauseResumeAndToggleOnlyChangeThePausedFlag()
    {
        var clock = new GameClock();
        clock.Resume();
        Assert.False(clock.Paused);
        clock.Pause();
        Assert.True(clock.Paused);
        clock.TogglePause();
        Assert.False(clock.Paused);
        clock.TogglePause();
        Assert.True(clock.Paused);
        clock.SetSpeed(3);
        Assert.Equal(3, clock.Speed);
        Assert.True(clock.Paused);
    }

    [Fact]
    public void MonthsDueUsesSpeedThresholdsAndCapsAtOneMonth()
    {
        var clock = new GameClock();
        clock.Resume();
        Assert.Equal(0, clock.MonthsDue(3.999));
        Assert.Equal(1, clock.MonthsDue(4));
        Assert.Equal(1, clock.MonthsDue(100));
        clock.SetSpeed(2);
        Assert.Equal(0, clock.MonthsDue(1.999));
        Assert.Equal(1, clock.MonthsDue(2));
        clock.SetSpeed(3);
        Assert.Equal(0, clock.MonthsDue(.999));
        Assert.Equal(1, clock.MonthsDue(1));
        Assert.Equal(1, clock.MonthsDue(50));
    }
}
