#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-HistoryPoliticalDecisions (B513): pins PoliticalDecisions registrations and effects.</summary>
[Collection("Static event tables")]
public sealed class HistoryPoliticalDecisionsTests
{
    private static JsObject Country(string tag, string name, bool alive = true, bool civ = false) => new()
    {
        ["tag"] = tag, ["n"] = name, ["alive"] = alive, ["civ"] = civ, ["cap"] = "P1",
        ["tr"] = 100.0, ["pres"] = 10.0, ["rp"] = 0.0, ["stat"] = new JsObject { ["inc"] = 10.0 },
        ["rel"] = new JsObject(), ["inf"] = new JsObject(), ["acc"] = new List<object?>(),
        ["war"] = new List<object?>(), ["tech"] = new JsObject(), ["reforms"] = new JsObject(),
    };

    private static JsObject Province(string id, string name, string owner, params JsObject[] pops) => new()
    {
        ["id"] = id, ["n"] = name, ["o"] = owner, ["ctl"] = owner, ["core"] = new List<object?> { owner },
        ["build"] = new List<object?>(), ["pops"] = pops.Cast<object?>().ToList(), ["pop"] = 100.0,
    };

    private static JsObject Pop(string culture, double mil) => new()
    {
        ["t"] = "FAR", ["c"] = culture, ["n"] = 10.0, ["mil"] = mil, ["id"] = new JsObject(),
    };

    private static State Build(JsObject countries, JsObject provinces, double t = 100)
    {
        var g = new JsObject
        {
            ["t"] = t, ["seed"] = 7.0, ["player"] = null, ["c"] = countries, ["prov"] = provinces,
            ["armies"] = new List<object?>(), ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
            ["wars"] = new List<object?>(), ["ev"] = new JsObject(), ["gp"] = new List<object?>(),
        };
        return new State(g);
    }

    private static void RunOption(State state, string id, int index)
    {
        var card = Events.EventChoiceBuilders[id](state)!;
        var options = (List<object?>)card["opts"]!;
        ((Action)((JsObject)options[index]!)["run"]!)();
    }

    [Fact]
    public void RegisterPoliticalDecisionsInstallsAllHandlers()
    {
        History.RegisterPoliticalDecisions();
        var state = Build(new JsObject(), new JsObject());
        var ids = new[] { "influenza1918", "zollverein", "polish1863", "meijiChoice", "congoReform", "washingtonNaval" };
        foreach (var id in ids)
        {
            Assert.True(Events.Handlers.ContainsKey(id));
            if (id == "influenza1918") continue;
            Assert.True(Events.EventChoiceBuilders.ContainsKey(id));
            var card = Events.EventChoiceBuilders[id](state)!;
            Assert.Equal(2, ((List<object?>)card["opts"]!).Count);
            Assert.NotEmpty(Js.Str(card.Get("title")));
        }
        Assert.Equal(new[] { NationDataIds.Pru }, Events.Handlers["zollverein"].Who!(state));
        Assert.Equal(new[] { NationDataIds.Rus }, Events.Handlers["polish1863"].Who!(state));
        Assert.Equal(new[] { NationDataIds.Bel }, Events.Handlers["congoReform"].Who!(state));
    }

    [Fact]
    public void Influenza1918SetsUntilAndMessage()
    {
        var state = Build(new JsObject(), new JsObject(), 100);
        var result = Events.Handlers["influenza1918"].Run!(state);
        Assert.Null(result);
        Assert.Equal(112.0, Js.Num(state.G.Get("influenzaUntil")));
        var message = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["msgs"]!));
        Assert.Equal("politics", Js.Str(message.Get("cat")));
        Assert.Equal("Influenza pandemic: population growth falls for twelve months. Hospitals reduce the demographic penalty.",
            Js.Str(message.Get("txt")));
    }

    [Fact]
    public void ZollvereinFoundInfluencesGermanNationsAndRecordsDecision()
    {
        var pru = NationDataIds.Pru;
        var countries = new JsObject
        {
            [pru] = Country(pru, "Prussia"),
            ["SAA"] = Country("SAA", "German Ally"),
            ["SAB"] = Country("SAB", "German Great Power"),
            ["SAC"] = Country("SAC", "German Dead"),
            ["SAD"] = Country("SAD", "French"),
        };
        var ally = (JsObject)countries["SAA"]!;
        ally["cul"] = "german";
        ((JsObject)ally["inf"]!)[pru] = 5.0;
        ((JsObject)ally["rel"]!)[pru] = 10.0;
        var great = (JsObject)countries["SAB"]!;
        great["cul"] = "german";
        ((JsObject)countries["SAC"]!)["alive"] = false;
        ((JsObject)countries["SAC"]!)["cul"] = "german";
        ((JsObject)countries["SAD"]!)["cul"] = "french";
        var state = Build(countries, new JsObject());
        state.G["gp"] = new List<object?> { "SAB" };
        RunOption(state, "zollverein", 0);
        Assert.Equal(35.0, Js.Num(((JsObject)ally["inf"]!).Get(pru)));
        Assert.Equal(30.0, Js.Num(((JsObject)ally["rel"]!).Get(pru)));
        Assert.False(((JsObject)great["inf"]!).ContainsKey(pru));
        var decisions = (JsObject)state.G["decDone"]!;
        Assert.Equal(new object?[] { "zoll" }, ((List<object?>)decisions[pru]!).ToArray());
        var log = (List<object?>)state.G["log"]!;
        Assert.Equal("Prussia enacts: Found the Zollverein.", Js.Str(((JsObject)log[0]!).Get("txt")));
        Assert.Equal(1.0, Js.Num(state.G.Get("popV")));
    }

    [Fact]
    public void PolishUprisingOptionsClampPolishMilitancy()
    {
        var tag = NationDataIds.Rus;
        var war = NationDataIds.War;
        var countries = new JsObject { [tag] = Country(tag, "Russia") };
        var provinces = new JsObject
        {
            [war] = Province(war, "Warsaw", tag, Pop("polish", 5.0), Pop("other", 5.0)),
        };
        var state = Build(countries, provinces);
        ((JsObject)countries[tag]!)["cap"] = war;
        RunOption(state, "polish1863", 0);
        var country = (JsObject)countries[tag]!;
        var pops = ((List<object?>)((JsObject)provinces[war]!)["pops"]!).Cast<JsObject>().ToArray();
        Assert.Equal(90.0, Js.Num(country.Get("tr")));
        Assert.Equal(4.0, Js.Num(pops[0].Get("mil")));
        Assert.Equal(5.0, Js.Num(pops[1].Get("mil")));
        Assert.False(state.G.ContainsKey("decDone"));

        var raiseCountries = new JsObject { [tag] = Country(tag, "Russia") };
        var raiseProvinces = new JsObject
        {
            [war] = Province(war, "Warsaw", tag, Pop("polish", 9.5), Pop("other", 5.0)),
        };
        var raiseState = Build(raiseCountries, raiseProvinces);
        ((JsObject)raiseCountries[tag]!)["cap"] = war;
        RunOption(raiseState, "polish1863", 1);
        var raised = ((List<object?>)((JsObject)raiseProvinces[war]!)["pops"]!).Cast<JsObject>().ToArray();
        Assert.Equal(10.0, Js.Num(raised[0].Get("mil")));
        Assert.Equal(5.0, Js.Num(raised[1].Get("mil")));
        Assert.Equal(100.0, Js.Num(((JsObject)raiseCountries[tag]!).Get("tr")));
    }

    [Fact]
    public void MeijiChoiceRetainShogunateSetsHoldAndLowersCapitalMilitancy()
    {
        var tag = NationDataIds.Jap;
        var countries = new JsObject { [tag] = Country(tag, "Japan") };
        var capital = Province("P1", "Capital", tag, Pop("x", 0.2), Pop("x", 5.0));
        var state = Build(countries, new JsObject { ["P1"] = capital }, 400);
        var country = (JsObject)countries[tag]!;
        country["hold"] = 0.0;
        RunOption(state, "meijiChoice", 1);
        Assert.Equal(520.0, Js.Num(country.Get("hold")));
        var pops = ((List<object?>)capital["pops"]!).Cast<JsObject>().ToArray();
        Assert.Equal(0.0, Js.Num(pops[0].Get("mil")));
        Assert.Equal(4.6, Js.Num(pops[1].Get("mil")), 9);
        Assert.Equal(100.0, Js.Num(country.Get("tr")));
        Assert.False(state.G.ContainsKey("decDone"));
    }

    [Fact]
    public void CongoReformFundingAndDeclineChangeTreasuryPrestigeAndMilitancy()
    {
        var tag = NationDataIds.Bel;
        State MakeState(out JsObject congo)
        {
            var countries = new JsObject { [tag] = Country(tag, "Belgium") };
            var capital = Province("P1", "Capital", tag, Pop("x", 5.0));
            congo = Province("P2", "Congo Free State", tag, Pop("x", 0.5), Pop("x", 5.0));
            return Build(countries, new JsObject { ["P1"] = capital, ["P2"] = congo }, 400);
        }
        var funding = MakeState(out var congo1);
        RunOption(funding, "congoReform", 0);
        var fundingCountry = (JsObject)((JsObject)funding.G["c"]!)[tag]!;
        Assert.Equal(80.0, Js.Num(fundingCountry.Get("tr")));
        var pops = ((List<object?>)congo1["pops"]!).Cast<JsObject>().ToArray();
        Assert.Equal(0.0, Js.Num(pops[0].Get("mil")));
        Assert.Equal(4.0, Js.Num(pops[1].Get("mil")));

        var decline = MakeState(out var congo2);
        RunOption(decline, "congoReform", 1);
        var declineCountry = (JsObject)((JsObject)decline.G["c"]!)[tag]!;
        Assert.Equal(100.0, Js.Num(declineCountry.Get("tr")));
        Assert.Equal(6.0, Js.Num(declineCountry.Get("pres")));
        var unchanged = ((List<object?>)congo2["pops"]!).Cast<JsObject>().ToArray();
        Assert.Equal(0.5, Js.Num(unchanged[0].Get("mil")));
        Assert.Equal(5.0, Js.Num(unchanged[1].Get("mil")));
    }

    [Fact]
    public void WashingtonNavalTreatyChangesRelationsAndPrestige()
    {
        var jap = NationDataIds.Jap;
        var usa = NationDataIds.Usa;
        var gbr = NationDataIds.Gbr;
        State MakeState()
        {
            var japan = Country(jap, "Japan", civ: true);
            var america = Country(usa, "America");
            var britain = Country(gbr, "Britain");
            ((JsObject)japan["rel"]!)[usa] = 10.0;
            ((JsObject)japan["rel"]!)[gbr] = 10.0;
            ((JsObject)america["rel"]!)[jap] = 5.0;
            ((JsObject)britain["rel"]!)[jap] = 6.0;
            return Build(new JsObject { [jap] = japan, [usa] = america, [gbr] = britain }, new JsObject());
        }
        var support = MakeState();
        RunOption(support, "washingtonNaval", 0);
        var supportJapan = (JsObject)((JsObject)support.G["c"]!)[jap]!;
        var supportUsa = (JsObject)((JsObject)support.G["c"]!)[usa]!;
        var supportGbr = (JsObject)((JsObject)support.G["c"]!)[gbr]!;
        Assert.Equal(25.0, Js.Num(((JsObject)supportJapan["rel"]!).Get(usa)));
        Assert.Equal(25.0, Js.Num(((JsObject)supportJapan["rel"]!).Get(gbr)));
        Assert.Equal(20.0, Js.Num(((JsObject)supportUsa["rel"]!).Get(jap)));
        Assert.Equal(21.0, Js.Num(((JsObject)supportGbr["rel"]!).Get(jap)));

        var outside = MakeState();
        RunOption(outside, "washingtonNaval", 1);
        var outsideJapan = (JsObject)((JsObject)outside.G["c"]!)[jap]!;
        var outsideUsa = (JsObject)((JsObject)outside.G["c"]!)[usa]!;
        Assert.Equal(12.0, Js.Num(outsideJapan.Get("pres")));
        Assert.Equal(-5.0, Js.Num(((JsObject)outsideJapan["rel"]!).Get(usa)));
        Assert.Equal(-10.0, Js.Num(((JsObject)outsideUsa["rel"]!).Get(jap)));
        Assert.Equal(10.0, Js.Num(((JsObject)outsideJapan["rel"]!).Get(gbr)));
    }
}
