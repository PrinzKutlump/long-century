#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>AI2a (#1444, B333): the building shortlist, evaluator pick and horizon effects.</summary>
public sealed class AiEvaluateBuildTests
{
    private const string BaseState = """
        {"t":5,"seed":7,"player":"AAA",
         "price":{"timber":1,"cement":1,"clothes":0.01,"furniture":10,"paper":1,"steel":1,"machinery":1,
                  "grain":1,"coal":1},
         "armies":[],
         "c":{"AAA":{"tag":"AAA","n":"Aland","tech":{},"cap":"P1","civ":true,"gov":"dem",
              "stat":{"inc":10},"tr":100000,"fill":{"machinery":1},"war":[],"rel":{}}},
         "prov":{"P1":{"id":"P1","n":"Port","o":"AAA","ctl":"AAA","col":1,"pop":10000,"un":0,
              "build":[],"factories":[],"pops":[{"n":1,"lit":0.5,"mil":2}]}}}
        """;

    private static State Fixed(string difficulty, int provinces = 1)
    {
        var g = (JsObject)Canon.Parse(BaseState)!;
        g["difficulty"] = difficulty;
        var prov = (JsObject)g["prov"]!;
        for (var i = 2; i <= provinces; i++)
        {
            var clone = (JsObject)Canon.Parse(Canon.Write(prov["P1"]!))!;
            clone["id"] = "P" + i;
            prov["P" + i] = clone;
        }
        return new State(g);
    }

    [Fact]
    public void ShortlistFiltersAndKeepsTop64ByScore()
    {
        var state = Fixed("hard", provinces: 8);
        var country = Helpers.C(state, "AAA")!;
        var provinces = Helpers.ProvsOf(state, "AAA");
        var shortlist = AiEvaluateBuild.Shortlist(state, country, provinces, tight: false);
        Assert.Equal(64, shortlist.Count);
        var scores = shortlist.Select(x => Js.Num(x.Pay.Get("score"))).ToList();
        Assert.Equal(scores.OrderByDescending(x => x).ToList(), scores);
        Assert.All(shortlist, x =>
        {
            Assert.True(Js.Num(x.Pay.Get("net")) > 0);
            Assert.True(Js.Num(x.Pay.Get("cost")) <= 25000);
        });

        var one = Fixed("hard");
        var oneCountry = Helpers.C(one, "AAA")!;
        var oneProv = Helpers.ProvsOf(one, "AAA");
        Assert.Equal(9, AiEvaluateBuild.Shortlist(one, oneCountry, oneProv, tight: false).Count);
        oneCountry["tr"] = 1200.0;
        var two = AiEvaluateBuild.Shortlist(one, oneCountry, oneProv, tight: false);
        Assert.Equal(new[] { "police", "school" }, two.Select(x => x.Kind).OrderBy(x => x));
        Helpers.P(one, "P1")!["waste"] = true;
        Assert.Empty(AiEvaluateBuild.Shortlist(one, oneCountry, oneProv, tight: false));
    }

    [Fact]
    public void EasyPicksFasterPaybackAndHardPicksBestLongMoney()
    {
        var easy = Fixed("easy");
        var easyList = AiEvaluateBuild.Shortlist(easy, Helpers.C(easy, "AAA")!, Helpers.ProvsOf(easy, "AAA"), false);
        var shortPick = AiEvaluateBuild.Pick(easy, Helpers.C(easy, "AAA")!, easyList)!;
        Assert.NotNull(shortPick);
        Assert.Equal("police", shortPick!.Kind);
        Assert.Equal(easyList.Max(x => Js.Num(x.Pay.Get("score"))), Js.Num(shortPick.Pay.Get("score")));

        var hard = Fixed("hard");
        var hardCountry = Helpers.C(hard, "AAA")!;
        var hardList = AiEvaluateBuild.Shortlist(hard, hardCountry, Helpers.ProvsOf(hard, "AAA"), false);
        var longPick = AiEvaluateBuild.Pick(hard, hardCountry, hardList)!;
        Assert.NotNull(longPick);
        Assert.Equal("hosp", longPick!.Kind);
        Assert.NotEqual(shortPick.Kind, longPick.Kind);

        var weights = AiEvaluateSettings.Weights("dem");
        var bld = (JsObject)Tables.Get("BLD");
        double Score(BuildChoice choice) => weights["money"] * AiEvaluateBuild.OptionEffects(
            (JsObject)bld[choice.Kind]!, choice.Pay, AiEvaluateSettings.LongMonths, 120)["money"];
        Assert.Equal(hardList.Max(Score), Score(longPick), 9);
        Assert.True(Score(longPick) > 0);
    }

    [Fact]
    public void WaitWinsZeroTieAndNegativeOptions()
    {
        var state = Fixed("easy");
        var country = Helpers.C(state, "AAA")!;
        var province = Helpers.P(state, "P1")!;
        var tie = new BuildChoice(province, "fort", new JsObject { ["net"] = 1.0, ["cost"] = 3.0 });
        Assert.Null(AiEvaluateBuild.Pick(state, country, new[] { tie }));
        var loss = new BuildChoice(province, "fort", new JsObject { ["net"] = 1.0, ["cost"] = 30.0 });
        Assert.Null(AiEvaluateBuild.Pick(state, country, new[] { loss }));
    }

    [Fact]
    public void OptionEffectsMatchSpecUnits()
    {
        var row = new JsObject { ["jobs"] = 100.0, ["pres"] = 5.0 };
        var pay = new JsObject { ["net"] = 20.0, ["cost"] = 1200.0 };
        var effects = AiEvaluateBuild.OptionEffects(row, pay, 12, 1200);
        Assert.Equal(-0.8, effects["money"], 9);
        Assert.Equal(1.0, effects["welfare"], 9);
        Assert.Equal(5.0, effects["prestige"], 9);
        Assert.Equal(0.0, effects["legitimacy"], 9);
        Assert.Equal(0.0, effects["autonomy"], 9);
    }

    [Fact]
    public void AiBldOrdersEvaluatorPickWhenGateOpens()
    {
        foreach (var (difficulty, expected) in new[] { ("easy", "police"), ("hard", "hosp") })
        {
            var state = Fixed(difficulty);
            var country = Helpers.C(state, "AAA")!;
            var commands = new List<JsObject>();
            Buildings.AiBld(state, country, commands.Add);
            var command = Assert.Single(commands);
            Assert.Equal(expected, Js.Str(command.Get("building")));
            Assert.Equal("P1", Js.Str(command.Get("province")));
            Assert.Equal("building", Js.Str(command.Get("kind")));
        }
    }
}
