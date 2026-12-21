#nullable enable
using System;
using System.Collections.Generic;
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

    [Fact]
    public void AutoAdvancePlaysTwelveMonthsAndStopsOncePerCard()
    {
        var state = State.NewGame(7);
        var clock = new GameClock();
        clock.Resume();
        var monthsPlayed = 0;
        var stops = 0;
        var cards = 0;

        while (monthsPlayed < 12)
        {
            var month = state.T;
            var (advanced, card) = AutoStep(state, clock, 4.0);
            if (card)
            {
                stops++;
                cards++;
                Assert.True(clock.Paused);
                Assert.Equal(0, clock.MonthsDue(100.0));
                if (advanced)
                {
                    Assert.Equal(month + 1, state.T);
                    monthsPlayed++;
                }
                Events.CardDefault(state);
                Assert.False(Js.Truthy(state.G.Get("card")));
                clock.Resume();
                continue;
            }
            Assert.True(advanced);
            Assert.Equal(month + 1, state.T);
            monthsPlayed++;
        }

        var choices = state.G.Get("choices") as List<object?> ?? new List<object?>();
        Assert.Equal(12, monthsPlayed);
        Assert.Equal(cards, stops);
        Assert.Equal(stops, choices.Count);
    }

    private static (bool Advanced, bool Card) AutoStep(State state, GameClock clock, double elapsed)
    {
        if (Js.Truthy(state.G.Get("card")))
        {
            clock.Pause();
            return (false, true);
        }
        if (clock.MonthsDue(elapsed) == 0)
            return (false, false);
        var advanced = Turn.AdvanceCampaign(state, state.T, headless: false) is not null;
        var card = Js.Truthy(state.G.Get("card"));
        if (card) clock.Pause();
        return (advanced, card);
    }
}
