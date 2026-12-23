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

/// <summary>PLAY2a: the live campaign view carries the country sheet blocks without writing state.</summary>
public sealed class CampaignViewSheetsTests(ITestOutputHelper output)
{
    private static JsObject Fixture()
    {
        var path = Path.Join(Data.FindExportDir(AppContext.BaseDirectory), "..", "..",
            "godot", "tests", "fixtures", "campaign_view_seed7.json");
        return Assert.IsType<JsObject>(Canon.Parse(File.ReadAllText(path)));
    }

    [Fact]
    public void Trend_lists_the_players_yearly_history_and_leaves_gaps_out()
    {
        var state = State.NewGame(7);
        state.G["hist"] = new JsObject
        {
            ["n"] = new JsObject
            {
                [state.Player!] = new JsObject { ["pop"] = new List<object?> { null, 10.0, 11.0 } },
            },
        };
        var trend = (JsObject)new CommandBridge(state).View()["trend"]!;
        Assert.Equal(new List<object?> { 10.0, 11.0 }, (List<object?>)trend["pop"]!);
    }

    [Fact]
    public void NewGameViewPublishesFixtureBlocksAndLeavesStateUntouched()
    {
        var state = State.NewGame(7);
        var before = state.CoreText();
        var view = new CommandBridge(state).View();
        Assert.NotNull(view);
        Assert.Equal(before, state.CoreText());

        var fixture = Fixture();
        foreach (var name in new[] { "politics", "research", "construction", "military" })
        {
            var expected = Assert.IsType<JsObject>(fixture[name]);
            var actual = Assert.IsType<JsObject>(view![name]);
            Assert.Equal(expected.Keys.ToArray(), actual.Keys.ToArray());
        }

        var nation = Assert.IsType<JsObject>(view!["nation"]);
        var fixtureNation = Assert.IsType<JsObject>(fixture["nation"]);
        Assert.NotEmpty(nation.Keys);
        Assert.All(nation.Keys, key => Assert.True(fixtureNation.ContainsKey(key), key));

        var research = Assert.IsType<JsObject>(view["research"]);
        var fixtureResearch = Assert.IsType<JsObject>(fixture["research"]);
        var techs = Assert.IsType<List<object?>>(research["techs"]);
        var fixtureTechs = Assert.IsType<List<object?>>(fixtureResearch["techs"]);
        Assert.NotEmpty(techs);
        Assert.Equal(Assert.IsType<JsObject>(fixtureTechs[0]).Keys.ToArray(),
            Assert.IsType<JsObject>(techs[0]).Keys.ToArray());
    }

    [Fact]
    public void EditingTheCopiedNationDoesNotChangeTheState()
    {
        var state = State.NewGame(7);
        var before = state.CoreText();
        var view = new CommandBridge(state).View();
        Assert.NotNull(view);
        var tag = state.Player!;
        var country = Assert.IsType<JsObject>(state.Nations[tag]);
        var originalTreasury = Js.Num(country.Get("tr"));
        var originalVote = Js.Num(((JsObject)country.Get("reforms")!).Get("vote"));

        var nation = Assert.IsType<JsObject>(view!["nation"]);
        nation["tr"] = originalTreasury + 1000;
        ((JsObject)nation.Get("reforms")!)["vote"] = originalVote + 1;

        Assert.Equal(originalTreasury, Js.Num(country.Get("tr")));
        Assert.Equal(originalVote, Js.Num(((JsObject)country.Get("reforms")!).Get("vote")));
        Assert.Equal(before, state.CoreText());
    }

    [Fact]
    public void ViewBuildTimeAtMonthZeroAndAfter120Months()
    {
        var state = State.NewGame(7);
        var opening = Measure(state);
        for (var i = 0; i < 120; i++)
        {
            if (Js.Truthy(state.G.Get("card"))) Events.CardDefault(state);
            var month = state.T;
            if (state.Player is not null && Helpers.C(state, state.Player) is { } country && Js.Truthy(country.Get("alive")))
                Turn.AdvanceCampaign(state, month, headless: false);
            else
                Turn.Month(state, headless: true);
            Assert.Equal(month + 1, state.T);
        }
        var later = Measure(state);
        output.WriteLine($"view build milliseconds: month 0 {opening:F2}, after 120 months {later:F2}");
    }

    private static double Measure(State state)
    {
        const int samples = 10;
        Assert.NotNull(new CommandBridge(state).View());
        var start = Stopwatch.GetTimestamp();
        for (var i = 0; i < samples; i++) Assert.NotNull(new CommandBridge(state).View());
        return Stopwatch.GetElapsedTime(start).TotalMilliseconds / samples;
    }
}
