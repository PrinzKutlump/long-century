#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Xunit;

namespace LongCentury.Tests;

/// <summary>H1a (B310), H1b (B311): pin the monthly phase order of docs/DESIGN.md section 2.1 against Turn.Month.</summary>
public sealed class TurnOrderTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
    private static string Root() => Path.GetFullPath(Path.Combine(Here(), "..", ".."));

    private static readonly string[] DesignPhases =
    {
        "Orders", "Demography", "Labour and production", "Markets and freight", "Settlement",
        "Society and politics", "Research", "Diplomacy", "War", "Events and programmes", "Close",
    };

    // The phase each top-level call in Turn.Month belongs to in DESIGN.md section 2.1.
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

    // DESIGN.md 2.1 order after H1b.
    private static readonly string[] NewOrder =
    {
        "Diplomacy.PurgeWars", "EconCore.Month", "Society.Month", "Research.Month",
        "RunPendingPort(\"modMonth\")", "Politics.Month", "Diplomacy.Month", "ApplyIndiaConcessions(state)",
        "MilitaryPhase(state,", "Ai.AiMonth(state,", "Events.EventsMonth", "Buildings.GwMonth",
        "History.AiDecisionsMonth", "ProgrammeMonth.Run", "Society.AcceptCultures", "Money.HistYear",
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
        var start = Array.FindIndex(turn, line => line.Contains("public static void Month(", StringComparison.Ordinal));
        Assert.True(start >= 0, "Turn.Month not found");
        var end = Array.FindIndex(turn, start, line => line.Contains("state.G[\"t\"] = month + 1.0", StringComparison.Ordinal));
        Assert.True(end >= start, "Turn.Month close line not found");
        var range = string.Join("\n", turn.Skip(start).Take(end - start + 1));

        var actual = new List<(int Index, string Call)>();
        foreach (var call in PhaseOfCall.Keys)
        {
            var index = range.IndexOf(call, StringComparison.Ordinal);
            Assert.True(index >= 0, "Turn.Month is missing " + call);
            Assert.Equal(index, range.LastIndexOf(call, StringComparison.Ordinal));
            actual.Add((index, call));
        }
        var order = actual.OrderBy(entry => entry.Index).Select(entry => entry.Call).ToArray();
        Assert.Equal(NewOrder, order);
    }
}
