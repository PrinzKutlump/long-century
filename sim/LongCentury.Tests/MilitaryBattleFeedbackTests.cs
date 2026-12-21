#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class MilitaryBattleFeedbackTests
{
    [Fact]
    public void BattleRatioRoundsUsingJavascriptToFixed()
    {
        Assert.Equal("1.3", BattleRatio(13, 10));
        Assert.Equal("0.3", BattleRatio(1, 3));
        Assert.Equal("0.7", BattleRatio(2, 3));
        Assert.Equal("1.0", BattleRatio(1, 1));
        Assert.Equal("0.0", BattleRatio(0, 5));
        Assert.Equal("2.5", BattleRatio(5, 2));
        Assert.Equal("0.3", BattleRatio(1, 4));
    }

    [Fact]
    public void BattleExplanationCoversOutnumberedGroggyAndDugInCases()
    {
        Assert.Equal("outnumbered 1.3 to 1 in the hills",
            BattleExplanation(new JsObject { ["t"] = "h" }, false, false, 3, 4, new JsObject(), 0.0, 0.0));
        Assert.Equal("attacked dug-in men in the mountains with too few guns",
            BattleExplanation(new JsObject { ["t"] = "m" }, true, false, 10, 10,
                new JsObject { ["tdg"] = 2.0, ["br"] = 0.1 }, 0.0, 0.0));
        Assert.Equal("our guns broke their trenches in the forest",
            BattleExplanation(new JsObject { ["t"] = "f" }, true, true, 10, 10,
                new JsObject { ["tdg"] = 1.0, ["br"] = 0.2 }, 0.0, 0.0));
        Assert.Equal("our trenches held in the jungle",
            BattleExplanation(new JsObject { ["t"] = "j" }, false, true, 10, 10,
                new JsObject { ["tdg"] = 2.0, ["br"] = 0.0 }, 0.0, 0.0));
    }

    [Fact]
    public void BattleExplanationCoversAdvantageCloseFightAndSuffixes()
    {
        Assert.Equal("outnumbered them 1.3 to 1 in the desert",
            BattleExplanation(new JsObject { ["t"] = "d" }, true, true, 4, 3, new JsObject(), 0.0, 0.0));
        Assert.Equal("won a close fight on the steppe, 3 brigades against 3",
            BattleExplanation(new JsObject { ["t"] = "s" }, true, true, 3, 3, new JsObject(), 0.0, 0.0));
        Assert.Equal("lost a close fight on the plains, 3 brigades against 3",
            BattleExplanation(new JsObject { ["t"] = "p" }, false, false, 3, 3, new JsObject(), 0.0, 0.0));
        var won = new JsObject { ["t"] = "p" };
        var battle = new JsObject { ["pl"] = .06, ["pc"] = 1.0 };
        Assert.Equal("won a close fight on the plains, 2 brigades against 2; our cavalry ran down the beaten; our scouts found the weak point",
            BattleExplanation(won, true, true, 2, 2, battle, .05, .04));
        Assert.Equal("lost a close fight on the plains, 2 brigades against 2; their cavalry hunted our retreat",
            BattleExplanation(won, false, false, 2, 2, battle, .05, .04));
        Assert.Equal("won a close fight on the plains, 2 brigades against 2",
            BattleExplanation(won, true, true, 2, 2, new JsObject { ["pl"] = .05, ["pc"] = 1.0 }, .05, .05));
    }

    [Fact]
    public void BattleFrontCreatesAndRollsTheatreFront()
    {
        var state = State.NewGame(7);
        var tag = state.Player!;
        state.G["thr"] = null;
        state.G["t"] = 0.0;
        var first = BattleFront(state, tag, "regA", "regB");
        Assert.Equal(0.0, Js.Num(first.Get("b")));
        Assert.Equal(0.0, Js.Num(first.Get("w")));
        Assert.Equal(0.0, Js.Num(first.Get("l")));
        Assert.Equal(0.0, Js.Num(first.Get("wt")));
        Assert.Equal("", Js.Str(first.Get("why")));
        var lost = (JsObject)first["lost"]!;
        Assert.Equal(0.0, Js.Num(lost.Get("inf")));
        var kill = (JsObject)first["kill"]!;
        Assert.Equal(0.0, Js.Num(kill.Get("art")));
        first["b"] = 2.0;
        Assert.Same(first, BattleFront(state, tag, "regA", "regB"));
        state.G["t"] = 1.0;
        var second = BattleFront(state, tag, "regA", "regB");
        Assert.NotSame(first, second);
        Assert.Equal(0.0, Js.Num(second.Get("b")));
        var theatre = (JsObject)((JsObject)((JsObject)state.G["thr"]!)[tag]!)["regA"]!;
        Assert.Equal(1.0, Js.Num(theatre.Get("t")));
        var previous = (JsObject)theatre["pv"]!;
        Assert.Equal(0.0, Js.Num(previous.Get("t")));
        var oldFront = (JsObject)((JsObject)previous["fr"]!)["regB"]!;
        Assert.Same(first, oldFront);
        Assert.Same(second, BattleFront(state, tag, "regA", "regB"));
    }

    [Fact]
    public void LandWarScoreAddsAndClampsWarScores()
    {
        var state = State.NewGame(7);
        var tags = AliveTags(state, 3);
        var att = tags[0];
        var ally = tags[1];
        var def = tags[2];
        var war = new JsObject
        {
            ["att"] = new List<object?> { att, ally },
            ["def"] = new List<object?> { def },
            ["ws"] = 0.0,
        };
        state.G["wars"] = new List<object?> { war };
        Call("LandWarScore", state, att, def, 5.0);
        Assert.Equal(5.0, Js.Num(war.Get("ws")));
        Call("LandWarScore", state, def, att, 5.0);
        Assert.Equal(0.0, Js.Num(war.Get("ws")));
        war["ws"] = 98.0;
        Call("LandWarScore", state, att, def, 5.0);
        Assert.Equal(100.0, Js.Num(war.Get("ws")));
        war["ws"] = -98.0;
        Call("LandWarScore", state, def, att, 5.0);
        Assert.Equal(-100.0, Js.Num(war.Get("ws")));
        war["ws"] = 7.0;
        Call("LandWarScore", state, att, ally, 5.0);
        Assert.Equal(7.0, Js.Num(war.Get("ws")));
        Call("LandWarScore", state, att, "missing", 5.0);
        Assert.Equal(7.0, Js.Num(war.Get("ws")));
    }

    [Fact]
    public void NoteLandBattleUpdatesFrontsLossesAndWhy()
    {
        var state = State.NewGame(7);
        var tags = AliveTags(state, 2);
        var att = tags[0];
        var def = tags[1];
        var province = state.PList[0];
        var attacker = Army(att, 2);
        var defender = Army(def, 1);
        var battle = new JsObject
        {
            ["sA"] = new JsObject { ["inf"] = 2.0, ["cav"] = 1.0, ["art"] = 0.0 },
            ["sD"] = new JsObject { ["inf"] = 1.0, ["cav"] = 0.0, ["art"] = 0.0 },
            ["rcA"] = 0.0, ["rcD"] = 0.0, ["tdg"] = 0.0, ["br"] = 0.0, ["pl"] = 0.0, ["pc"] = 0.0,
        };
        Call("NoteLandBattle", state, province, new[] { attacker }, new[] { defender },
            true, battle, 2, 1);
        var terrain = (JsObject)Tables.Get("TERR_IN");
        var description = terrain[Js.Str(province.Get("t"))] as string ?? "";
        var thr = (JsObject)state.G["thr"]!;
        var region = ((JsObject)thr[att]!).Keys.First();
        var attFront = Front(thr, att, region);
        Assert.Equal(1.0, Js.Num(attFront.Get("b")));
        Assert.Equal(1.0, Js.Num(attFront.Get("w")));
        Assert.Equal(0.0, Js.Num(attFront.Get("l")));
        Assert.Equal(2.0, Js.Num(((JsObject)attFront["lost"]!).Get("inf")));
        Assert.Equal(1.0, Js.Num(((JsObject)attFront["lost"]!).Get("cav")));
        Assert.Equal(1.0, Js.Num(((JsObject)attFront["kill"]!).Get("inf")));
        Assert.Equal(3.0, Js.Num(attFront.Get("wt")));
        Assert.Equal("outnumbered them 2.0 to 1 " + description, Js.Str(attFront.Get("why")));
        var defFront = Front(thr, def, region);
        Assert.Equal(1.0, Js.Num(defFront.Get("b")));
        Assert.Equal(0.0, Js.Num(defFront.Get("w")));
        Assert.Equal(1.0, Js.Num(defFront.Get("l")));
        Assert.Equal(1.0, Js.Num(((JsObject)defFront["lost"]!).Get("inf")));
        Assert.Equal(2.0, Js.Num(((JsObject)defFront["kill"]!).Get("inf")));
        Assert.Equal("outnumbered 2.0 to 1 " + description, Js.Str(defFront.Get("why")));
    }

    private static List<string> AliveTags(State state, int count) => state.Nations.Keys
        .Where(tag => Js.Truthy(((JsObject)state.Nations[tag]!).Get("alive"))).Take(count).ToList();

    private static JsObject Army(string tag, int units) => new()
    {
        ["o"] = tag,
        ["u"] = Enumerable.Range(0, units).Select(_ => (object?)new JsObject()).ToList(),
        ["th"] = "",
    };

    private static JsObject Front(JsObject thr, string tag, string region)
    {
        var theatre = (JsObject)((JsObject)thr[tag]!)[region]!;
        return (JsObject)((JsObject)theatre["fr"]!)[region]!;
    }

    private static string BattleRatio(int count, int other) => (string)Call("BattleRatio", count, other)!;

    private static string BattleExplanation(JsObject province, bool attacking, bool won, int own, int opposing,
        JsObject battle, double ownRecon, double opposingRecon) =>
        (string)Call("BattleExplanation", province, attacking, won, own, opposing, battle, ownRecon, opposingRecon)!;

    private static JsObject BattleFront(State state, string tag, string region, string opposingRegion) =>
        (JsObject)Call("BattleFront", state, tag, region, opposingRegion)!;

    private static object? Call(string name, params object?[] args)
    {
        var method = typeof(Military).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);
        return method!.Invoke(null, args);
    }
}
