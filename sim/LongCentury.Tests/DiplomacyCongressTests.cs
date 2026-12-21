#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-DiplomacyCongress (B513): pin the current behaviour of DiplomacyCongress.cs.</summary>
public sealed class DiplomacyCongressTests
{
    private static JsObject Country(string tag, bool alive = true, double pres = 20, double infamy = 0,
        bool ai = true, params string[] guar)
    {
        return new JsObject
        {
            ["tag"] = tag, ["n"] = tag, ["alive"] = alive, ["civ"] = true, ["cul"] = "test", ["ai"] = ai,
            ["tech"] = new JsObject(), ["war"] = new List<object?>(), ["truce"] = new JsObject(),
            ["rel"] = new JsObject(), ["ally"] = new List<object?>(), ["guar"] = new List<object?>(guar),
            ["infamy"] = infamy, ["pres"] = pres, ["tr"] = 5000.0, ["stat"] = new JsObject { ["inc"] = 100.0 },
        };
    }

    private static State MakeState(params JsObject[] countries)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = 10.0, ["seed"] = 7.0, ["player"] = null, ["c"] = nations,
            ["wars"] = new List<object?>(), ["armies"] = new List<object?>(), ["prov"] = new JsObject(),
            ["msgs"] = new List<object?>(), ["log"] = new List<object?>(), ["gp"] = new List<object?>(),
        });
    }

    private static JsObject Goal(string kind = "humble", string tag = "BBB", object? prov = null) => new()
    {
        ["k"] = kind, ["tag"] = tag, ["prov"] = prov,
    };

    private static JsObject Context(string attacker, string defender, string kind = "humble", object? prov = null) => new()
    {
        ["att"] = attacker, ["def"] = defender, ["goal"] = Goal(kind, defender, prov), ["p"] = 0.0, ["pl"] = 0.0,
        ["backA"] = new List<object?>(), ["backD"] = new List<object?>(),
    };

    private static JsObject Card(State state) => (JsObject)state.G["card"]!;
    private static List<string> Keys(JsObject card) =>
        ((List<object?>)card["opts"]!).Cast<JsObject>().Select(option => Js.Str(option.Get("k"))).ToList();
    private static string OptionText(JsObject card, string key) =>
        Js.Str(((List<object?>)card["opts"]!).Cast<JsObject>().Single(option => Js.Str(option.Get("k")) == key).Get("txt"));

    [Fact]
    public void CongressContextNormalisesGoalAndHumanAttacker()
    {
        var attacker = Country("AAA", ai: false);
        var defender = Country("BBB");
        var state = MakeState(attacker, defender);
        state.G["player"] = "AAA";

        var context = Diplomacy.CongressContext(state, attacker, defender, Goal());

        Assert.Equal("AAA", context["att"]);
        Assert.Equal("BBB", context["def"]);
        Assert.Equal("humble", ((JsObject)context["goal"]!)["k"]);
        Assert.Equal("BBB", ((JsObject)context["goal"]!)["tag"]);
        Assert.Null(((JsObject)context["goal"]!)["prov"]);
        Assert.Null(((JsObject)context["goal"]!)["cul"]);
        Assert.Equal(false, ((JsObject)context["goal"]!)["fab"]);
        Assert.Empty((List<object?>)context["backA"]!);
        Assert.Empty((List<object?>)context["backD"]!);
        Assert.Equal(0.0, Js.Num(context["p"]));
        Assert.Equal(1.0, Js.Num(context["pl"]));
        Assert.Equal(0.25, Js.Num(context["acc"]));
    }

    [Fact]
    public void CongressContextCountsBackersAndHumanDefender()
    {
        var attacker = Country("AAA");
        var defender = Country("BBB", ai: false);
        var allyA = Country("CCC");
        var allyD = Country("DDD");
        ((List<object?>)attacker["ally"]!).Add("CCC");
        ((List<object?>)allyA["ally"]!).Add("AAA");
        ((List<object?>)defender["ally"]!).Add("DDD");
        ((List<object?>)allyD["ally"]!).Add("BBB");
        var state = MakeState(attacker, defender, allyA, allyD);
        state.G["gp"] = new List<object?> { "AAA", "BBB", "CCC", "DDD" };
        state.G["player"] = "BBB";

        var context = Diplomacy.CongressContext(state, attacker, defender, Goal());

        Assert.Equal(new[] { "CCC" }, ((List<object?>)context["backA"]!).Cast<string>());
        Assert.Equal(new[] { "DDD" }, ((List<object?>)context["backD"]!).Cast<string>());
        Assert.Equal(2.0, Js.Num(context["pl"]));
        Assert.Equal(0.8, Js.Num(context["acc"]), 12);
    }

    [Fact]
    public void OpenCongressHumanAttackerCreatesCardAndBlocksOnPendingCard()
    {
        var attacker = Country("AAA", ai: false);
        var defender = Country("BBB");
        var state = MakeState(attacker, defender);
        state.G["player"] = "AAA";

        var result = Diplomacy.OpenCongress(state, attacker, defender, Goal());

        Assert.NotNull(result);
        Assert.Null(result!["w"]);
        var card = Card(state);
        Assert.Equal("cong", card["kind"]);
        Assert.Equal("Crisis: AAA and BBB", card["title"]);
        Assert.Equal("fight", card["def"]);
        Assert.Equal(10.0, Js.Num(card["t"]));
        Assert.Equal(new[] { "down", "comp", "fight" }, Keys(card));
        Assert.Equal("No war. We lose 4 prestige and cannot press this claim for two years.", OptionText(card, "down"));
        Assert.Equal("We ask only for payment: BBB pays us a share of its income for two years and loses a little face. " +
            "25% chance they accept; if not, war.", OptionText(card, "comp"));
        Assert.Equal("War begins. Odds of winning about 0%. Powers backing us join in most cases.", OptionText(card, "fight"));
        Assert.Equal("A decision awaits: Crisis: AAA and BBB.", Js.Str(((JsObject)((List<object?>)state.G["msgs"]!)[0]!)["txt"]));
        Assert.Equal(1.0, Js.Num(state.G["congN"]));
        Assert.Equal(1.0, Js.Num(((JsObject)card["ctx"]!)["pl"]));

        Assert.Null(Diplomacy.OpenCongress(state, attacker, defender, Goal()));
        Assert.Equal(1.0, Js.Num(state.G["congN"]));
    }

    [Fact]
    public void OpenCongressHumanDefenderOffersProvinceTerms()
    {
        var attacker = Country("AAA");
        var defender = Country("BBB", ai: false);
        var state = MakeState(attacker, defender);
        state.G["player"] = "BBB";
        var province = new JsObject
        {
            ["id"] = "QQQ", ["n"] = "Testland", ["o"] = "BBB",
            ["core"] = new List<object?>(), ["pops"] = new List<object?>(),
        };
        ((JsObject)state.G["prov"]!)["QQQ"] = province;
        var goal = Goal("conquer", "BBB", "QQQ");

        var result = Diplomacy.OpenCongress(state, attacker, defender, goal);

        Assert.NotNull(result);
        var card = Card(state);
        Assert.Contains("(take a province: Testland)", Js.Str(card["txt"]));
        Assert.Equal("No war. We hand over Testland. We lose 6 prestige.", OptionText(card, "down"));
        Assert.Equal("We pay a share of income for two years and lose 3 prestige. 80% chance AAA accepts; if not, war.",
            OptionText(card, "comp"));
        Assert.Equal("War begins. Odds of winning about 100%. Powers backing us join in most cases.", OptionText(card, "fight"));
        Assert.Equal("QQQ", ((JsObject)((JsObject)card["ctx"]!)["goal"]!)["prov"]);
    }

    [Fact]
    public void OpenCongressAiResolvesDownByRng()
    {
        var attacker = Country("AAA");
        var defender = Country("BBB");
        ((JsObject)attacker["rel"]!)["BBB"] = 5.0;
        var state = MakeState(attacker, defender);
        state.G["gp"] = new List<object?> { "AAA", "BBB" };

        var result = Diplomacy.OpenCongress(state, attacker, defender, Goal());

        Assert.NotNull(result);
        Assert.Null(result!["w"]);
        Assert.Equal(1.0, Js.Num(state.G["congN"]));
        Assert.Equal(1.0, Js.Num(state.G["congDown"]));
        Assert.Equal(16.0, Js.Num(attacker["pres"]));
        Assert.Equal(22.0, Js.Num(defender["pres"]));
        Assert.Equal(34.0, Js.Num(((JsObject)attacker["truce"]!)["BBB"]));
        Assert.Equal(-20.0, Js.Num(((JsObject)attacker["rel"]!)["BBB"]));
        Assert.Equal("down", Js.Str(((JsObject)((List<object?>)state.G["congLog"]!)[0]!)["out"]));
        Assert.Equal("A congress meets. AAA backs down from its demands on BBB.",
            Js.Str(((JsObject)((List<object?>)state.G["log"]!)[0]!)["txt"]));
    }

    [Fact]
    public void ResolveCongressReturnsNoWarWhenNationIsMissingOrDead()
    {
        var state = MakeState(Country("AAA"));
        Assert.Null(Diplomacy.ResolveCongress(state, Context("AAA", "BBB"), "fight", 1)["w"]);
        Assert.Empty((List<object?>)state.G["wars"]!);

        var dead = Country("BBB", alive: false);
        state = MakeState(Country("AAA"), dead);
        Assert.Null(Diplomacy.ResolveCongress(state, Context("AAA", "BBB"), "fight", 1)["w"]);
        Assert.Empty((List<object?>)state.G["wars"]!);
    }

    [Fact]
    public void ResolveCongressCompromiseAddsReparationsAndRecordsIt()
    {
        var attacker = Country("AAA");
        var defender = Country("BBB");
        ((JsObject)attacker["rel"]!)["BBB"] = 5.0;
        var state = MakeState(attacker, defender);

        var result = Diplomacy.ResolveCongress(state, Context("AAA", "BBB"), "comp", 1);

        Assert.Null(result["w"]);
        var owe = (JsObject)((List<object?>)defender["owes"]!)[0]!;
        Assert.Equal("AAA", owe["to"]);
        Assert.Equal(0.15, Js.Num(owe["share"]), 12);
        Assert.Equal(34.0, Js.Num(owe["until"]));
        Assert.Equal(17.0, Js.Num(defender["pres"]));
        Assert.Equal(22.0, Js.Num(attacker["pres"]));
        Assert.Equal(34.0, Js.Num(((JsObject)attacker["truce"]!)["BBB"]));
        Assert.Equal(-30.0, Js.Num(((JsObject)attacker["rel"]!)["BBB"]));
        Assert.Equal("comp", Js.Str(((JsObject)((List<object?>)state.G["congLog"]!)[0]!)["out"]));
        Assert.Equal("A congress meets. BBB and AAA settle: BBB pays reparations for two years.",
            Js.Str(((JsObject)((List<object?>)state.G["log"]!)[0]!)["txt"]));
    }

    [Fact]
    public void ResolveCongressDefenderBacksDownWithReparations()
    {
        var attacker = Country("AAA");
        var defender = Country("BBB");
        ((JsObject)attacker["rel"]!)["BBB"] = 5.0;
        var state = MakeState(attacker, defender);

        var result = Diplomacy.ResolveCongress(state, Context("AAA", "BBB"), "down", 2);

        Assert.Null(result["w"]);
        Assert.Equal(1.0, Js.Num(state.G["congDown"]));
        Assert.Equal(24.0, Js.Num(attacker["pres"]));
        Assert.Equal(14.0, Js.Num(defender["pres"]));
        var owe = (JsObject)((List<object?>)defender["owes"]!)[0]!;
        Assert.Equal("AAA", owe["to"]);
        Assert.Equal(0.15, Js.Num(owe["share"]), 12);
        Assert.Equal(46.0, Js.Num(owe["until"]));
        Assert.Equal(34.0, Js.Num(((JsObject)attacker["truce"]!)["BBB"]));
        Assert.Equal(-20.0, Js.Num(((JsObject)attacker["rel"]!)["BBB"]));
        Assert.Equal("down", Js.Str(((JsObject)((List<object?>)state.G["congLog"]!)[0]!)["out"]));
        Assert.Equal("A congress meets. BBB bows to AAA and agrees to pay reparations.",
            Js.Str(((JsObject)((List<object?>)state.G["log"]!)[0]!)["txt"]));
    }

    [Fact]
    public void ResolveCongressFightDeclaresWarAndRecordsIt()
    {
        var attacker = Country("AAA");
        var defender = Country("BBB");
        ((JsObject)attacker["rel"]!)["BBB"] = 5.0;
        ((JsObject)defender["rel"]!)["AAA"] = 5.0;
        var state = MakeState(attacker, defender);
        var context = Context("AAA", "BBB");
        context["goal"] = new JsObject
        {
            ["k"] = "humble", ["tag"] = "BBB", ["prov"] = null, ["cul"] = null, ["fab"] = false,
        };

        var result = Diplomacy.ResolveCongress(state, context, "fight", 1);

        var war = Assert.IsType<JsObject>(result["w"]);
        Assert.Equal("w100", war["id"]);
        Assert.Equal(new[] { "AAA" }, ((List<object?>)war["att"]!).Cast<string>());
        Assert.Equal(new[] { "BBB" }, ((List<object?>)war["def"]!).Cast<string>());
        Assert.Equal("humble", ((JsObject)war["goal"]!)["k"]);
        Assert.Equal(1.0, Js.Num(((JsObject)war["goal"]!)["cong"]));
        Assert.Single((List<object?>)state.G["wars"]!);
        Assert.Equal("w100", Assert.Single((List<object?>)attacker["war"]!));
        Assert.Equal("w100", Assert.Single((List<object?>)defender["war"]!));
        Assert.Equal(0.8, Js.Num(attacker["infamy"]), 12);
        Assert.Equal(-80.0, Js.Num(((JsObject)attacker["rel"]!)["BBB"]));
        Assert.Equal(-80.8, Js.Num(((JsObject)defender["rel"]!)["AAA"]), 12);
        Assert.Equal(101.0, Js.Num(state.G["nextWarId"]));
        Assert.Equal("fight", Js.Str(((JsObject)((List<object?>)state.G["congLog"]!)[0]!)["out"]));
        Assert.Equal("AAA declares war on BBB (humiliate).",
            Js.Str(((JsObject)((List<object?>)state.G["log"]!)[0]!)["txt"]));
    }
}
