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
        foreach (var name in new[] { "politics", "construction", "military" })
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
        Assert.All(fixtureResearch.Keys, key => Assert.True(research.ContainsKey(key), key));
        var techs = Assert.IsType<List<object?>>(research["techs"]);
        var fixtureTechs = Assert.IsType<List<object?>>(fixtureResearch["techs"]);
        Assert.NotEmpty(techs);
        Assert.All(Assert.IsType<JsObject>(fixtureTechs[0]).Keys,
            key => Assert.True(Assert.IsType<JsObject>(techs[0]).ContainsKey(key), key));
    }

    [Fact]
    public void ResearchReadyMatchesOrderInThreeStates()
    {
        var states = new List<State>();
        var idle = State.NewGame(7, "OTT");
        states.Add(idle);
        var running = State.NewGame(7, "OTT");
        var runningCountry = Helpers.C(running, "OTT")!;
        var rows = Tables.List("TECHS").Cast<JsObject>().ToList();
        var byId = rows.ToDictionary(r => Js.Str(r.Get("id")), r => r);
        var known = (JsObject)runningCountry["tech"]!;
        var pair = new List<string>();
        foreach (var second in rows)
        {
            var secondId = Js.Str(second.Get("id"));
            if (Js.Truthy(known.Get(secondId)) || !Research.Available(running, runningCountry, second)) continue;
            foreach (var parent in TechPrereqs.Of(secondId))
            {
                if (Js.Truthy(known.Get(parent)) || !byId.TryGetValue(parent, out var parentRow)
                    || !Research.Available(running, runningCountry, parentRow)) continue;
                if (Research.Ready(running, runningCountry, parent, Array.Empty<string>())
                    && Research.Ready(running, runningCountry, secondId, new[] { parent }))
                {
                    pair = [parent, secondId];
                    break;
                }
            }
            if (pair.Count == 2) break;
        }
        Assert.Equal(2, pair.Count);
        var current = rows.Select(r => Js.Str(r.Get("id")))
            .First(id => id != pair[0] && id != pair[1] && !Js.Truthy(known.Get(id)));
        runningCountry["res"] = current;
        runningCountry["resQ"] = new List<object?> { pair[0], pair[1] };
        states.Add(running);
        var later = State.NewGame(7, "OTT");
        later.G["t"] = 288.0;
        states.Add(later);
        foreach (var state in states)
        {
            var before = state.CoreText();
            var country = Helpers.C(state, "OTT")!;
            var research = Assert.IsType<JsObject>(new CommandBridge(state).View()!["research"]);
            Assert.Equal(before, state.CoreText());
            var techs = Assert.IsType<List<object?>>(research["techs"]).Cast<JsObject>().ToList();
            var readyCount = 0;
            foreach (var row in techs)
            {
                var id = Js.Str(row["id"]);
                var savedRes = country["res"];
                var savedQueue = country["resQ"];
                var order = Research.Order(state, country, new JsObject { ["tech"] = id }, true);
                var ok = Js.Truthy(order.Get("ok"));
                country["res"] = savedRes;
                country["resQ"] = savedQueue;
                Assert.Equal(ok, Assert.IsType<bool>(row["ready"]));
                if (!ok) continue;
                readyCount++;
                Assert.Empty(Assert.IsType<List<object?>>(row["missing"]));
            }
            Assert.True(readyCount > 0, $"state {states.IndexOf(state)} has no ready study");
            Assert.True(readyCount < techs.Count, $"state {states.IndexOf(state)} has all studies ready");
        }
    }

    [Fact]
    public void ResearchMissingListsUnknownParentName()
    {
        var state = State.NewGame(7, "OTT");
        var country = Helpers.C(state, "OTT")!;
        var known = (JsObject)country["tech"]!;
        var preview = (JsObject)new CommandBridge(state).View()!["research"]!;
        var rows = Assert.IsType<List<object?>>(preview["techs"]).Cast<JsObject>().ToList();
        var names = Tables.List("TECHS").Cast<JsObject>()
            .ToDictionary(r => Js.Str(r.Get("id")), r => r.Get("n"));
        var found = false;
        foreach (var row in rows)
        {
            var id = Js.Str(row["id"]);
            if (Js.Truthy(known.Get(id)))
            {
                Assert.Empty(Assert.IsType<List<object?>>(row["missing"]));
                continue;
            }
            var needed = TechPrereqs.Of(id).Where(p => !Js.Truthy(known.Get(p))).ToList();
            if (needed.Count != 1) continue;
            Assert.Equal(new List<object?> { names[needed[0]] },
                Assert.IsType<List<object?>>(row["missing"]));
            found = true;
            break;
        }
        Assert.True(found, "no study with one unknown parent");
    }

    [Fact]
    public void ResearchLeftMatchesRealMonths()
    {
        var idle = State.NewGame(7, "OTT");
        var idleResearch = Assert.IsType<JsObject>(new CommandBridge(idle).View()!["research"]);
        Assert.Null(idleResearch["left"]);
        var state = State.NewGame(7, "OTT");
        var country = Helpers.C(state, "OTT")!;
        var known = (JsObject)country["tech"]!;
        var row = Tables.List("TECHS").Cast<JsObject>().First(r =>
            !Js.Truthy(known.Get(Js.Str(r.Get("id"))))
            && Research.Ready(state, country, Js.Str(r.Get("id")), Array.Empty<string>()));
        var current = Js.Str(row.Get("id"));
        country["res"] = current;
        country["resQ"] = new List<object?>();
        var first = (JsObject)new CommandBridge(state).View()!["research"]!;
        var points = Assert.IsType<double>(first["points"]);
        Assert.True(points > 0);
        country["rp"] = Research.Cost(state, country, row) - points * 2.5;
        var research = Assert.IsType<JsObject>(new CommandBridge(state).View()!["research"]);
        var left = Assert.IsType<double>(research["left"]);
        Assert.Equal(3.0, left);
        for (var i = 0; i < (int)left - 1; i++) Research.Month(state);
        Assert.False(Js.Truthy(known.Get(current)), "study finished before left months");
        Research.Month(state);
        Assert.True(Js.Truthy(known.Get(current)), "study unfinished after left months");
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
    public void ConstructionLedgerKeepsRunningProjectsAndRecentCompletedWorks()
    {
        var state = State.NewGame(7);
        var player = state.Player!;
        var country = Helpers.C(state, player)!;
        var first = state.PList[0];
        var second = state.PList[1];
        var firstId = Js.Str(first.Get("id"));
        var secondId = Js.Str(second.Get("id"));
        state.G["t"] = 20.0;
        first["build"] = new List<object?> { new JsObject { ["k"] = "bld", ["ledgerId"] = 1.0 } };
        second["build"] = new List<object?>();
        country["completedWorks"] = new List<object?>
        {
            new JsObject { ["t"] = 17.0, ["province"] = firstId, ["kind"] = "school", ["orderId"] = 2.0,
                ["owner"] = player, ["paid"] = 80.0 },
            new JsObject { ["t"] = 7.0, ["province"] = firstId, ["kind"] = "school", ["orderId"] = 3.0,
                ["owner"] = player, ["paid"] = 40.0 },
            new JsObject { ["t"] = 19.0, ["province"] = firstId, ["kind"] = "school", ["orderId"] = 5.0,
                ["owner"] = player, ["paid"] = 70.0 },
        };
        state.G["constructionLedger"] = new JsObject
        {
            ["1"] = new JsObject { ["id"] = 1.0, ["province"] = firstId, ["status"] = "Under construction",
                ["orderId"] = null, ["paid"] = 10.0,
                ["payments"] = new List<object?> { new JsObject { ["m"] = 20.0, ["v"] = 4.0 } } },
            ["2"] = new JsObject { ["id"] = 2.0, ["province"] = firstId, ["status"] = "Completed",
                ["orderId"] = 2.0, ["paid"] = 80.0, ["payments"] = new List<object?>() },
            ["3"] = new JsObject { ["id"] = 3.0, ["province"] = firstId, ["status"] = "Completed",
                ["orderId"] = 3.0, ["paid"] = 40.0, ["payments"] = new List<object?>() },
            ["4"] = new JsObject { ["id"] = 4.0, ["province"] = firstId, ["status"] = "Canceled after transfer",
                ["orderId"] = null, ["paid"] = 15.0, ["payments"] = new List<object?>() },
            ["5"] = new JsObject { ["id"] = 5.0, ["province"] = secondId, ["status"] = "Completed",
                ["orderId"] = 5.0, ["paid"] = 70.0, ["payments"] = new List<object?>() },
        };

        var before = state.CoreText();
        var view = new CommandBridge(state).View();
        Assert.NotNull(view);
        Assert.Equal(before, state.CoreText());
        var construction = Assert.IsType<JsObject>(view!["construction"]);
        var ledger = Assert.IsType<JsObject>(construction["ledger"]);
        Assert.Equal(new[] { "1", "2" }, ledger.Keys.ToArray());
        var running = Assert.IsType<JsObject>(ledger["1"]);
        Assert.Equal("Under construction", running["status"]);
        var payments = Assert.IsType<List<object?>>(running["payments"]);
        Assert.Single(payments);
        Assert.Equal(20.0, Js.Num(Assert.IsType<JsObject>(payments[0]).Get("m")));
        Assert.Equal(80.0, Js.Num(Assert.IsType<JsObject>(ledger["2"]).Get("paid")));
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
