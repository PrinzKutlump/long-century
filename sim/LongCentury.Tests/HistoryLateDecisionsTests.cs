#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class HistoryLateDecisionsTests
{
    private static string Tag(string name) =>
        ((List<object?>)((JsObject)Tables.Get("WORLD"))["nats"]!).Cast<JsObject>()
        .First(row => Js.StrictEquals(row.Get("n"), name)).Get("tag") as string ?? "";

    private static string Dormant(string name)
    {
        var row = Tables.List("DORMANT").Cast<List<object?>>().First(r => Js.StrictEquals(r[1], name));
        return (string)row[0]!;
    }

    private static void AddNation(JsObject g, string tag, string name)
    {
        ((JsObject)g["c"]!)[tag] = new JsObject
        {
            ["tag"] = tag, ["n"] = name, ["alive"] = true, ["cap"] = tag, ["tr"] = 100.0, ["pres"] = 10.0,
            ["rp"] = 0.0, ["gov"] = "abs", ["reforms"] = new JsObject { ["slavery"] = 0.0, ["vote"] = 0.0 },
            ["rel"] = new JsObject(), ["stat"] = new JsObject { ["inc"] = 100.0 }, ["war"] = new List<object?>(),
            ["truce"] = new JsObject(), ["acc"] = new List<object?>(), ["tech"] = new JsObject(),
        };
        ((JsObject)g["prov"]!)[tag] = new JsObject
        {
            ["id"] = tag, ["n"] = name, ["o"] = tag, ["ctl"] = tag, ["core"] = new List<object?> { tag },
            ["build"] = new List<object?>(), ["pop"] = 10.0,
            ["pops"] = new List<object?> { new JsObject { ["c"] = "x", ["n"] = 10.0, ["mil"] = 5.0 } },
        };
    }

    private static State MakeState()
    {
        var g = new JsObject
        {
            ["t"] = 768.0, ["player"] = null, ["prov"] = new JsObject(), ["c"] = new JsObject(),
            ["armies"] = new List<object?>(), ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
            ["regionalChoices"] = new JsObject { ["wichale"] = "signed" },
        };
        var names = new[]
        {
            "Brazil", "France", "Ethiopia", "Sardinia-Piedmont", "United Kingdom", "Russia", "Persia",
            "Ottoman Empire", "Mexico", "Qing China", "United States", "Texas",
        };
        foreach (var name in names) AddNation(g, Tag(name), name);
        var state = new State(g);
        Helpers.C(state, Tag("Sardinia-Piedmont"))!["formed"] = Dormant("Italy");
        return state;
    }

    private static JsObject Country(State s, string name) => Helpers.C(s, Tag(name))!;

    private static double Field(State s, string name, string key) => Js.Num(Country(s, name).Get(key));

    private static double Mil(State s, string name)
    {
        var province = (JsObject)s.Prov[Tag(name)]!;
        var pop = (JsObject)((List<object?>)province["pops"]!)[0]!;
        return Js.Num(pop.Get("mil"));
    }

    private static JsObject Card(State s, string id) => Events.EventChoiceBuilders[id](s)!;

    private static JsObject Option(State s, string id, int index) =>
        (JsObject)((List<object?>)Card(s, id)["opts"]!)[index]!;

    private static void Choose(State s, string id, int index) => ((Action)Option(s, id, index)["run"]!)();

    [Fact]
    public void RegistersEveryLateDecisionHandlerAndCard()
    {
        var s = MakeState();
        var rows = new (string Id, string Tag, string Title)[]
        {
            ("brazilAbolition", Tag("Brazil"), "The Golden Law"),
            ("brazilRepublic", Tag("Brazil"), "Empire or Republic"),
            ("dreyfus", Tag("France"), "The Dreyfus Affair"),
            ("adwa", Tag("Ethiopia"), "Ethiopian Sovereignty"),
            ("fashoda", Tag("France"), "The Fashoda Crisis"),
            ("russian1905", Tag("Russia"), "The October Manifesto"),
            ("persianConstitution", Tag("Persia"), "The Persian Constitution"),
            ("youngTurks", Tag("Ottoman Empire"), "The Young Turk Revolution"),
            ("mexicanRevolution", Tag("Mexico"), "The Mexican Revolution"),
            ("xinhai", Tag("Qing China"), "The Xinhai Revolution"),
            ("texasAdmission", Tag("United States"), "Admission of Texas"),
        };
        foreach (var (id, tag, title) in rows)
        {
            var handler = Events.Handlers[id];
            Assert.Equal(new[] { tag }, handler.Who!(s));
            Assert.True(handler.Condition!(s));
            var card = Card(s, id);
            Assert.Equal(title, card.Get("title"));
            Assert.IsType<string>(card.Get("txt"));
            Assert.IsType<string>(card.Get("history"));
            var opts = (List<object?>)card["opts"]!;
            Assert.Equal(2, opts.Count);
            Assert.Equal("0", ((JsObject)opts[0]!).Get("k"));
            Assert.Equal("1", ((JsObject)opts[1]!).Get("k"));
        }
    }

    [Fact]
    public void AbolitionAndRepublicApplyReformsGovernmentAndMilitancy()
    {
        var s = MakeState();
        Assert.True(Events.Handlers["brazilAbolition"].Condition!(s));
        Choose(s, "brazilAbolition", 0);
        Assert.Equal(2.0, Js.Num(((JsObject)Country(s, "Brazil")["reforms"]!).Get("slavery")), 12);
        Assert.Equal(15.0, Field(s, "Brazil", "pres"), 12);
        Assert.Equal(100.0, Field(s, "Brazil", "tr"), 12);
        Assert.False(Events.Handlers["brazilAbolition"].Condition!(s));
        var b = MakeState();
        Choose(b, "brazilAbolition", 1);
        Assert.Equal(6.0, Mil(b, "Brazil"), 12);

        var r = MakeState();
        Assert.True(Events.Handlers["brazilRepublic"].Condition!(r));
        Choose(r, "brazilRepublic", 0);
        Assert.Equal("dem", Country(r, "Brazil").Get("gov"));
        Assert.Equal(4.4, Mil(r, "Brazil"), 12);
        Assert.False(Events.Handlers["brazilRepublic"].Condition!(r));
        var r2 = MakeState();
        Choose(r2, "brazilRepublic", 1);
        Assert.Equal("abs", Country(r2, "Brazil").Get("gov"));
        Assert.Equal(6.0, Mil(r2, "Brazil"), 12);
    }

    [Fact]
    public void DreyfusAndAdwaSpendTreasuryPrestigeAndMilitancy()
    {
        var s = MakeState();
        Assert.True(Events.Handlers["dreyfus"].Condition!(s));
        Choose(s, "dreyfus", 0);
        Assert.Equal(50.0, Field(s, "France", "tr"), 12);
        Assert.Equal(4.4, Mil(s, "France"), 12);
        var d2 = MakeState();
        Choose(d2, "dreyfus", 1);
        Assert.Equal(100.0, Field(d2, "France", "tr"), 12);
        Assert.Equal(7.0, Field(d2, "France", "pres"), 12);
        Assert.Equal(5.6, Mil(d2, "France"), 12);

        var a = MakeState();
        Assert.True(Events.Handlers["adwa"].Condition!(a));
        Choose(a, "adwa", 0);
        Assert.Equal(0.0, Field(a, "Ethiopia", "tr"), 12);
        Assert.Equal(16.0, Field(a, "Ethiopia", "pres"), 12);
        var a2 = MakeState();
        Choose(a2, "adwa", 1);
        Assert.Equal(100.0, Field(a2, "Ethiopia", "tr"), 12);
        Assert.Equal(10.0, Field(a2, "Ethiopia", "pres"), 12);
        ((JsObject)a2.G["regionalChoices"]!)["wichale"] = "refused";
        Assert.False(Events.Handlers["adwa"].Condition!(a2));
    }

    [Fact]
    public void FashodaUsesRelationsAndAtWarCondition()
    {
        var s = MakeState();
        Assert.True(Events.Handlers["fashoda"].Condition!(s));
        Choose(s, "fashoda", 0);
        Assert.Equal(25.0, Js.Num(((JsObject)Country(s, "France")["rel"]!).Get(Tag("United Kingdom"))), 12);
        Assert.Equal(25.0, Js.Num(((JsObject)Country(s, "United Kingdom")["rel"]!).Get(Tag("France"))), 12);
        Assert.Equal(8.0, Field(s, "France", "pres"), 12);
        var f2 = MakeState();
        Choose(f2, "fashoda", 1);
        Assert.Equal(-30.0, Js.Num(((JsObject)Country(f2, "France")["rel"]!).Get(Tag("United Kingdom"))), 12);
        Assert.Equal(12.0, Field(f2, "France", "pres"), 12);
        ((List<object?>)Country(f2, "France")["war"]!).Add("w1");
        ((List<object?>)Country(f2, "United Kingdom")["war"]!).Add("w1");
        Assert.False(Events.Handlers["fashoda"].Condition!(f2));
    }

    [Fact]
    public void ManifestoPersianAndYoungTurkUseChangeGovernment()
    {
        var r = MakeState();
        Assert.True(Events.Handlers["russian1905"].Condition!(r));
        Choose(r, "russian1905", 0);
        Assert.Equal("const", Country(r, "Russia").Get("gov"));
        Assert.Equal(4.0, Mil(r, "Russia"), 12);
        Assert.False(Events.Handlers["russian1905"].Condition!(r));
        var r2 = MakeState();
        Choose(r2, "russian1905", 1);
        Assert.Equal("abs", Country(r2, "Russia").Get("gov"));
        Assert.Equal(6.4, Mil(r2, "Russia"), 12);

        var p = MakeState();
        Assert.True(Events.Handlers["persianConstitution"].Condition!(p));
        Choose(p, "persianConstitution", 0);
        Assert.Equal("const", Country(p, "Persia").Get("gov"));
        Assert.Equal(4.2, Mil(p, "Persia"), 12);
        var p2 = MakeState();
        Choose(p2, "persianConstitution", 1);
        Assert.Equal(true, Country(p2, "Persia").Get("assemblyRefused"));
        Assert.Equal(6.2, Mil(p2, "Persia"), 12);

        var y = MakeState();
        Assert.True(Events.Handlers["youngTurks"].Condition!(y));
        Choose(y, "youngTurks", 0);
        Assert.Equal("const", Country(y, "Ottoman Empire").Get("gov"));
        Assert.Equal(3.8, Mil(y, "Ottoman Empire"), 12);
        var y2 = MakeState();
        Choose(y2, "youngTurks", 1);
        Assert.Equal(6.5, Mil(y2, "Ottoman Empire"), 12);
    }

    [Fact]
    public void MexicanRevolutionStepsFranchiseAndXinhaiChangesGovernment()
    {
        var m = MakeState();
        Assert.True(Events.Handlers["mexicanRevolution"].Condition!(m));
        Choose(m, "mexicanRevolution", 0);
        Assert.Equal(1.0, Js.Num(((JsObject)Country(m, "Mexico")["reforms"]!).Get("vote")), 12);
        Assert.Equal(4.0, Mil(m, "Mexico"), 12);
        var m2 = MakeState();
        ((JsObject)Country(m2, "Mexico")["reforms"]!)["vote"] = 3.0;
        Choose(m2, "mexicanRevolution", 0);
        Assert.Equal(3.0, Js.Num(((JsObject)Country(m2, "Mexico")["reforms"]!).Get("vote")), 12);
        var m3 = MakeState();
        Choose(m3, "mexicanRevolution", 1);
        Assert.Equal(6.5, Mil(m3, "Mexico"), 12);

        var x = MakeState();
        Assert.True(Events.Handlers["xinhai"].Condition!(x));
        Choose(x, "xinhai", 0);
        Assert.Equal("dem", Country(x, "Qing China").Get("gov"));
        Assert.Equal(4.0, Mil(x, "Qing China"), 12);
        Assert.False(Events.Handlers["xinhai"].Condition!(x));
        var x2 = MakeState();
        Choose(x2, "xinhai", 1);
        Assert.Equal("abs", Country(x2, "Qing China").Get("gov"));
        Assert.Equal(6.5, Mil(x2, "Qing China"), 12);
    }

    [Fact]
    public void TexasAdmissionMovesProvinceAndRelations()
    {
        var s = MakeState();
        var usa = Tag("United States");
        var mex = Tag("Mexico");
        var tex = Tag("Texas");
        Assert.True(Events.Handlers["texasAdmission"].Condition!(s));
        Choose(s, "texasAdmission", 0);
        Assert.Equal(usa, Helpers.P(s, tex)!.Get("o"));
        Assert.Equal(usa, Helpers.P(s, tex)!.Get("ctl"));
        Assert.False(Js.Truthy(Country(s, "Texas").Get("alive")));
        Assert.Equal(-30.0, Js.Num(((JsObject)Country(s, "United States")["rel"]!).Get(mex)), 12);
        Assert.Equal(-30.0, Js.Num(((JsObject)Country(s, "Mexico")["rel"]!).Get(usa)), 12);
        Assert.False(Events.Handlers["texasAdmission"].Condition!(s));
        var s2 = MakeState();
        Choose(s2, "texasAdmission", 1);
        Assert.Equal(tex, Helpers.P(s2, tex)!.Get("o"));
        Assert.Equal(20.0, Js.Num(((JsObject)Country(s2, "United States")["rel"]!).Get(tex)), 12);
        Assert.Equal(20.0, Js.Num(((JsObject)Country(s2, "Texas")["rel"]!).Get(usa)), 12);
        var s3 = MakeState();
        ((List<object?>)Country(s3, "Texas")["war"]!).Add("w1");
        Assert.False(Events.Handlers["texasAdmission"].Condition!(s3));
    }
}
