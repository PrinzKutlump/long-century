#nullable enable
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>#2200 (src/ui2.js 123-162): the goals and the score of 100, worked out as the old game did.</summary>
public sealed class ObjectivesTests
{
    [Theory]
    [InlineData("GBR", "g_gp:22,g_top:14,g_lit:12,g_ind:14,g_fed:10,g_pop:8,h_hold:10,h_navy:14,h_exp:10", 0)]
    [InlineData("USA", "g_gp:22,g_rank:14,g_lit:12,g_ind:14,g_fed:10,g_pop:8,h_sla:18,h_hold:14", 0)]
    [InlineData("PRU", "g_gp:22,g_rank:14,g_lit:12,g_ind:14,g_fed:10,g_pop:8,h_ger:26,h_hold:10", 10)]
    [InlineData("JAP", "g_gp:22,g_rank:14,g_lit:12,g_ind:14,g_fed:10,g_pop:8,h_exp:14,h_civ:18,h_hold:10", 7)]
    [InlineData("SWI", "g_gp:22,g_rank:14,g_lit:12,g_ind:14,g_fed:10,g_pop:8,h_hold:10,h_exp:10", 0)]
    public void StartingGoalsMatchTheOldGame(string tag, string ids, int score)
    {
        var state = State.NewGame(7, tag);
        Objectives.Begin(state);
        var before = state.CoreText();
        var goals = Objectives.List(state, Helpers.C(state, tag)!);
        Assert.Equal((ids, score, before), (string.Join(",", goals.Select(g => $"{g.Id}:{(int)g.Weight}")), Objectives.Score(goals), state.CoreText()));
    }

    [Fact] public void MonthsHeldSurviveASave()
    {
        var state = State.NewGame(7, "GBR");
        Objectives.Begin(state);
        Objectives.Month(state);
        Helpers.ProvsOf(state, "GBR")[^1]["o"] = "FRA";
        var loaded = Save.Deserialize(Save.Serialize(state, "m", "held")).State;
        Objectives.Begin(loaded);
        Objectives.Month(loaded);
        var goals = Objectives.List(loaded, Helpers.C(loaded, "GBR")!).ToDictionary(g => g.Id);
        Assert.Equal(((int?)2, true, (int?)1, false, 1.0 / 1200), (goals["g_top"].Held, goals["g_top"].OnTrack, goals["h_hold"].Held, goals["h_hold"].OnTrack, goals["h_hold"].Progress));
    }

    [Fact] public void ASaveWithoutGoalsStartsFromItsOwnMonth()
    {
        var state = State.NewGame(7, "GBR");
        state.G["t"] = 600.0;
        Objectives.Begin(state);
        for (var i = 0; i < 300; i++) Objectives.Month(state);
        Assert.Equal(.5, Objectives.List(state, Helpers.C(state, "GBR")!).First(g => g.Id == "g_gp").Progress);
    }

    [Fact] public void AReachedGoalIsReportedOnce()
    {
        var state = State.NewGame(7, "USA");
        ((JsObject)Helpers.C(state, "USA")!["reforms"]!)["slavery"] = 2.0; state.G["t"] = 5.0;
        Assert.Equal(new[] { "h_sla" }, Objectives.Month(state));
        Assert.Empty(Objectives.Month(state));
        Assert.Equal(5, Objectives.List(state, Helpers.C(state, "USA")!).First(g => g.Id == "h_sla").DoneMonth);
    }

    [Fact] public void ScoreCountsPartialProgress() => Assert.Equal(88, Objectives.Score([new("a", .5, 10, 0, 1), new("b", 1, 30, 0, 1)]));

    [Fact] public void NoPlayerStoresNothing()
    {
        var state = State.NewGame(7, null);
        Objectives.Begin(state);
        Assert.Empty(Objectives.Month(state)); Assert.False(state.G.ContainsKey("obj"));
    }
}
