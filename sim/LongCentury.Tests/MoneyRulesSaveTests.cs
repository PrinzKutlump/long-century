#nullable enable
using System;
using System.IO;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>P3 (#2243): the new money fields (brokeUntil, works) survive a save and continue exactly.</summary>
public sealed class MoneyRulesSaveTests
{
    [Fact]
    public void MoneyFieldsSurviveSaveAndContinueTheSame()
    {
        var state = State.NewGame(7);
        for (var i = 0; i < 240; i++) Turn.Month(state);
        var player = (JsObject)state.Nations[state.Player!]!;
        player["works"] = 0.2;
        player["brokeUntil"] = state.T + 24.0;
        var bytes = Save.Serialize(state, "p3-money", "P3 money");
        var loaded = Save.Deserialize(bytes).State;
        Assert.Equal(Save.ComputeHash(state), Save.ComputeHash(loaded));
        for (var i = 0; i < 24; i++)
        {
            Turn.Month(state);
            Turn.Month(loaded);
        }
        Assert.Equal(Save.ComputeHash(state), Save.ComputeHash(loaded));
        var again = (JsObject)loaded.Nations[loaded.Player!]!;
        Assert.Equal(0.2, Js.Num(again["works"]), 10);
    }

    [Fact]
    public void SaveWithoutTheNewFieldsLoadsWithDefaults()
    {
        var state = State.NewGame(7);
        for (var i = 0; i < 240; i++) Turn.Month(state);
        var player = (JsObject)state.Nations[state.Player!]!;
        player.Remove("works");
        player.Remove("brokeUntil");
        var loaded = Save.Deserialize(Save.Serialize(state, "p3-old", "P3 old")).State;
        for (var i = 0; i < 24; i++) Turn.Month(loaded);
        var p = (JsObject)loaded.Nations[loaded.Player!]!;
        Assert.Equal(0.15, MoneyRules.WorksShare(p), 10);
        Assert.False(MoneyRules.Broke(loaded, p));
    }
}
