#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

[Collection("Static event tables")]
public sealed class EventsHistoricalCardsTests
{
    private static string Tag(string name) =>
        Js.Str(((List<object?>)((JsObject)Tables.Data["WORLD"]!)["nats"]!)
            .Cast<JsObject>().First(row => Js.Str(row.Get("n")) == name).Get("tag"));

    private static string Name(string tag) =>
        Js.Str(((List<object?>)((JsObject)Tables.Data["WORLD"]!)["nats"]!)
            .Cast<JsObject>().First(row => Js.Str(row.Get("tag")) == tag).Get("n"));

    private static readonly string Rus = Tag("Russia");
    private static readonly string Ott = Tag("Ottoman Empire");
    private static readonly string Gbr = Tag("United Kingdom");
    private static readonly string Fra = Tag("France");
    private static readonly string Jap = Tag("Japan");
    private static readonly string Aus = Tag("Austria");
    private static readonly string Chi = Tag("Qing China");
    private static readonly string Neutral = Tag("United States");

    private static State NewState()
    {
        var tags = new[] { Rus, Ott, Gbr, Fra, Jap, Aus, Chi, Neutral };
        var countries = new JsObject();
        foreach (var tag in tags)
            countries[tag] = new JsObject
            {
                ["tag"] = tag, ["n"] = Name(tag), ["alive"] = true, ["ai"] = false, ["civ"] = false,
                ["rel"] = new JsObject(), ["war"] = new List<object?>(), ["ally"] = new List<object?>(),
                ["truce"] = new JsObject(), ["pres"] = 10.0, ["tr"] = 100.0,
                ["stat"] = new JsObject { ["inc"] = 10.0 }, ["score"] = new JsObject { ["mil"] = 0.0 },
            };
        JsObject Province(string id, string? owner, double pop = 1.0) => new()
        {
            ["id"] = id, ["o"] = owner, ["ctl"] = owner, ["pop"] = pop, ["f"] = "U",
        };
        var prov = new JsObject
        {
            ["DEL"] = Province("DEL", Gbr), ["CAL"] = Province("CAL", Gbr),
            ["PEK"] = Province("PEK", Chi), ["SEN"] = Province("SEN", null, 2.0),
            ["LAG"] = Province("LAG", null, 1.0),
        };
        return new State(new JsObject
        {
            ["t"] = 400.0, ["seed"] = 7.0, ["player"] = Neutral, ["msgs"] = new List<object?>(),
            ["log"] = new List<object?>(), ["armies"] = new List<object?>(), ["wars"] = new List<object?>(),
            ["ev"] = new JsObject(), ["gp"] = new List<object?> { Gbr, Fra, Aus, Rus },
            ["c"] = countries, ["prov"] = prov,
        });
    }

    private static JsObject Card(State state, string id, string? player = null)
    {
        if (player is not null) state.G["player"] = player;
        return Events.EventChoiceBuilders[id](state)!;
    }

    private static string[] OptionKeys(JsObject card) =>
        ((List<object?>)card["opts"]!).Cast<JsObject>().Select(o => Js.Str(o.Get("k"))).ToArray();

    private static Action OptionRun(State state, string id, string key)
    {
        var card = Card(state, id);
        var option = ((List<object?>)card["opts"]!).Cast<JsObject>().Single(o => Js.Str(o.Get("k")) == key);
        return (Action)option["run"]!;
    }

    [Fact]
    public void RegisterHistoricalCardsRegistersEveryCardAndWho()
    {
        Events.RegisterHistoricalCards();
        var state = NewState();
        Assert.Equal(new[] { Rus, Ott, Gbr, Fra }, Events.Handlers["crimea"].Who!(state));
        Assert.Equal(new[] { Gbr }, Events.Handlers["mutiny"].Who!(state));
        Assert.Equal(new[] { Jap }, Events.Handlers["meiji"].Who!(state));
        Assert.Equal(new[] { Gbr, Fra, Aus, Rus }, Events.Handlers["berlin"].Who!(state));
        Assert.Equal(new[] { Rus, Jap }, Events.Handlers["rjwar"].Who!(state));
        Assert.Equal(new[] { Aus, Rus }, Events.Handlers["balkan"].Who!(state));
        Assert.Equal(new[] { Chi }, Events.Handlers["boxers"].Who!(state));
        foreach (var id in new[] { "crimea", "mutiny", "meiji", "berlin", "rjwar", "balkan", "boxers" })
            Assert.True(Events.EventChoiceBuilders.ContainsKey(id));
    }

    [Fact]
    public void CardBuildersReturnTheExpectedShapeForEachPlayerBranch()
    {
        var state = NewState();
        AssertCard(Card(state, "crimea", Rus), "The Eastern Question, 1853", "war", "war", "talk");
        AssertCard(Card(state, "crimea", Ott), "The Eastern Question, 1853", "war", "war", "yield");
        AssertCard(Card(state, "crimea", Neutral), "Russia moves on the Ottomans, 1853", "stay", "join", "stay");
        AssertCard(Card(state, "mutiny"), "The Indian Mutiny, 1857", "crush", "crush", "reform", "troops");
        AssertCard(Card(state, "meiji"), "The Meiji Restoration, 1868", "west", "west", "old");
        AssertCard(Card(state, "berlin", Gbr), "The Berlin Conference, 1884", "fair", "big", "fair", "out");
        AssertCard(Card(state, "rjwar", Jap), "Manchuria and Korea, 1904", "talk", "strike", "talk");
        AssertCard(Card(state, "rjwar", Rus), "Manchuria and Korea, 1904", "hold", "hold", "talk");
        AssertCard(Card(state, "balkan", Aus), "The Balkan crisis, 1912", "conf", "firm", "conf");
        AssertCard(Card(state, "balkan", Rus), "The Balkan crisis, 1912", "conf", "firm", "conf");
        AssertCard(Card(state, "boxers"), "The Boxers, 1900", "crush", "crush", "back", "help");
        var balkan = Card(state, "balkan", Rus);
        Assert.Equal("Back the Slavs", Js.Str(((JsObject)((List<object?>)balkan["opts"]!)[0]!).Get("label")));
    }

    private static void AssertCard(JsObject card, string title, string def, params string[] keys)
    {
        Assert.Equal(title, Js.Str(card.Get("title")));
        Assert.Equal(def, Js.Str(card.Get("def")));
        Assert.Equal(keys, OptionKeys(card));
    }

    [Fact]
    public void CardOptionRunsApplyTheirEffects()
    {
        var mutiny = NewState();
        OptionRun(mutiny, "mutiny", "crush")();
        Assert.Equal(2, ((List<object?>)mutiny.G["armies"]!).Count);
        Assert.Single((List<object?>)mutiny.G["msgs"]!);

        var meiji = NewState();
        OptionRun(meiji, "meiji", "old")();
        var japan = Helpers.C(meiji, Jap)!;
        Assert.Equal(520.0, Js.Num(japan.Get("hold")));
        Assert.Equal(14.0, Js.Num(japan.Get("pres")));

        var berlin = NewState();
        berlin.G["player"] = Gbr;
        OptionRun(berlin, "berlin", "out")();
        var britain = Helpers.C(berlin, Gbr)!;
        Assert.Equal(120.0, Js.Num(britain.Get("tr")));
        Assert.Equal(9.0, Js.Num(britain.Get("pres")));

        var balkan = NewState();
        balkan.G["player"] = Aus;
        OptionRun(balkan, "balkan", "conf")();
        Assert.Equal(7.0, Js.Num(Helpers.C(balkan, Aus)!.Get("pres")));
        Assert.Equal(15.0, Js.Num(((JsObject)Helpers.C(balkan, Aus)!["rel"]!).Get(Rus)));
        Assert.Equal(15.0, Js.Num(((JsObject)Helpers.C(balkan, Rus)!["rel"]!).Get(Aus)));

        var boxers = NewState();
        OptionRun(boxers, "boxers", "back")();
        var china = Helpers.C(boxers, Chi)!;
        Assert.Equal(15.0, Js.Num(china.Get("pres")));
        Assert.Equal(-30.0, Js.Num(((JsObject)china["rel"]!).Get(Gbr)));
        Assert.Equal(-30.0, Js.Num(((JsObject)Helpers.C(boxers, Gbr)!["rel"]!).Get(Chi)));
    }

    [Fact]
    public void RussoJapaneseRunUsesMilitaryScoreAndDeclaresPrestigeWar()
    {
        var state = NewState();
        state.G["player"] = Jap;
        ((JsObject)Helpers.C(state, Jap)!["score"]!)["mil"] = 100.0;
        Events.Handlers["rjwar"].Run(state);
        var wars = (List<object?>)state.G["wars"]!;
        Assert.Single(wars);
        Assert.Contains(Jap, ((List<object?>)((JsObject)wars[0]!).Get("att")!).Cast<string>());
        Assert.Contains(Rus, ((List<object?>)((JsObject)wars[0]!).Get("def")!).Cast<string>());
    }

    [Fact]
    public void BerlinHandlerAndRestoreMeijiRunTheirEffects()
    {
        var state = NewState();
        Events.Handlers["berlin"].Run(state);
        Assert.Contains("The Berlin Conference", Js.Str(((JsObject)((List<object?>)state.G["msgs"]!)[0]!).Get("txt")));

        var meiji = NewState();
        meiji.G["t"] = 384.0;
        var japan = Helpers.C(meiji, Jap)!;
        japan["pres"] = 10.0;
        Assert.True(Events.RestoreMeiji(meiji, japan));
        Assert.Equal("const", Js.Str(japan.Get("gov")));
        Assert.Equal(7.0, Js.Num(japan.Get("pres")));
    }
}
