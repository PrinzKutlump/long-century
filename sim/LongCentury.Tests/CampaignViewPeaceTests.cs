#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>
/// Ticket #2183: the campaign view carries, under "peace", every open war the player is in, with the war score, the
/// terms that can be asked, their cost and whether the enemy would accept. Data only; building it changes nothing.
/// </summary>
public sealed class CampaignViewPeaceTests
{
    [Fact]
    public void AttackerSeesBothRefusalsAndTheJudgementForEachTerm()
    {
        var (state, war, _, _) = MakeWar("humble", -10);
        var entry = Entry(View(state), "w900");
        Assert.Equal(1.0, Js.Num(entry.Get("side")));
        Assert.Equal(-10.0, Js.Num(entry.Get("score")));
        var white = (JsObject)entry["white"]!;
        Assert.False(Js.Truthy(white.Get("ok")));
        Assert.Equal("They think they are winning.", Js.Str(white.Get("why")));
        var enforce = (JsObject)entry["enforce"]!;
        Assert.False(Js.Truthy(enforce.Get("ok")));
        Assert.Equal("They refuse: we need war score 20, we have -10.", Js.Str(enforce.Get("why")));
        var hum = Term(entry, "hum");
        Assert.Equal(12.0, Js.Num(hum.Get("cost")));
        Assert.False(Js.Truthy(hum.Get("ok")));
        Assert.Equal("We have 0 war score; these terms cost 12.", Js.Str(hum.Get("why")));
        // The "concede" order is not offered on the peace page.
        Assert.DoesNotContain((List<object?>)entry["terms"]!, t => Js.Str(((JsObject)t!).Get("key")) == "concede");
    }

    [Fact]
    public void DefenderSeesNoEnforceAnswerAndNoGoalTerm()
    {
        var (state, war, att, def) = MakeWar("humble", 10);
        SwapSides(war, att, def);
        var entry = Entry(View(state), "w900");
        Assert.Equal(2.0, Js.Num(entry.Get("side")));
        Assert.Equal(-10.0, Js.Num(entry.Get("score")));
        Assert.Null(entry["enforce"]);
        Assert.DoesNotContain((List<object?>)entry["terms"]!, t => Js.Str(((JsObject)t!).Get("key")) == "goal");
        var white = (JsObject)entry["white"]!;
        Assert.False(Js.Truthy(white.Get("ok")));
        Assert.Equal("The attacker refuses peace in the first 12 months of a war unless it is losing.", Js.Str(white.Get("why")));
    }

    [Fact]
    public void DefenderWhoIsWinningIsOfferedWhitePeace()
    {
        var (state, war, att, def) = MakeWar("humble", -10);
        SwapSides(war, att, def);
        var entry = Entry(View(state), "w900");
        Assert.Equal(10.0, Js.Num(entry.Get("score")));
        var white = (JsObject)entry["white"]!;
        Assert.True(Js.Truthy(white.Get("ok")));
        Assert.Equal("", Js.Str(white.Get("why")));
    }

    [Fact]
    public void AttackerAtFullScoreSeesEnforceAndOneTermAccepted()
    {
        var (state, war, _, def) = MakeWar("humble", 100);
        Country(state, def)["we"] = 0.0;
        var entry = Entry(View(state), "w900");
        var enforce = (JsObject)entry["enforce"]!;
        Assert.True(Js.Truthy(enforce.Get("ok")));
        Assert.Equal("", Js.Str(enforce.Get("why")));
        Assert.Equal("goal", Js.Str(((JsObject)((List<object?>)entry["terms"]!)[0]!).Get("key")));
        var hum = Term(entry, "hum");
        Assert.True(Js.Truthy(hum.Get("ok")));
        Assert.EndsWith(" would accept.", Js.Str(hum.Get("why")));
    }

    [Fact]
    public void WithoutAWarThePeaceListIsEmpty()
    {
        var state = State.NewGame(7);
        var peace = (List<object?>)((JsObject)new CommandBridge(state).View()!)["peace"]!;
        Assert.Empty(peace);
    }

    [Fact]
    public void BuildingTheViewChangesNothing()
    {
        var (state, war, _, _) = MakeWar("humble", -10);
        var before = state.CoreText();
        var view = (JsObject)new CommandBridge(state).View()!;
        Assert.Equal(before, state.CoreText());
        Assert.Contains(war, (List<object?>)state.G["wars"]!);
        Assert.NotEmpty((List<object?>)view["peace"]!);
    }

    private static JsObject View(State state) => (JsObject)new CommandBridge(state).View()!;

    private static JsObject Entry(JsObject view, string id) =>
        ((List<object?>)view["peace"]!).Cast<JsObject>().First(entry => Js.Str(entry.Get("war")) == id);

    private static JsObject Term(JsObject entry, string key) =>
        ((List<object?>)entry["terms"]!).Cast<JsObject>().First(term => Js.Str(term.Get("key")) == key);

    /// <summary>As EarlyWhitePeaceIsRefusedByAttackerUnlessLosing: the player becomes the defender of the same war.</summary>
    private static void SwapSides(JsObject war, string att, string def)
    {
        war["att"] = new List<object?> { def };
        war["def"] = new List<object?> { att };
    }

    private static JsObject Country(State state, string tag) => (JsObject)state.Nations[tag]!;

    private static string FirstAlive(State state, string except) => state.Nations.Keys.First(tag =>
        tag != except && Js.Truthy(Country(state, tag).Get("alive")));

    private static (State State, JsObject War, string Att, string Def) MakeWar(
        string goalKey = "humble", double ws = 0, bool ai = false)
    {
        var state = ai ? State.NewGame(7, null) : State.NewGame(7);
        var att = state.Player ?? FirstAlive(state, "");
        var def = FirstAlive(state, att);
        foreach (var (_, value) in state.Nations) ((JsObject)value!)["sphere"] = null;
        var war = new JsObject
        {
            ["id"] = "w900",
            ["att"] = new List<object?> { att },
            ["def"] = new List<object?> { def },
            ["goal"] = new JsObject { ["k"] = goalKey, ["tag"] = def, ["hist"] = false },
            ["ws"] = ws,
            ["start"] = (double)state.T,
        };
        ((List<object?>)state.G["wars"]!).Add(war);
        ((List<object?>)Country(state, att)["war"]!).Add("w900");
        ((List<object?>)Country(state, def)["war"]!).Add("w900");
        return (state, war, att, def);
    }
}
