#nullable enable
using System;
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;
using Xunit.Abstractions;

namespace LongCentury.Tests;

/// <summary>H4a (B322): save, load into a fresh state and continue month by month; report every check.</summary>
public sealed class ResumeTests(ITestOutputHelper output)
{
    public sealed record ResumeCheck(int Index, int Month, bool Ok, string Detail);

    public static List<ResumeCheck> RunHarness(int checks, int seed = 7, string player = "SWI")
    {
        var results = new List<ResumeCheck>();
        var uninterrupted = State.NewGame(seed, player);
        for (var i = 0; i < checks; i++)
        {
            var month = uninterrupted.T;
            var saved = Save.Serialize(uninterrupted, "resume", "Resume check");
            var resumed = Save.Deserialize(saved).State;
            if (resumed.CoreText() != uninterrupted.CoreText())
            {
                results.Add(new ResumeCheck(i, month, false, "loaded state differs before advancing"));
                continue;
            }
            var ownerBefore = JsObject.ProvinceOwnerVersion;
            Step(uninterrupted);
            Step(resumed);
            var expected = uninterrupted.CoreText();
            var actual = resumed.CoreText();
            results.Add(expected == actual
                ? new ResumeCheck(i, month, true, "ok")
                : new ResumeCheck(i, month, false, DescribeDiff(expected, actual)
                    + $"; owner counter {ownerBefore} before the step, {JsObject.ProvinceOwnerVersion} after"));
        }
        return results;
    }

    private static void Step(State state)
    {
        if (Js.Truthy(state.G.Get("card"))) Events.CardDefault(state);
        var month = state.T;
        var result = Turn.AdvanceCampaign(state, month, headless: true);
        if (result is null && state.T == month) Turn.Month(state, headless: true);
        Assert.Equal(month + 1, state.T);
    }

    public static string DescribeDiff(string expected, string actual)
    {
        var limit = Math.Min(expected.Length, actual.Length);
        var at = 0;
        while (at < limit && expected[at] == actual[at]) at++;
        var start = Math.Max(0, at - 30);
        var expectedPart = expected.Substring(start, Math.Min(80, expected.Length - start));
        var actualPart = actual.Substring(start, Math.Min(80, actual.Length - start));
        return $"nearest key \"{NearestKeyBefore(expected, at)}\" first difference at char {at}: expected [{expectedPart}] actual [{actualPart}]";
    }

    /// <summary>The last "key": written before position <paramref name="at"/> in the core text (the field the difference sits in).</summary>
    private static string NearestKeyBefore(string json, int at)
    {
        var prefix = json.Substring(0, Math.Min(json.Length, at + 1));
        var matches = System.Text.RegularExpressions.Regex.Matches(prefix, "\"([^\"]+)\":");
        return matches.Count == 0 ? "(root)" : matches[matches.Count - 1].Groups[1].Value;
    }

    [Fact]
    public void HarnessReportsDivergencesAndRunsOneHundredChecks()
    {
        var results = RunHarness(100);
        foreach (var check in results)
            output.WriteLine($"check {check.Index,3} month {check.Month,4}: {check.Detail}");
        Assert.Equal(100, results.Count);
        var divergences = results.FindAll(check => !check.Ok);
        var message = divergences.Count == 0
            ? ""
            : $"{divergences.Count} of {results.Count} checks diverged; first: {divergences[0].Detail}";
        Assert.True(divergences.Count == 0, message);
    }
}
