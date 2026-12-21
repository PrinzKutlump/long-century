#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>H6 (B328): run one whole month of Turn.Month on seed 7 and check the traced phase calls run in the pinned order.</summary>
[Collection("TurnOrderMonth")]
public sealed class TurnOrderMonthTests
{
    // Same 18 calls, in the same order, as TurnOrderTests.NewOrder (DESIGN.md section 2.1 after H1b).
    private static readonly string[] PinnedOrder =
    {
        "Diplomacy.PurgeWars", "EconCore.Month", "Society.Month", "Research.Month",
        "RunPendingPort(\"modMonth\")", "Politics.Month", "Diplomacy.Month", "ApplyIndiaConcessions(state)",
        "MilitaryPhase(state,", "Ai.AiMonth(state,", "Events.EventsMonth", "Buildings.GwMonth",
        "History.AiDecisionsMonth", "ProgrammeMonth.Run", "Society.AcceptCultures", "Money.HistYear",
        "RoundHouseholdState", "state.G[\"t\"] = month + 1.0",
    };

    private const string AcceptCultures = "Society.AcceptCultures";
    private const string HistYear = "Money.HistYear";

    /// <summary>The calls a month with this month-of-year number runs: the two conditional calls only in their months.</summary>
    private static List<string> ExpectedFor(int month)
    {
        var expected = new List<string>(PinnedOrder);
        if (month % 12 != 6) expected.Remove(AcceptCultures);
        if (month % 12 != 0) expected.Remove(HistYear);
        return expected;
    }

    private static List<string> RunOneMonth(State state)
    {
        var trace = new List<string>();
        Turn.PhaseTrace = trace.Add;
        try
        {
            Turn.Month(state, headless: true);
        }
        finally
        {
            Turn.PhaseTrace = null;
        }
        return trace;
    }

    [Fact]
    public void WholeMonthRunsThePinnedOrderEndToEnd()
    {
        var state = State.NewGame(7);
        var month = state.T;

        var trace = RunOneMonth(state);

        Assert.Equal(ExpectedFor(month), trace);
        Assert.Equal(month + 1, state.T);
    }

    [Fact]
    public void SecondMonthGivesTheSameSequence()
    {
        var state = State.NewGame(7);
        var first = state.T;
        var firstTrace = RunOneMonth(state);

        var second = state.T;
        var secondTrace = RunOneMonth(state);

        Assert.Equal(first + 1, second);
        Assert.Equal(ExpectedFor(first), firstTrace);
        Assert.Equal(ExpectedFor(second), secondTrace);
        Assert.Equal(state.T, second + 1);
    }

    [Fact]
    public void ConditionalCallsRunExactlyInTheirMonthsOverTwelveMonths()
    {
        var state = State.NewGame(7);
        var start = state.T;
        for (var i = 0; i < 12; i++)
        {
            var month = state.T;
            var trace = RunOneMonth(state);

            Assert.Equal(month % 12 == 6, trace.Contains(AcceptCultures));
            Assert.Equal(month % 12 == 0, trace.Contains(HistYear));
            Assert.Equal(ExpectedFor(month), trace);
        }
        Assert.Equal(start + 12, state.T);
    }
}
