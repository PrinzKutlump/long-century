#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;
namespace LongCentury.Tests;
/// <summary>B530: pin the current behaviour of Events.War.cs.</summary>
[Collection("Static event tables")]
public sealed class EventsWarTests
{
    private static string Tag(string name) => NationTags.Of(name);
    private static JsObject Country(string tag, bool alive = true, bool ai = true) => new()
    {
        ["tag"] = tag, ["n"] = tag, ["alive"] = alive ? 1.0 : 0.0, ["ai"] = ai ? 1.0 : 0.0,
        ["war"] = new List<object?>(), ["truce"] = new JsObject(), ["rel"] = new JsObject(),
        ["ally"] = new List<object?>(), ["guar"] = new List<object?>(), ["infamy"] = 0.0,
        ["pres"] = 10.0, ["sphere"] = null, ["overlord"] = null, ["cap"] = null,
    };
    private static JsObject Province(string id, string? owner) => new()
    {
        ["id"] = id, ["n"] = id, ["o"] = owner, ["ctl"] = owner, ["build"] = new List<object?>(),
        ["core"] = owner is null ? new List<object?>() : new List<object?> { owner },
    };
    private static State MakeState(double seed, string? player, params JsObject[] countries)
    {
        foreach (var country in countries)
            foreach (var other in countries)
                if (!ReferenceEquals(country, other))
                    ((JsObject)country["rel"]!)[Js.Str(other.Get("tag"))] = 0.0;
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = 10.0, ["seed"] = seed, ["player"] = player, ["price"] = new JsObject(),
            ["msgs"] = new List<object?>(), ["log"] = new List<object?>(), ["armies"] = new List<object?>(),
            ["wars"] = new List<object?>(), ["ev"] = new JsObject(), ["gp"] = new List<object?>(),
            ["c"] = nations, ["prov"] = new JsObject(),
        });
    }
    private static void Add(State state, params JsObject[] provinces)
    {
        foreach (var province in provinces) state.Prov[Js.Str(province.Get("id"))] = province;
        state.RebuildPList();
    }
    private static List<object?> List(object? value) => (List<object?>)value!;
    private static JsObject Card(State state) => Assert.IsType<JsObject>(state.G.Get("card"));
    private static string Text(State state, int index) => Js.Str(((JsObject)List(state.G["msgs"]!)[index]!).Get("txt"));
    private static string[] OptionKeys(JsObject card) =>
        List(card["opts"]!).Cast<JsObject>().Select(option => Js.Str(option.Get("k"))).ToArray();
    [Fact]
    public void PullInJoinsAiAllyAndOffersTheHumanSeatADecision()
    {
        var fra = Tag("France");
        var pru = Tag("Prussia");
        var aut = Tag("Austria");
        var gbr = Tag("United Kingdom");
        var state = MakeState(7, null, Country(fra), Country(pru), Country(aut));
        var war = new JsObject { ["id"] = "w1", ["att"] = new List<object?> { fra }, ["def"] = new List<object?> { pru } };
        Events.PullIn(state, war, aut, 2);
        Assert.Equal(new[] { pru, aut }, List(war["def"]!).Cast<string>());
        Assert.Equal(new[] { "w1" }, List(Helpers.C(state, aut)!["war"]!).Cast<string>());
        Assert.False(Js.Truthy(state.G.Get("card")));
        var human = MakeState(7, gbr, Country(fra), Country(pru), Country(gbr, ai: false));
        var humanWar = new JsObject { ["id"] = "w1", ["att"] = new List<object?> { fra }, ["def"] = new List<object?> { pru } };
        Events.PullIn(human, humanWar, gbr, 1);
        var card = Card(human);
        var context = (JsObject)card["ctx"]!;
        Assert.Equal("join", context["a"]);
        Assert.Equal("w1", context["w"]);
        Assert.Equal(gbr, context["t"]);
        Assert.Equal(1.0, context["side"]);
        Assert.Equal("Called into a war", card["title"]);
        Assert.Equal($"{fra} and {pru} are at war, and {fra} calls on us.", card["txt"]);
        Assert.Equal(new[] { fra }, List(humanWar["att"]!).Cast<string>());
        Assert.Empty(List(Helpers.C(human, gbr)!["war"]!));
    }
    [Fact]
    public void ToSphereSetsTheSphereForAiAndAsksTheHumanSeat()
    {
        var fra = Tag("France");
        var pru = Tag("Prussia");
        var gbr = Tag("United Kingdom");
        var state = MakeState(7, null, Country(fra), Country(pru));
        var pruCountry = Helpers.C(state, pru)!;
        pruCountry["overlord"] = "old";
        Events.ToSphere(state, pru, fra);
        Assert.Equal(fra, pruCountry["sphere"]);
        Assert.Null(pruCountry["overlord"]);
        Assert.False(Js.Truthy(state.G.Get("card")));
        var human = MakeState(7, gbr, Country(fra), Country(gbr, ai: false));
        var gbrCountry = Helpers.C(human, gbr)!;
        gbrCountry["sphere"] = "old";
        Events.ToSphere(human, gbr, fra);
        var card = Card(human);
        var context = (JsObject)card["ctx"]!;
        Assert.Equal("sphere", context["a"]);
        Assert.Equal(gbr, context["t"]);
        Assert.Equal(fra, context["lord"]);
        Assert.Equal("A great neighbour offers its leadership", card["title"]);
        Assert.Equal($"{fra} claims leadership over us.", card["txt"]);
        Assert.Equal(new[] { "yes", "no" }, OptionKeys(card));
        Assert.Equal("old", gbrCountry["sphere"]);
        var dead = MakeState(7, null, Country(fra), Country(pru, alive: false));
        Events.ToSphere(dead, pru, fra);
        Assert.Null(Helpers.C(dead, pru)!["sphere"]);
        Assert.False(Js.Truthy(dead.G.Get("card")));
    }
    [Fact]
    public void ToAnnexTransfersAllProvincesForAiAndAsksTheHumanSeat()
    {
        var fra = Tag("France");
        var aut = Tag("Austria");
        var gbr = Tag("United Kingdom");
        var state = MakeState(7, null, Country(fra), Country(aut));
        Add(state, Province("P1", aut), Province("P2", aut));
        Events.ToAnnex(state, fra, aut, null);
        Assert.Equal(fra, Helpers.P(state, "P1")!["o"]);
        Assert.Equal(fra, Helpers.P(state, "P2")!["o"]);
        Assert.False(Js.Truthy(Helpers.C(state, aut)!.Get("alive")));
        Assert.Equal($"{aut} has ceased to exist.", Text(state, 0));
        var human = MakeState(7, gbr, Country(fra), Country(gbr, ai: false));
        Add(human, Province("P1", gbr));
        Events.ToAnnex(human, fra, gbr, "");
        var card = Card(human);
        var context = (JsObject)card["ctx"]!;
        Assert.Equal("annex", context["a"]);
        Assert.Equal(fra, context["lord"]);
        Assert.Equal(gbr, context["t"]);
        Assert.Equal("Union with " + fra, card["title"]);
        Assert.Equal($"{fra} asks us to join it outright.", card["txt"]);
        Assert.Equal(gbr, Helpers.P(human, "P1")!["o"]);
        var custom = MakeState(7, gbr, Country(fra), Country(gbr, ai: false));
        Events.ToAnnex(custom, fra, gbr, "A chosen union");
        Assert.Equal("A chosen union", Card(custom)["title"]);
    }
    [Fact]
    public void DecRunIgnoresNonYesAndJoinsTheListedWar()
    {
        var fra = Tag("France");
        var pru = Tag("Prussia");
        var aut = Tag("Austria");
        var bel = Tag("Belgium");
        var state = MakeState(7, null, Country(fra), Country(pru), Country(aut), Country(bel, alive: false));
        List(state.G["wars"]!).Add(new JsObject
        {
            ["id"] = "w5", ["att"] = new List<object?> { fra }, ["def"] = new List<object?> { pru },
        });
        var context = new JsObject { ["a"] = "join", ["w"] = "w5", ["t"] = aut, ["side"] = 1.0 };
        Events.DecRun(state, context, "no");
        var war = (JsObject)List(state.G["wars"]!)[0]!;
        Assert.DoesNotContain(aut, List(war["att"]!).Cast<string>());
        Events.DecRun(state, context, "yes");
        Assert.Equal(new[] { fra, aut }, List(war["att"]!).Cast<string>());
        Assert.Equal(new[] { "w5" }, List(Helpers.C(state, aut)!["war"]!).Cast<string>());
        Events.DecRun(state, new JsObject { ["a"] = "join", ["w"] = "nope", ["t"] = aut, ["side"] = 2.0 }, "yes");
        Events.DecRun(state, new JsObject { ["a"] = "join", ["w"] = "w5", ["t"] = bel, ["side"] = 2.0 }, "yes");
        Assert.Equal(new[] { pru }, List(war["def"]!).Cast<string>());
        Assert.Empty(List(Helpers.C(state, bel)!["war"]!));
    }
    [Fact]
    public void DecRunSphereAndAnnexBranchesCheckAlive()
    {
        var fra = Tag("France");
        var pru = Tag("Prussia");
        var aut = Tag("Austria");
        var deadTag = Tag("Belgium");
        var state = MakeState(7, null, Country(fra), Country(pru), Country(aut), Country(deadTag, alive: false));
        Add(state, Province("P1", aut), Province("P2", pru));
        var pruCountry = Helpers.C(state, pru)!;
        pruCountry["overlord"] = "old";
        Events.DecRun(state, new JsObject { ["a"] = "sphere", ["t"] = pru, ["lord"] = fra }, "yes");
        Assert.Equal(fra, pruCountry["sphere"]);
        Assert.Null(pruCountry["overlord"]);
        Events.DecRun(state, new JsObject { ["a"] = "sphere", ["t"] = deadTag, ["lord"] = fra }, "yes");
        Assert.Null(Helpers.C(state, deadTag)!["sphere"]);
        Events.DecRun(state, new JsObject { ["a"] = "annex", ["lord"] = fra, ["t"] = aut }, "yes");
        Assert.Equal(fra, Helpers.P(state, "P1")!["o"]);
        Assert.False(Js.Truthy(Helpers.C(state, aut)!.Get("alive")));
        Events.DecRun(state, new JsObject { ["a"] = "annex", ["lord"] = deadTag, ["t"] = pru }, "yes");
        Assert.Equal(pru, Helpers.P(state, "P2")!["o"]);
        Assert.True(Js.Truthy(pruCountry.Get("alive")));
    }
    [Fact]
    public void DecRunPlebisciteAnnexSphereAndHooks()
    {
        var fra = Tag("France");
        var aut = Tag("Austria");
        var state = MakeState(7, null, Country(fra), Country(aut));
        Add(state, Province("P1", aut));
        Events.DecRun(state, new JsObject { ["a"] = "plebiscite", ["to"] = fra, ["id"] = "P1" }, "yes");
        Assert.Equal(fra, Helpers.P(state, "P1")!["o"]);
        Assert.Equal($"A plebiscite joins P1 to {fra}.", Text(state, 0));
        var annex = MakeState(7, null, Country(fra), Country(aut));
        Add(annex, Province("P1", aut));
        Events.DecRun(annex, new JsObject { ["a"] = "annexSphere", ["lord"] = fra, ["t"] = aut }, "yes");
        Assert.Equal(fra, Helpers.P(annex, "P1")!["o"]);
        Assert.Equal(5.0, Js.Num(Helpers.C(annex, fra)!["infamy"]));
        Assert.Equal($"{aut} is annexed by {fra}.", Text(annex, 0));
        var oldWesternise = Events.Westernise;
        var oldCompany = Events.CompanyLahore;
        try
        {
            State? westernised = null;
            string? westernisedTag = null;
            Events.Westernise = (s, t) => { westernised = s; westernisedTag = t; };
            Events.DecRun(state, new JsObject { ["a"] = "westernise", ["t"] = aut }, "yes");
            Assert.Same(state, westernised);
            Assert.Equal(aut, westernisedTag);
            State? company = null;
            Events.CompanyLahore = s => company = s;
            Events.DecRun(state, new JsObject { ["a"] = "companyLahore" }, "yes");
            Assert.Same(state, company);
        }
        finally
        {
            Events.Westernise = oldWesternise;
            Events.CompanyLahore = oldCompany;
        }
    }
    [Fact]
    public void PlebisciteAsksHumanOwnerAndTransfersImmediatelyForAiOwner()
    {
        var fra = Tag("France");
        var pru = Tag("Prussia");
        var aut = Tag("Austria");
        var deadTarget = Tag("Belgium");
        var human = MakeState(7, pru, Country(fra), Country(pru, ai: false));
        Add(human, Province("P1", pru));
        Assert.True(Events.Plebiscite(human, fra, "P1"));
        var card = Card(human);
        var context = (JsObject)card["ctx"]!;
        Assert.Equal("plebiscite", context["a"]);
        Assert.Equal(fra, context["to"]);
        Assert.Equal("P1", context["id"]);
        Assert.Equal("A plebiscite in P1", card["title"]);
        Assert.Equal($"The people of P1 are asked whether they wish to join {fra}.", card["txt"]);
        Assert.Equal(new[] { "yes", "no" }, OptionKeys(card));
        Assert.Equal(pru, Helpers.P(human, "P1")!["o"]);
        Events.CardChoose(human, "yes");
        Assert.Equal(fra, Helpers.P(human, "P1")!["o"]);
        var ai = MakeState(7, null, Country(fra), Country(aut), Country(deadTarget, alive: false));
        Add(ai, Province("P2", aut), Province("P3", null), Province("P4", fra), Province("P5", aut));
        Assert.True(Events.Plebiscite(ai, fra, "P2"));
        Assert.Equal(fra, Helpers.P(ai, "P2")!["o"]);
        Assert.Equal($"A plebiscite joins P2 to {fra}.", Text(ai, 0));
        Assert.False(Events.Plebiscite(ai, fra, "P3"));
        Assert.Null(Helpers.P(ai, "P3")!["o"]);
        Assert.False(Events.Plebiscite(ai, fra, "P4"));
        Assert.False(Events.Plebiscite(ai, deadTarget, "P5"));
        Assert.Equal(aut, Helpers.P(ai, "P5")!["o"]);
    }
    [Fact]
    public void EvWarDeclaresWarAndPullsInJoinersByChance()
    {
        var fra = Tag("France");
        var pru = Tag("Prussia");
        var gbr = Tag("United Kingdom");
        var aut = Tag("Austria");
        var bel = Tag("Belgium");
        var state = MakeState(51, null, Country(fra), Country(pru), Country(gbr), Country(aut), Country(bel, alive: false));
        var goal = new JsObject { ["k"] = "humble", ["tag"] = pru, ["hist"] = 1.0, ["managed"] = 1.0 };
        var war = Events.EvWar(state, fra, pru, goal, new[] { fra, bel, gbr }, new[] { aut });
        Assert.NotNull(war);
        Assert.Equal(new[] { fra }, List(war!["att"]!).Cast<string>());
        Assert.Equal(new[] { pru, gbr }, List(war["def"]!).Cast<string>());
        Assert.Equal("w100", war["id"]);
        Assert.Empty(List(Helpers.C(state, aut)!["war"]!));
        var noChance = MakeState(12800, null, Country(fra), Country(pru), Country(gbr));
        var lonely = Events.EvWar(noChance, fra, pru, goal, new[] { gbr });
        Assert.NotNull(lonely);
        Assert.Equal(new[] { pru }, List(lonely!["def"]!).Cast<string>());
        Assert.Null(Events.EvWar(MakeState(7, null, Country(fra), Country(pru)), fra, pru,
            new JsObject { ["k"] = "nonsense" }));
    }
    [Fact]
    public void CrimeaDeclaresTheHistoricWarAndCallsItsDefenders()
    {
        var rus = Tag("Russia");
        var ott = Tag("Ottoman Empire");
        var gbr = Tag("United Kingdom");
        var fra = Tag("France");
        var state = MakeState(7, null, Country(rus), Country(ott), Country(gbr), Country(fra));
        var war = Events.Crimea(state);
        Assert.NotNull(war);
        Assert.Equal("w100", war!["id"]);
        Assert.Equal(new[] { rus }, List(war["att"]!).Cast<string>());
        Assert.Equal(new[] { ott, gbr, fra }, List(war["def"]!).Cast<string>());
        var goal = (JsObject)war["goal"]!;
        Assert.Equal("humble", goal["k"]);
        Assert.Equal(ott, goal["tag"]);
        Assert.Equal(1.0, Js.Num(goal["hist"]));
    }
}
