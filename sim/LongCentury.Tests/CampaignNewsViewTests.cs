#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-CampaignNewsView (B513): pins the dispatch/chronicle projection in CampaignNewsView.</summary>
public sealed class CampaignNewsViewTests
{
    private static State StateWith(JsObject g) => State.FromCore(Canon.Write(g));

    [Fact]
    public void PopulateProjectsDecisionCardFieldsAndOptions()
    {
        var state = StateWith(new JsObject
        {
            ["t"] = 48.0,
            ["card"] = new JsObject
            {
                ["title"] = "A decree",
                ["t"] = 48.0,
                ["txt"] = "The text",
                ["history"] = "Earlier",
                ["opts"] = new List<object?>
                {
                    new JsObject { ["k"] = "yes", ["label"] = "Accept", ["txt"] = "Do it" },
                    new JsObject { ["k"] = "no", ["label"] = "Refuse" },
                    "not an option",
                },
            },
        });
        var view = new JsObject();
        CampaignNewsView.Populate(state, view);
        var decision = (JsObject)view["decision"]!;
        Assert.Equal("A decree", Js.Str(decision.Get("title")));
        Assert.Equal(48.0, Js.Num(decision.Get("month")), 10);
        Assert.Equal("The text", Js.Str(decision.Get("txt")));
        Assert.Equal("Earlier", Js.Str(decision.Get("history")));
        var options = (List<object?>)decision["opts"]!;
        Assert.Equal(2, options.Count);
        var first = (JsObject)options[0]!;
        Assert.Equal("yes", Js.Str(first.Get("k")));
        Assert.Equal("Accept", Js.Str(first.Get("label")));
        Assert.Equal("Do it", Js.Str(first.Get("txt")));
        var second = (JsObject)options[1]!;
        Assert.Equal("no", Js.Str(second.Get("k")));
        Assert.Equal("", Js.Str(second.Get("txt")));
    }

    [Fact]
    public void PopulateClearsAllFourFieldsWhenSourcesAreMissing()
    {
        var state = StateWith(new JsObject { ["t"] = 0.0 });
        var view = new JsObject
        {
            ["decision"] = new JsObject { ["title"] = "stale" },
            ["reports"] = new List<object?> { "stale" },
            ["battles"] = new List<object?> { "stale" },
            ["ledger"] = new List<object?> { "stale" },
        };
        CampaignNewsView.Populate(state, view);
        Assert.Null(view["decision"]);
        Assert.Empty((List<object?>)view["reports"]!);
        Assert.Empty((List<object?>)view["battles"]!);
        Assert.Empty((List<object?>)view["ledger"]!);
    }

    [Fact]
    public void PopulateCopiesMessagesInStoredOrderAndSkipsNonObjects()
    {
        var state = StateWith(new JsObject
        {
            ["t"] = 1.0,
            ["msgs"] = new List<object?>
            {
                new JsObject { ["t"] = 12.0, ["cat"] = "war", ["txt"] = "First" },
                "ignored",
                new JsObject { ["t"] = 13.0, ["cat"] = "economy", ["txt"] = "Second" },
            },
        });
        var view = new JsObject();
        CampaignNewsView.Populate(state, view);
        var reports = (List<object?>)view["reports"]!;
        Assert.Equal(2, reports.Count);
        var first = (JsObject)reports[0]!;
        Assert.Equal(new[] { "month", "category", "text" }, first.Keys);
        Assert.Equal(12.0, Js.Num(first.Get("month")), 10);
        Assert.Equal("war", Js.Str(first.Get("category")));
        Assert.Equal("First", Js.Str(first.Get("text")));
        var second = (JsObject)reports[1]!;
        Assert.Equal(13.0, Js.Num(second.Get("month")), 10);
        Assert.Equal("economy", Js.Str(second.Get("category")));
        Assert.Equal("Second", Js.Str(second.Get("text")));
    }

    [Fact]
    public void PopulateCopiesBattlesAndResolvesNationNames()
    {
        var state = StateWith(new JsObject
        {
            ["t"] = 5.0,
            ["c"] = new JsObject
            {
                ["aaa"] = new JsObject { ["tag"] = "aaa", ["n"] = "Alpha" },
                ["bbb"] = new JsObject { ["tag"] = "bbb", ["n"] = "Beta" },
            },
            ["battles"] = new List<object?>
            {
                "ignored",
                new JsObject { ["n"] = "Border field", ["w"] = "aaa", ["l"] = "bbb", ["la"] = 1200.0, ["ld"] = 900.0 },
                new JsObject { ["n"] = "Unknown foe", ["w"] = "ccc", ["l"] = "bbb", ["la"] = 5.0, ["ld"] = 7.0 },
            },
        });
        var view = new JsObject();
        CampaignNewsView.Populate(state, view);
        var battles = (List<object?>)view["battles"]!;
        Assert.Equal(2, battles.Count);
        var first = (JsObject)battles[0]!;
        Assert.Equal("Border field", Js.Str(first.Get("name")));
        Assert.Equal("Alpha", Js.Str(first.Get("winner")));
        Assert.Equal("Beta", Js.Str(first.Get("loser")));
        Assert.Equal(1200.0, Js.Num(first.Get("winner_losses")), 10);
        Assert.Equal(900.0, Js.Num(first.Get("loser_losses")), 10);
        var second = (JsObject)battles[1]!;
        Assert.Equal("ccc", Js.Str(second.Get("winner")));
        Assert.Equal("Beta", Js.Str(second.Get("loser")));
    }

    [Fact]
    public void PopulateBuildsLedgerByRankIndexAndSkipsUnknownTags()
    {
        var state = StateWith(new JsObject
        {
            ["t"] = 9.0,
            ["c"] = new JsObject
            {
                ["aaa"] = new JsObject { ["tag"] = "aaa", ["n"] = "Alpha" },
                ["bbb"] = new JsObject { ["tag"] = "bbb", ["n"] = "Beta" },
            },
            ["rank"] = new List<object?> { "aaa", "missing", 7.0, "bbb" },
        });
        var view = new JsObject();
        CampaignNewsView.Populate(state, view);
        var ledger = (List<object?>)view["ledger"]!;
        Assert.Equal(2, ledger.Count);
        var first = (JsObject)ledger[0]!;
        Assert.Equal(new[] { "tag", "name", "rank" }, first.Keys);
        Assert.Equal("aaa", Js.Str(first.Get("tag")));
        Assert.Equal("Alpha", Js.Str(first.Get("name")));
        Assert.Equal(1.0, Js.Num(first.Get("rank")), 10);
        var second = (JsObject)ledger[1]!;
        Assert.Equal("bbb", Js.Str(second.Get("tag")));
        Assert.Equal("Beta", Js.Str(second.Get("name")));
        Assert.Equal(4.0, Js.Num(second.Get("rank")), 10);
    }

    private static JsObject Line(double t, string cat, string txt) => new() { ["t"] = t, ["cat"] = cat, ["txt"] = txt };

    private static State Campaign(List<object?> msgs) => StateWith(new JsObject
    {
        ["t"] = 48.0,
        ["player"] = "aaa",
        ["c"] = new JsObject
        {
            ["aaa"] = new JsObject { ["tag"] = "aaa", ["n"] = "Alpha" },
            ["bbb"] = new JsObject { ["tag"] = "bbb", ["n"] = "Beta" },
        },
        ["wars"] = new List<object?> { new JsObject { ["a"] = "bbb", ["d"] = "aaa" } },
        ["msgs"] = msgs,
        ["log"] = new List<object?>
        {
            new JsObject { ["t"] = 5.0, ["txt"] = "Alpha · A decree: Accept." },
            new JsObject { ["t"] = 3.0, ["txt"] = "Alpha completes a canal." },
        },
        ["choices"] = new List<object?> { new JsObject { ["t"] = 5.0, ["title"] = "A decree", ["label"] = "Accept" } },
    });

    private static List<string> Stories(JsObject view) =>
        ((List<object?>)((JsObject)view["paper"]!)["stories"]!).Select(s => Js.Str(((JsObject)s!).Get("text"))).ToList();

    [Fact]
    public void PaperTakesThreeStoriesOfTheLastMonthByWeight()
    {
        var view = new JsObject();
        CampaignNewsView.Populate(Campaign(new List<object?>
        {
            Line(47, "science", "Beta studies."),
            Line(47, "politics", "Beta votes."),
            Line(47, "war", "Beta mobilizes."),
            Line(47, "politics", "A decision awaits: something."),
            Line(47, "diplomacy", "Beta courts Alpha."),
            Line(20, "war", "Alpha fought long ago."),
        }), view);
        Assert.Equal(new[] { "Beta courts Alpha.", "Beta mobilizes.", "Beta votes." }, Stories(view));
        var paper = (JsObject)view["paper"]!;
        Assert.Equal("Alpha", Js.Str(paper.Get("masthead")));
        Assert.Equal(new object?[] { "Beta" }, (List<object?>)paper["enemies"]!);
    }

    [Fact]
    public void PaperIsEmptyInAQuietMonthAndStoryKeepsYourOwnRecords()
    {
        var view = new JsObject();
        CampaignNewsView.Populate(Campaign(new List<object?>
        {
            Line(20, "war", "Beta declares war on Alpha."),
            Line(20, "war", "Beta declares war on Gamma."),
        }), view);
        Assert.Empty(Stories(view));
        var story = ((List<object?>)view["story"]!).Select(r => Js.Str(((JsObject)r!).Get("title"))).ToList();
        Assert.Equal(new[] { "Beta declares war on Alpha.", "A decree", "Alpha completes a canal." }, story);
    }
}
