#nullable enable
using System;
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class TurnTests
{
    [Fact]
    public void AiDecisionsEnactAnEligibleEffectAndRollInReferenceOrder()
    {
        var reforms = new JsObject { ["parties"] = 0.0, ["press"] = 0.0, ["vote"] = 0.0, ["slavery"] = 2.0 };
        var country = new JsObject
        {
            ["tag"] = "TST", ["n"] = "Test nation", ["alive"] = true, ["ai"] = true,
            ["gov"] = "abs", ["civ"] = true, ["reforms"] = reforms, ["tech"] = new JsObject(),
        };
        var pop = new JsObject { ["mil"] = 3.0, ["id"] = new JsObject { ["LIB"] = .75, ["REA"] = .25 } };
        var state = new State(new JsObject
        {
            ["t"] = 0.0, ["seed"] = 7.0, ["log"] = new List<object?>(), ["msgs"] = new List<object?>(),
            ["c"] = new JsObject { ["TST"] = country, ["USR"] = new JsObject { ["alive"] = true, ["ai"] = false } },
            ["prov"] = new JsObject { ["A"] = new JsObject { ["o"] = "TST", ["pops"] = new List<object?> { pop } } },
        });

        History.AiDecisionsMonth(state);

        Assert.Equal("const", country["gov"]);
        Assert.Equal(12.0, country["elect"]);
        Assert.Equal(1.0, reforms["vote"]);
        Assert.Equal(1.875, pop["mil"]);
        Assert.Equal(1838683560.0, state.G["seed"]);
        var decisions = (JsObject)state.G["decDone"]!;
        Assert.Equal("const", Assert.Single((List<object?>)decisions["TST"]!));
        Assert.False(decisions.TryGetValue("USR", out _));
    }

    [Fact]
    public void IndiaConcessionAppliesOnlyToTheSignatoryAndControlledProvinces()
    {
        var controlled = new JsObject { ["mil"] = .05 };
        var occupied = new JsObject { ["mil"] = 2.0 };
        var province = new JsObject
        {
            ["o"] = "GBR", ["ctl"] = "GBR",
            ["pops"] = new List<object?> { controlled },
        };
        var state = new State(new JsObject
        {
            ["t"] = 12.0,
            ["c"] = new JsObject
            {
                ["GBR"] = new JsObject
                {
                    ["tag"] = "GBR", ["indiaConcessionUntil"] = 13.0,
                },
            },
            ["prov"] = new JsObject
            {
                ["DEL"] = province,
                ["BOM"] = new JsObject
                {
                    ["o"] = "GBR", ["ctl"] = "ALT",
                    ["pops"] = new List<object?> { occupied },
                },
            },
        });

        Turn.ApplyIndiaConcessions(state);

        Assert.Equal(0.0, controlled["mil"]);
        Assert.Equal(2.0, occupied["mil"]);

        state.G["t"] = 13.0;
        controlled["mil"] = 1.0;
        Turn.ApplyIndiaConcessions(state);
        Assert.Equal(1.0, controlled["mil"]);
    }

    [Fact]
    public void NonSignatoryConcessionLeavesMilitancyUnchanged()
    {
        var group = new JsObject { ["mil"] = 2.0 };
        var state = new State(new JsObject
        {
            ["t"] = 12.0,
            ["c"] = new JsObject
            {
                ["TST"] = new JsObject
                {
                    ["tag"] = "TST", ["indiaConcessionUntil"] = 13.0,
                },
            },
            ["prov"] = new JsObject
            {
                ["DEL"] = new JsObject
                {
                    ["o"] = "TST", ["ctl"] = "TST",
                    ["pops"] = new List<object?> { group },
                },
            },
        });

        Turn.ApplyIndiaConcessions(state);

        Assert.Equal(2.0, group["mil"]);
    }

    [Fact]
    public void TheMonthlyTurnExecutesAiOrdersWhenNoHandlerIsAttached()
    {
        var country = new JsObject
        {
            ["tag"] = "TST", ["alive"] = true, ["civ"] = true, ["tr"] = 100000.0,
            ["bp"] = new JsObject { ["timber"] = 10.0, ["cement"] = 10.0, ["steel"] = 10.0 },
        };
        var province = new JsObject
        {
            ["id"] = "A", ["o"] = "TST", ["ctl"] = "TST", ["rail"] = 0.0, ["build"] = new List<object?>(),
        };
        var state = new State(new JsObject
        {
            ["t"] = 0.0, ["c"] = new JsObject { ["TST"] = country }, ["prov"] = new JsObject { ["A"] = province },
        });

        var result = Turn.Order(state, country, new JsObject { ["kind"] = "rail", ["province"] = "A" });

        Assert.True(Js.Truthy(result.Get("ok")), Js.Str(result.Get("why")));
        Assert.Equal("rail", ((JsObject)Assert.Single((List<object?>)province["build"]!)).Get("k"));
    }

    [Fact]
    public void AdvanceCampaignStartsTheAgendaBeforeTheMonthAndClosesItAfter()
    {
        var country = new JsObject
        {
            ["tag"] = "SWI", ["n"] = "Switzerland", ["alive"] = true, ["civ"] = true,
            ["rel"] = new JsObject(), ["tech"] = new JsObject(), ["reforms"] = new JsObject(),
            ["stat"] = new JsObject(), ["tr"] = 1000.0, ["cap"] = "ZUR",
            ["war"] = new List<object?>(),
        };
        var province = new JsObject
        {
            ["id"] = "ZUR", ["n"] = "Zurich", ["o"] = "SWI", ["ctl"] = "SWI", ["col"] = 1.0,
            ["rail"] = 0.0, ["pop"] = 1000.0, ["build"] = new List<object?>(),
            ["pops"] = new List<object?>(), ["factories"] = new List<object?>(),
            ["core"] = new List<object?> { "SWI" },
        };
        var state = new State(new JsObject
        {
            ["t"] = 0.0, ["seed"] = 7.0, ["player"] = "SWI",
            ["log"] = new List<object?>(), ["msgs"] = new List<object?>(), ["price"] = new JsObject(),
            ["rank"] = new List<object?> { "SWI" },
            ["c"] = new JsObject { ["SWI"] = country },
            ["prov"] = new JsObject { ["ZUR"] = province },
        });

        var months = 0;
        Assert.Null(Turn.AdvanceCampaign(state, 1, () => months++));

        var advanced = Turn.AdvanceCampaign(state, 0, () =>
        {
            Assert.NotNull(state.G["agenda"]);
            Assert.NotNull(state.G["cabinetBase"]);
            months++;
            state.G["t"] = 1.0;
        });

        Assert.Equal(new Turn.AdvanceResult(false, false), advanced);
        Assert.Null(Turn.AdvanceCampaign(state, 0, () => months++));
        Assert.Equal(1, months);
        var agenda = Assert.IsType<JsObject>(state.G["agenda"]);
        Assert.Equal("SWI", agenda.Get("tag"));
        Assert.Equal(3, ((List<object?>)agenda["goals"]!).Count);
    }

    [Fact]
    public void IndiaConcessionWritesOnlyTheExpiryKey()
    {
        var province = new JsObject
        {
            ["id"] = "DEL", ["o"] = "GBR", ["ctl"] = "GBR",
            ["pops"] = new List<object?> { new JsObject { ["mil"] = 3.0 } },
        };
        var country = new JsObject
        {
            ["tag"] = "GBR", ["n"] = "Britain", ["alive"] = true, ["ai"] = true,
            ["tr"] = 1000.0, ["stat"] = new JsObject { ["inc"] = 100.0 },
        };
        var state = new State(new JsObject
        {
            ["t"] = 83.0, ["seed"] = 7.0, ["log"] = new List<object?>(), ["msgs"] = new List<object?>(),
            ["c"] = new JsObject { ["GBR"] = country },
            ["prov"] = new JsObject { ["DEL"] = province },
            ["regionalChoices"] = new JsObject { ["salt"] = "talk" },
        });

        var card = Events.EventChoiceBuilders["indiaTalks"](state)!;
        var option = (JsObject)((List<object?>)card["opts"]!)[0]!;
        ((Action)option["run"]!)();

        Assert.False(country.ContainsKey("indiaConcessionEnabled"));
        Assert.Equal(95.0, Js.Num(country.Get("indiaConcessionUntil")));
        Turn.ApplyIndiaConcessions(state);
        var group = (JsObject)((List<object?>)province["pops"]!)[0]!;
        Assert.Equal(2.9, Js.Num(group.Get("mil")), 3);
    }
}
