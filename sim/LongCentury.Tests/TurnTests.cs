#nullable enable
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
    public void IndiaConcessionUsesTheNationFlagAndAppliesOnlyToControlledProvinces()
    {
        var controlled = new JsObject { ["mil"] = .05 };
        var occupied = new JsObject { ["mil"] = 2.0 };
        var province = new JsObject
        {
            ["o"] = "TST", ["ctl"] = "TST",
            ["pops"] = new List<object?> { controlled },
        };
        var state = new State(new JsObject
        {
            ["t"] = 12.0,
            ["c"] = new JsObject
            {
                ["TST"] = new JsObject
                {
                    ["tag"] = "TST", ["indiaConcessionEnabled"] = true, ["indiaConcessionUntil"] = 13.0,
                },
            },
            ["prov"] = new JsObject
            {
                ["DEL"] = province,
                ["BOM"] = new JsObject
                {
                    ["o"] = "TST", ["ctl"] = "ALT",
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
    public void DisabledConcessionLeavesMilitancyUnchanged()
    {
        var group = new JsObject { ["mil"] = 2.0 };
        var state = new State(new JsObject
        {
            ["t"] = 12.0,
            ["c"] = new JsObject
            {
                ["TST"] = new JsObject
                {
                    ["tag"] = "TST", ["indiaConcessionEnabled"] = false, ["indiaConcessionUntil"] = 13.0,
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
}
