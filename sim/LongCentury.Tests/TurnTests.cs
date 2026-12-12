#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class TurnTests
{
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
