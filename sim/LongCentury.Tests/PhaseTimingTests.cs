#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using LongCentury.Sim;
using Xunit;
using Xunit.Abstractions;

namespace LongCentury.Tests;

/// <summary>SPD0 (B436): per-phase timing for the C# month from the 1936 checkpoint. Skipped without LC_CAMPAIGN_1936.</summary>
[Collection("Phase timing")]
public sealed class PhaseTimingTests(ITestOutputHelper output)
{
    // Pinned order from Turn.cs PhaseNames (H6). The two conditional phases run only in their months.
    private static readonly string[] PhaseNames =
    [
        "Diplomacy.PurgeWars",
        "EconCore.Month",
        "Society.Month",
        "Research.Month",
        "RunPendingPort(\"modMonth\")",
        "Politics.Month",
        "Diplomacy.Month",
        "ApplyIndiaConcessions(state)",
        "MilitaryPhase(state,",
        "Ai.AiMonth(state,",
        "Events.EventsMonth",
        "Buildings.GwMonth",
        "History.AiDecisionsMonth",
        "ProgrammeMonth.Run",
        "Society.AcceptCultures",
        "Money.HistYear",
        "RoundHouseholdState",
        "state.G[\"t\"] = month + 1.0",
    ];

    [Fact]
    public void MonthPhasesAreTimedInPinnedOrder()
    {
        var snapshotPath = Environment.GetEnvironmentVariable("LC_CAMPAIGN_1936");
        // The dedicated CI timing job supplies the full Node 22 checkpoint.
        if (snapshotPath is null) return;

        const int warmUp = 3;
        const int samples = 24;
        var state = State.FromCore(File.ReadAllText(snapshotPath));
        Assert.Equal(1200, state.T);

        for (var month = 0; month < warmUp; month++) Turn.Month(state, headless: true);

        var phaseSamples = PhaseNames.ToDictionary(name => name, _ => new List<double>());
        var monthTotals = new List<double>();
        var tracedTotals = new List<double>();
        for (var sample = 0; sample < samples; sample++)
        {
            var marks = new List<(string Name, long Ticks)>(18);
            var start = Stopwatch.GetTimestamp();
            Turn.PhaseTrace = name => marks.Add((name, Stopwatch.GetTimestamp()));
            try
            {
                Turn.Month(state, headless: true);
            }
            finally
            {
                Turn.PhaseTrace = null;
            }
            var end = Stopwatch.GetTimestamp();

            Assert.InRange(marks.Count, 16, 18);
            AssertPinnedSubsequence(marks.Select(m => m.Name).ToList());
            monthTotals.Add(Stopwatch.GetElapsedTime(start, end).TotalMilliseconds);
            tracedTotals.Add(Stopwatch.GetElapsedTime(marks[0].Ticks, end).TotalMilliseconds);
            for (var i = 0; i < marks.Count; i++)
            {
                var next = i + 1 < marks.Count ? marks[i + 1].Ticks : end;
                phaseSamples[marks[i].Name].Add(Stopwatch.GetElapsedTime(marks[i].Ticks, next).TotalMilliseconds);
            }
        }

        Assert.Equal(18, phaseSamples.Count);
        Assert.All(phaseSamples, pair => Assert.NotEmpty(pair.Value));
        var totalMedian = Median(tracedTotals);
        var monthMedian = Median(monthTotals);
        output.WriteLine(FormattableString.Invariant(
            $"Seed 7 month timing, months 1203-1226: {samples} samples, total median {totalMedian:F2} ms, whole-month median {monthMedian:F2} ms"));
        foreach (var name in PhaseNames)
        {
            var median = Median(phaseSamples[name]);
            var share = totalMedian > 0 ? 100 * median / totalMedian : 0;
            output.WriteLine(FormattableString.Invariant($"{name,-32} {median,8:F3} ms {share,5:F1}%"));
        }
        output.WriteLine(FormattableString.Invariant($"{"total",-32} {totalMedian,8:F3} ms 100.0%"));
        Assert.True(totalMedian <= monthMedian * 1.05,
            $"traced total {totalMedian:F2} ms exceeds whole-month median {monthMedian:F2} ms by more than 5%");
    }

    private static void AssertPinnedSubsequence(List<string> seen)
    {
        var index = 0;
        foreach (var name in seen)
        {
            while (index < PhaseNames.Length && PhaseNames[index] != name) index++;
            Assert.True(index < PhaseNames.Length, $"unexpected trace {name}");
            index++;
        }
    }

    private static double Median(List<double> values)
    {
        var sorted = values.OrderBy(v => v).ToList();
        var mid = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }
}
