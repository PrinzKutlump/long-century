#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;
namespace LongCentury.Tests;
[Collection("Static event tables")]
public sealed class GreatWarConferenceTests
{
    [Theory]
    [InlineData(true, 60, -15.0, "three years of reparations.")]
    [InlineData(false, 60, 20.0, "a reconciliation agreement.")]
    [InlineData(true, 20, 20.0, "a reconciliation agreement.")]
    public void ReparationsNeedAVictoryAndAStrongScore(bool victory, double score, double relation, string ending)
    {
        var s = Build(null, victory: victory, score: score);
        GreatWar.JulyConferences(s);
        var lose = Helpers.C(s, "BBB")!;
        Assert.Equal(relation, Rel(s, "BBB", "AAA"));
        Assert.Equal("The peace conference adopts " + ending, LastMessage(s));
        if (relation > 0)
        {
            Assert.Equal(272.0, TruceOf(s, "AAA", "BBB"));
            Assert.Equal(272.0, TruceOf(s, "BBB", "AAA"));
            Assert.False(lose.ContainsKey("owes"));
            return;
        }
        var deal = (JsObject)Assert.Single((List<object?>)lose["owes"]!)!;
        Assert.Equal("AAA", deal.Get("to"));
        Assert.Equal(.04, Js.Num(deal.Get("share")));
        Assert.Equal(236.0, Js.Num(deal.Get("until")));
    }
    [Theory]
    [InlineData(true, 5000, 5000.0, 1000.0, -80.0, "The reconstruction proposal was refused. Existing peace terms stand.")]
    [InlineData(false, 9000, 4000.0, 6000.0, 25.0, "The conference agrees on £5.0k in reconstruction aid and a six-year truce.")]
    public void RebuildPaysAidOrIsRefused(bool hostile, double tr, double winTr, double loseTr, double relation,
        string message)
    {
        var s = Build("AAA", chairTr: tr);
        var p = ConferenceOf(s);
        if (hostile) ((JsObject)Helpers.C(s, "BBB")!["rel"]!)["AAA"] = -80.0;
        GreatWar.JulyConferences(s);
        Assert.NotNull(Events.CardChoose(s, "rebuild"));
        Assert.Equal(hostile ? "rebuild-refused" : "rebuild", p.Get("resolved"));
        Assert.Equal(winTr, Js.Num(Helpers.C(s, "AAA")!.Get("tr")));
        Assert.Equal(loseTr, Js.Num(Helpers.C(s, "BBB")!.Get("tr")));
        Assert.Equal(relation, Rel(s, "BBB", "AAA"));
        Assert.Equal(message, LastMessage(s));
    }
    [Fact]
    public void LapsedWhenASeatIsDead()
    {
        var s = Build(null);
        Helpers.C(s, "BBB")!["alive"] = false;
        GreatWar.JulyConferences(s);
        Assert.Equal("lapsed", ConferenceOf(s).Get("resolved"));
        Assert.Empty((List<object?>)s.G["msgs"]!);
    }
    [Fact]
    public void PlayerChairGetsTheConferenceCard()
    {
        var s = Build("AAA");
        GreatWar.JulyConferences(s);
        var card = Assert.IsType<JsObject>(s.G["card"]);
        Assert.Equal("july-conference", card.Get("id"));
        Assert.Equal("reconcile", card.Get("def"));
        Assert.Equal("The fighting is over. You now set the supplementary terms with Bland.", card.Get("txt"));
        var labels = ((List<object?>)card["opts"]!).Cast<JsObject>().Select(o => Js.Str(o.Get("label")));
        Assert.Equal(new[] { "Seek reconciliation", "Offer reconstruction aid", "Demand reparations" }, labels);
        Assert.Equal("reconcile", Events.CardChoose(s, "reconcile")!.Get("k"));
        Assert.Equal("reconcile", ConferenceOf(s).Get("resolved"));
    }
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void ArmisticeCreatesAConferenceOnlyForAGeneralWar(bool general, int expected)
    {
        var s = Build(null, general: general, score: 40);
        s.G.Remove("peaceConferences");
        Wear(s, "BBB", 70);
        Assert.True(GreatWar.Armistice(s, WarOf(s), Helpers.C(s, "AAA")!));
        if (expected == 0) { Assert.False(s.G.ContainsKey("peaceConferences")); return; }
        var p = ConferenceOf(s);
        Assert.Equal("AAA", p.Get("chair"));
        Assert.Equal("BBB", p.Get("other"));
        Assert.Equal(true, p.Get("victory"));
        Assert.Equal(40.0, Js.Num(p.Get("score")));
    }
    [Fact]
    public void ThreeGreatPowersEscalateTheWar()
    {
        var s = Build(null);
        s.G["gp"] = new List<object?> { "AAA", "BBB", "CCC" };
        s.G["c"] = new JsObject
        {
            ["AAA"] = Country("AAA", "Aland", true, 9000), ["BBB"] = Country("BBB", "Bland", true, 9000),
            ["CCC"] = Country("CCC", "Cland", true, 9000),
        };
        ((List<object?>)WarOf(s)["att"]!).Add("CCC");
        s.G.Remove("peaceConferences");
        GreatWar.EntryMonth(s);
        Assert.Equal(true, ((JsObject)WarOf(s)["july"]!).Get("general"));
        Assert.Contains("The regional conflict has escalated into a Great War.",
            ((List<object?>)s.G["msgs"]!).Cast<JsObject>().Select(m => Js.Str(m.Get("txt"))));
    }
    private static double Rel(State s, string from, string to) => Js.Num(((JsObject)Helpers.C(s, from)!["rel"]!).Get(to));
    private static double TruceOf(State s, string from, string to) => Js.Num(((JsObject)Helpers.C(s, from)!["truce"]!).Get(to));
    private static string LastMessage(State s) => Js.Str(((JsObject)((List<object?>)s.G["msgs"]!)[0]!).Get("txt"));
    private static void Wear(State s, string tag, double value) => ((JsObject)((JsObject)WarOf(s)["july"]!)["wear"]!)[tag] = value;
    private static JsObject WarOf(State s) => (JsObject)((List<object?>)s.G["wars"]!)[0]!;
    private static JsObject ConferenceOf(State s) => (JsObject)((List<object?>)s.G["peaceConferences"]!)[0]!;
    private static State Build(string? player, bool general = false, bool victory = true, double score = 60,
        double chairTr = 5000)
    {
        var c = new JsObject { ["AAA"] = Country("AAA", "Aland", player != "AAA", chairTr), ["BBB"] = Country("BBB", "Bland", true, 1000) };
        var p = new JsObject { ["war"] = "w1", ["t"] = 199.0, ["chair"] = "AAA", ["other"] = "BBB", ["victory"] = victory, ["score"] = score };
        return new State(new JsObject
        {
            ["t"] = 200.0, ["player"] = player, ["prov"] = new JsObject(),
            ["log"] = new List<object?>(), ["msgs"] = new List<object?>(),
            ["wars"] = new List<object?> { War(general, score) }, ["peaceConferences"] = new List<object?> { p },
            ["gp"] = new List<object?> { "AAA", "BBB" }, ["c"] = c,
        });
    }
    private static JsObject Country(string tag, string name, bool ai, double tr) => new()
    {
        ["tag"] = tag, ["n"] = name, ["alive"] = true, ["ai"] = ai, ["tr"] = tr,
        ["rel"] = new JsObject { [tag == "AAA" ? "BBB" : "AAA"] = 0.0 }, ["truce"] = new JsObject(), ["war"] = new List<object?>(), ["stat"] = new JsObject { ["inc"] = 10000.0 },
    };
    private static JsObject War(bool general, double score) => new()
    {
        ["id"] = "w1", ["att"] = new List<object?> { "AAA" }, ["def"] = new List<object?> { "BBB" },
        ["start"] = 199.0, ["ws"] = score, ["goal"] = new JsObject { ["k"] = "humble", ["tag"] = "BBB" },
        ["july"] = new JsObject { ["wear"] = new JsObject { ["AAA"] = 0.0, ["BBB"] = 0.0 },
            ["answers"] = new JsObject(), ["general"] = general },
    };
}
