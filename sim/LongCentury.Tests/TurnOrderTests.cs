#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Xunit;

namespace LongCentury.Tests;

/// <summary>H1a (B310): pin the monthly phase order of docs/DESIGN.md section 2.1 against Turn.cs:64-139.</summary>
public sealed class TurnOrderTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
    private static string Root() => Path.GetFullPath(Path.Combine(Here(), "..", ".."));

    private static readonly string[] DesignPhases =
    {
        "Orders", "Demography", "Labour and production", "Markets and freight", "Settlement",
        "Society and politics", "Research", "Diplomacy", "War", "Events and programmes", "Close",
    };

    // The phase each top-level call in Turn.Month (Turn.cs:64-139) belongs to in DESIGN.md section 2.1.
    private static readonly Dictionary<string, string> PhaseOfCall = new()
    {
        ["Diplomacy.PurgeWars"] = "War",
        ["EconCore.Month"] = "Labour and production",
        ["Society.Month"] = "Demography",
        ["Research.Month"] = "Research",
        ["RunPendingPort(\"modMonth\")"] = "Society and politics",
        ["Politics.Month"] = "Society and politics",
        ["Events.EventsMonth"] = "Events and programmes",
        ["Buildings.GwMonth"] = "Events and programmes",
        ["History.AiDecisionsMonth"] = "Events and programmes",
        ["Diplomacy.Month"] = "Diplomacy",
        ["ApplyIndiaConcessions(state)"] = "Society and politics",
        ["MilitaryPhase(state,"] = "War",
        ["Ai.AiMonth(state,"] = "Orders",
        ["ProgrammeMonth.Run"] = "Events and programmes",
        ["Society.AcceptCultures"] = "Demography",
        ["Money.HistYear"] = "Close",
        ["RoundHouseholdState"] = "Close",
        ["state.G[\"t\"] = month + 1.0"] = "Close",
    };

    // The order played by the frozen JS reference before H1b moves war and events into the DESIGN.md 2.1 order.
    private static readonly string[] LegacyOrder =
    {
        "Diplomacy.PurgeWars", "EconCore.Month", "Society.Month", "Research.Month",
        "RunPendingPort(\"modMonth\")", "Politics.Month", "Events.EventsMonth", "Buildings.GwMonth",
        "History.AiDecisionsMonth", "Diplomacy.Month", "ApplyIndiaConcessions(state)", "MilitaryPhase(state,",
        "Ai.AiMonth(state,", "ProgrammeMonth.Run", "Society.AcceptCultures", "Money.HistYear",
        "RoundHouseholdState", "state.G[\"t\"] = month + 1.0",
    };

    [Fact]
    public void DesignSection21PinsTheElevenPhasesInOrder()
    {
        var lines = File.ReadAllLines(Path.Combine(Root(), "docs", "DESIGN.md"));
        var start = Array.FindIndex(lines, line => line.StartsWith("### 2.1 ", StringComparison.Ordinal));
        Assert.True(start >= 0, "DESIGN.md section 2.1 heading not found");
        var phases = new List<string>();
        foreach (var line in lines.Skip(start + 1))
        {
            if (line.StartsWith("| ", StringComparison.Ordinal))
            {
                var cells = line.Split('|').Select(cell => cell.Trim()).ToArray();
                if (cells.Length > 2 && int.TryParse(cells[1], out _)) phases.Add(cells[2]);
            }
            else if (phases.Count > 0) break;
        }
        Assert.Equal(DesignPhases, phases);
    }

    [Fact]
    public void TurnMonthOrderIsPinnedAgainstDesignSection21()
    {
        var turn = File.ReadAllLines(Path.Combine(Root(), "sim", "LongCentury.Sim", "Turn.cs"));
        Assert.True(turn.Length >= 139, "Turn.cs is shorter than lines 64-139");
        var range = string.Join("\n", turn.Skip(63).Take(139 - 63));

        var actual = new List<(int Index, string Call)>();
        foreach (var call in PhaseOfCall.Keys)
        {
            var index = range.IndexOf(call, StringComparison.Ordinal);
            Assert.True(index >= 0, "Turn.cs:64-139 is missing " + call);
            Assert.Equal(index, range.LastIndexOf(call, StringComparison.Ordinal));
            actual.Add((index, call));
        }
        var order = actual.OrderBy(entry => entry.Index).Select(entry => entry.Call).ToArray();

        foreach (var call in order)
            Assert.Contains(PhaseOfCall[call], DesignPhases);

        if (order.SequenceEqual(LegacyOrder)) return;

        // After H1b the source follows DESIGN.md 2.1: research, diplomacy, war, then events and programmes, then close.
        var at = order.Select((call, index) => (call, index)).ToDictionary(entry => entry.call, entry => entry.index);
        var research = at["Research.Month"];
        var diplomacy = at["Diplomacy.Month"];
        var war = at["MilitaryPhase(state,"];
        Assert.True(research < diplomacy && diplomacy < war, "research, diplomacy and war are out of DESIGN.md 2.1 order");
        foreach (var events in new[] { "Events.EventsMonth", "Buildings.GwMonth", "History.AiDecisionsMonth", "ProgrammeMonth.Run" })
            Assert.True(war < at[events], events + " must run after war (DESIGN.md 2.1 phases 9 and 10)");
        var close = new[] { "Money.HistYear", "RoundHouseholdState", "state.G[\"t\"] = month + 1.0" };
        Assert.Equal(order.Length - close.Length, at[close[0]]);
        Assert.True(at[close[0]] < at[close[1]] && at[close[1]] < at[close[2]], "close phase must run last");
    }
}
