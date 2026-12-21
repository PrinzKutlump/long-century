#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>JR1 (B447): C# native hash pins, checked with no node and no dist.</summary>
[Collection("Static event tables")]
public sealed class NativeHashPinTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    private static List<(int Seed, string Player, int Month, string Hash)> ReadPins()
    {
        var pins = new List<(int Seed, string Player, int Month, string Hash)>();
        var path = Path.Combine(Here(), "native-pins.txt");
        foreach (var raw in File.ReadAllLines(path))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;
            // Format: <sha256>  seed <n> player <tag|AI> month <m>
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            Assert.True(parts.Length == 7 && parts[1] == "seed" && parts[3] == "player" && parts[5] == "month",
                "bad native pin line: " + line);
            pins.Add((int.Parse(parts[2]), parts[4], int.Parse(parts[6]), parts[0]));
        }
        Assert.NotEmpty(pins);
        return pins;
    }

    [Theory]
    [InlineData(7, "SWI")]
    [InlineData(11, "AI")]
    public void NativeSimulationMatchesPinnedHashes(int seed, string player)
    {
        var pins = ReadPins().FindAll(pin => pin.Seed == seed && pin.Player == player);
        Assert.NotEmpty(pins);
        var wanted = new HashSet<int>();
        var lastMonth = 0;
        foreach (var pin in pins)
        {
            wanted.Add(pin.Month);
            if (pin.Month > lastMonth) lastMonth = pin.Month;
        }

        var state = State.NewGame(seed, player == "AI" ? null : player);
        var actual = new Dictionary<int, string>();
        var texts = new Dictionary<int, string>();
        for (var i = 0; i < lastMonth; i++)
        {
            if (Js.Truthy(state.G.Get("card"))) Events.CardDefault(state);
            var month = state.T;
            if (state.Player is not null && Helpers.C(state, state.Player) is { } country && Js.Truthy(country.Get("alive")))
                Turn.AdvanceCampaign(state, month, headless: false);
            else
                Turn.Month(state, headless: true);
            Assert.Equal(month + 1, state.T);
            if (!wanted.Contains(state.T)) continue;
            texts[state.T] = state.CoreText();
            actual[state.T] = Canon.Sha256(texts[state.T]);
        }

        var diffs = new List<string>();
        foreach (var pin in pins)
        {
            var got = actual[pin.Month];
            if (got != pin.Hash) diffs.Add($"month {pin.Month}: expected {pin.Hash} got {got}");
        }
        if (diffs.Count > 0) DumpTexts(seed, player, texts);
        // TS1 (B487): the typed pop copy built at the last pinned month must equal the JsObject pops.
        PopStore.Build(state);
        PopGroupsTests.AssertCopyMatchesJs(state);
        Assert.True(diffs.Count == 0, $"seed {seed} player {player}: " + string.Join("; ", diffs));
    }

    /// <summary>On a failed pin, writes each pinned month's core text so CI can upload it and the first differing field
    /// can be read by diffing against a JS dump. Folder: env PIN_ARTIFACT_DIR, else pin-artifacts under the working folder.</summary>
    private static void DumpTexts(int seed, string player, Dictionary<int, string> texts)
    {
        var dir = Environment.GetEnvironmentVariable("PIN_ARTIFACT_DIR");
        if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Directory.GetCurrentDirectory(), "pin-artifacts");
        Directory.CreateDirectory(dir);
        foreach (var (month, text) in texts)
            File.WriteAllText(Path.Combine(dir, $"core-seed{seed}-{player}-month{month}.txt"), text);
    }
}
