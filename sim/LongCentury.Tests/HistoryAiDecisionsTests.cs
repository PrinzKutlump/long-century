#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B546: pin the current behaviour of History.AiDecisions.cs.</summary>
public sealed class HistoryAiDecisionsTests
{
    private static JsObject Country(string tag, bool alive = true, bool ai = true, string gov = "abs",
        bool civ = true, double pres = 10) => new()
    {
        ["tag"] = tag, ["n"] = tag, ["alive"] = alive, ["ai"] = ai, ["gov"] = gov, ["civ"] = civ,
        ["pres"] = pres, ["reforms"] = new JsObject
        {
            ["parties"] = 0.0, ["press"] = 0.0, ["vote"] = 0.0, ["slavery"] = 0.0,
        },
        ["tech"] = new JsObject(), ["rel"] = new JsObject(), ["stat"] = new JsObject(),
    };

    private static State MakeState(double seed, double t, params JsObject[] countries)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = t, ["seed"] = seed, ["player"] = null, ["price"] = new JsObject(),
            ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
            ["armies"] = new List<object?>(), ["wars"] = new List<object?>(),
            ["ev"] = new JsObject(), ["gp"] = new List<object?>(), ["c"] = nations, ["prov"] = new JsObject(),
        });
    }

    private static void AddProvince(State state, string id, string owner, string flags, params JsObject[] pops)
    {
        state.Prov[id] = new JsObject
        {
            ["id"] = id, ["o"] = owner, ["ctl"] = owner, ["f"] = flags,
            ["pops"] = new List<object?>(pops.Cast<object?>()),
        };
        state.RebuildPList();
    }

    private static JsObject Pop(string type, double mil, string? ideology = null) => new()
    {
        ["t"] = type, ["n"] = 100.0, ["mil"] = mil,
        ["id"] = ideology is null ? null : new JsObject { [ideology] = 1.0 },
    };

    private static List<object?> Msgs(State state) => (List<object?>)state.G["msgs"]!;

    [Fact]
    public void AiDecisionsMonthSkipsDeadAndNonAiCountriesWithoutUsingTheRng()
    {
        var dead = Country("dead-a", alive: false);
        var human = Country("human-a", ai: false);
        var state = MakeState(1, 0, dead, human);
        History.AiDecisionsMonth(state);
        Assert.Equal(1.0, Js.Num(state.G.Get("seed")));
        Assert.False(Js.Truthy(state.G.Get("decDone")));
        Assert.Empty(Msgs(state));
        Assert.Empty((List<object?>)state.G["log"]!);
        Assert.Equal("abs", Js.Str(dead.Get("gov")));
        Assert.Equal("abs", Js.Str(human.Get("gov")));
    }

    [Fact]
    public void AiDecisionsMonthAppliesConstitutionAndRecordsTheDecision()
    {
        var tag = "ai-a";
        var country = Country(tag);
        var state = MakeState(1, 0, country);
        AddProvince(state, "P1", tag, "", Pop("FAR", 5, "LIB"), Pop("FAR", 5, "REA"));
        History.AiDecisionsMonth(state);
        Assert.Equal(3031976842.0, Js.Num(state.G.Get("seed")));
        Assert.Equal("const", Js.Str(country.Get("gov")));
        Assert.Equal(12.0, Js.Num(country.Get("elect")));
        var reforms = (JsObject)country["reforms"]!;
        Assert.Equal(1.0, Js.Num(reforms.Get("parties")));
        Assert.Equal(1.0, Js.Num(reforms.Get("press")));
        Assert.Equal(1.0, Js.Num(reforms.Get("vote")));
        Assert.Equal(0.0, Js.Num(reforms.Get("slavery")));
        var pops = (List<object?>)Helpers.P(state, "P1")!["pops"]!;
        Assert.Equal(3.0, Js.Num(((JsObject)pops[0]!).Get("mil")));
        Assert.Equal(6.5, Js.Num(((JsObject)pops[1]!).Get("mil")));
        var done = Assert.IsType<JsObject>(state.G.Get("decDone"));
        Assert.Equal(new object?[] { "const" }, (List<object?>)done[tag]!);
        Assert.Equal(1.0, Js.Num(state.G.Get("popV")));
        Assert.Contains("Grant a constitution", Js.Str(((JsObject)Assert.Single(Msgs(state))!).Get("txt")));
        Assert.Single((List<object?>)state.G["log"]!);
    }

    [Fact]
    public void AiDecisionsMonthConstitutionRequiresCivilisedAbsoluteMonarchy()
    {
        var tag = "ai-a";
        var country = Country(tag, gov: "const");
        var state = MakeState(1, 0, country);
        History.AiDecisionsMonth(state);
        Assert.Equal(3031976842.0, Js.Num(state.G.Get("seed")));
        Assert.True(Js.Truthy(state.G.Get("decDone")));
        Assert.Equal(0, ((JsObject)state.G.Get("decDone")!).Count);
        Assert.Equal("const", Js.Str(country.Get("gov")));
        Assert.Equal(0.0, Js.Num(((JsObject)country["reforms"]!).Get("parties")));
        Assert.Empty(Msgs(state));

        var uncivil = Country(tag, civ: false);
        var other = MakeState(1, 0, uncivil);
        History.AiDecisionsMonth(other);
        Assert.Equal("abs", Js.Str(uncivil.Get("gov")));
        Assert.Equal(0, ((JsObject)other.G.Get("decDone")!).Count);
    }

    [Fact]
    public void AiDecisionsMonthDelaysMonroeSlaveryUntil1866()
    {
        var monroe = Tables.List("DEC").Cast<JsObject>().First(row => Js.Str(row.Get("id")) == "monroe");
        var tag = Js.Str(monroe.Get("tag"));
        var country = Country(tag);
        ((JsObject)country["reforms"]!)["slavery"] = 0.0;
        var early = MakeState(258, 0, country);
        AddProvince(early, "P1", tag, "", Pop("SLA", 1));
        History.AiDecisionsMonth(early);
        Assert.Equal(3455892090.0, Js.Num(early.G.Get("seed")));
        Assert.False(Js.Truthy(early.G.Get("decDone")));
        Assert.Equal(0.0, Js.Num(((JsObject)country["reforms"]!).Get("slavery")));
        Assert.Equal(10.0, Js.Num(country.Get("pres")));

        var laterCountry = Country(tag);
        ((JsObject)laterCountry["reforms"]!)["slavery"] = 0.0;
        var late = MakeState(258, 360, laterCountry);
        AddProvince(late, "P1", tag, "S", Pop("SLA", 1), Pop("ARI", 5));
        AddProvince(late, "P2", tag, "", Pop("ARI", 5));
        History.AiDecisionsMonth(late);
        Assert.Equal(3455892090.0, Js.Num(late.G.Get("seed")));
        Assert.Equal(2.0, Js.Num(((JsObject)laterCountry["reforms"]!).Get("slavery")));
        Assert.Equal(15.0, Js.Num(laterCountry.Get("pres")));
        var p1Pops = (List<object?>)Helpers.P(late, "P1")!["pops"]!;
        Assert.Equal(8.0, Js.Num(((JsObject)p1Pops[1]!).Get("mil")));
        var p2Pops = (List<object?>)Helpers.P(late, "P2")!["pops"]!;
        Assert.Equal(5.0, Js.Num(((JsObject)p2Pops[0]!).Get("mil")));
        var done = Assert.IsType<JsObject>(late.G.Get("decDone"));
        Assert.Equal(new object?[] { "slavery" }, (List<object?>)done[tag]!);
        Assert.Contains("Abolish slavery", Js.Str(((JsObject)Assert.Single(Msgs(late))!).Get("txt")));
    }
}
