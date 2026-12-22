#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-EventsDomesticCards (B513): pin the current behaviour of Events.DomesticCards.cs.</summary>
[Collection("Static event tables")]
public sealed class EventsDomesticCardsTests
{
    private static JsObject Country(string tag, string gov = "abs", bool civ = true, double pres = 10, double tr = 100)
        => new()
        {
            ["tag"] = tag, ["n"] = tag, ["alive"] = true, ["ai"] = true, ["civ"] = civ, ["gov"] = gov,
            ["cap"] = "P1", ["pres"] = pres, ["tr"] = tr, ["rel"] = new JsObject(), ["stat"] = new JsObject { ["inc"] = 10.0 },
            ["reforms"] = new JsObject(), ["tech"] = new JsObject(), ["acc"] = new List<object?>(),
            ["war"] = new List<object?>(), ["truce"] = new JsObject(),
        };

    private static JsObject Province(string id, string? owner = null, double x = 0, double y = 0) => new()
    {
        ["id"] = id, ["n"] = id, ["o"] = owner, ["ctl"] = owner, ["pop"] = 100.0,
        ["pops"] = new List<object?>
        {
            new JsObject { ["t"] = "FAR", ["c"] = "test", ["n"] = 100.0, ["mil"] = 1.0 },
        },
        ["x"] = x, ["y"] = y,
    };

    private static State MakeState(params JsObject[] countries)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = 10.0, ["seed"] = 7.0, ["player"] = "AAA", ["price"] = new JsObject(),
            ["msgs"] = new List<object?>(), ["log"] = new List<object?>(), ["armies"] = new List<object?>(),
            ["wars"] = new List<object?>(), ["ev"] = new JsObject(), ["gp"] = new List<object?>(),
            ["c"] = nations, ["prov"] = new JsObject { ["P1"] = Province("P1", "AAA") },
        });
    }

    private static List<string> OptionKeys(JsObject card) =>
        ((List<object?>)card["opts"]!).Cast<JsObject>().Select(option => Js.Str(option.Get("k"))).ToList();

    private static Action OptionRun(JsObject card, string key) =>
        (Action)((JsObject)((List<object?>)card["opts"]!).Cast<JsObject>()
            .Single(option => Js.Str(option.Get("k")) == key))["run"]!;

    [Fact]
    public void RegisterDomesticCardsAttachesWhoAndBuilders()
    {
        Events.RegisterDomesticCards();

        foreach (var id in new[] { "famine", "y1848", "taiping", "civilwar" })
        {
            Assert.True(Events.EventChoiceBuilders.ContainsKey(id));
            Assert.NotNull(Events.Handlers[id].Who);
            Assert.NotNull(Events.Handlers[id].Build);
            Assert.NotNull(Events.Handlers[id].Run);
        }
        var state = MakeState(Country("AAA"));
        Assert.Equal(new[] { "GBR" }, Events.Handlers["famine"].Who!(state));
        Assert.Equal(new[] { "CHI" }, Events.Handlers["taiping"].Who!(state));
        Assert.Equal(new[] { "USA" }, Events.Handlers["civilwar"].Who!(state));
        Assert.Empty(Events.Handlers["y1848"].Who!(state));
    }

    [Fact]
    public void RevolutionaryCapitalsSelectsEligibleAbsoluteCapitals()
    {
        var a = Country("AAA");
        var b = Country("BBB", civ: false);
        var c = Country("CCC", gov: "const");
        var d = Country("DDD");
        var e = Country("EEE");
        var state = MakeState(a, b, c, d, e);
        var provinces = (JsObject)state.G["prov"]!;
        provinces["P1"] = Province("P1", "AAA", 1400, 400);
        provinces["P2"] = Province("P2", "BBB", 1400, 400);
        provinces["P3"] = Province("P3", "CCC", 1400, 400);
        provinces["P4"] = Province("P4", "DDD", 100, 400);
        provinces["P5"] = Province("P5", "EEE", 1400, 600);
        foreach (var country in new[] { b, c, d, e })
            country["cap"] = country.Get("tag") is "BBB" ? "P2" : country.Get("tag") is "CCC" ? "P3" :
                country.Get("tag") is "DDD" ? "P4" : "P5";
        state.RebuildPList();

        Assert.Equal(new[] { "AAA" }, Events.Handlers["y1848"].Who!(state));
    }

    [Fact]
    public void FamineCardBuildsOptionsAndReliefPaysAndSetsFamine()
    {
        var gbr = Country("GBR");
        var state = MakeState(gbr);
        var card = Events.EventChoiceBuilders["famine"](state)!;

        Assert.Equal("Potato blight in Ireland, 1845", card["title"]);
        Assert.Equal("market", card["def"]);
        Assert.Equal(new[] { "market", "relief" }, OptionKeys(card));

        OptionRun(card, "relief").Invoke();

        Assert.Equal(40.0, Js.Num(gbr["tr"]));
        var famine = Assert.IsType<JsObject>(state.G["famine"]);
        Assert.Equal("IRE", famine["p"]);
        Assert.Equal(34.0, Js.Num(famine["until"]));
        Assert.Equal("Potato blight: famine in Ireland. Relief works and open ports ease it.",
            Js.Str(((JsObject)((List<object?>)state.G["msgs"]!)[0]!)["txt"]));
    }

    [Fact]
    public void RevolutionCardBuildsOptionsAndConstitutionChangesGovernment()
    {
        var country = Country("AAA");
        var state = MakeState(country);
        var card = Events.EventChoiceBuilders["y1848"](state)!;

        Assert.Equal("1848: revolution in the capitals", card["title"]);
        Assert.Equal("ride", card["def"]);
        Assert.Equal(new[] { "ride", "const", "crush" }, OptionKeys(card));

        OptionRun(card, "const").Invoke();

        Assert.Equal("const", country["gov"]);
        Assert.Equal(7.0, Js.Num(country["pres"]));
        var pop = (JsObject)((List<object?>)Helpers.P(state, "P1")!["pops"]!)[0]!;
        Assert.Equal(0.0, Js.Num(pop["mil"]));
        Assert.Equal("1848: AAA grants a constitution.",
            Js.Str(((JsObject)((List<object?>)state.G["msgs"]!)[0]!)["txt"]));
    }

    [Fact]
    public void TaipingCardBuildsFightReliefAndDrillOptions()
    {
        var card = Events.EventChoiceBuilders["taiping"](MakeState(Country("AAA")))!;

        Assert.Equal("The Taiping rising, 1850", card["title"]);
        Assert.Equal("fight", card["def"]);
        Assert.Equal(new[] { "fight", "relief", "west" }, OptionKeys(card));
    }

    [Fact]
    public void CivilWarCardBuildsMobFightAndGoOptions()
    {
        var card = Events.EventChoiceBuilders["civilwar"](MakeState(Country("AAA")))!;

        Assert.Equal("Secession, 1861", card["title"]);
        Assert.Equal("mob", card["def"]);
        Assert.Equal(new[] { "mob", "fight", "go" }, OptionKeys(card));
    }
}
