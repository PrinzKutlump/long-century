#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class EventsUnificationCardsTests
{
    private static readonly string Sardinia = NationTags.Of("Sardinia-Piedmont");
    private static readonly string Austria = NationTags.Of("Austria");
    private static readonly string Prussia = NationTags.Of("Prussia");
    private static readonly string Denmark = NationTags.Of("Denmark");
    private static readonly string France = NationTags.Of("France");

    private static object? Call(string name, params object?[] args) =>
        typeof(Events).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, args);

    private static State StateFor(string player, string countries = "{}") =>
        State.FromCore("""{"t":0,"player":"__PLAYER__","prov":{},"c":__C__}"""
            .Replace("__PLAYER__", player).Replace("__C__", countries));

    private static JsObject Card(string id, State state) => Events.EventChoiceBuilders[id](state)!;

    private static string[] OptionKeys(JsObject card) =>
        ((List<object?>)card["opts"]!).Cast<JsObject>().Select(option => (string)option["k"]!).ToArray();

    [Fact]
    public void ItalyCardsBuildForBothSeatsAndPhases()
    {
        var sardiniaState = StateFor(Sardinia);
        var first = Card("italy1", sardiniaState);
        Assert.Equal("Italy and Austria, 1859", first["title"]);
        Assert.Equal("france", first["def"]);
        Assert.Equal(new[] { "france", "alone", "wait" }, OptionKeys(first));
        var renewal = Card("italy3", sardiniaState);
        Assert.Equal("Italy and Austria, 1866", renewal["title"]);
        Assert.Equal("renew", renewal["def"]);
        Assert.Equal(new[] { "renew", "wait" }, OptionKeys(renewal));

        var austriaState = StateFor(Austria);
        var threatened = Card("italy1", austriaState);
        Assert.Equal("Piedmont threatens Lombardy, 1859", threatened["title"]);
        Assert.Equal("fight", threatened["def"]);
        Assert.Equal(new[] { "fight", "cede" }, OptionKeys(threatened));
        var renewed = Card("italy3", austriaState);
        Assert.Equal("Piedmont renews its claim on Lombardy, 1866", renewed["title"]);
        Assert.Equal("fight", renewed["def"]);
    }

    [Fact]
    public void SardiniaWaitOptionSchedulesRenewalAndImprovesRelations()
    {
        var countries = """{"__SAR__":{"tag":"__SAR__","rel":{"__AUS__":20}},"__AUS__":{"tag":"__AUS__","rel":{}}}"""
            .Replace("__SAR__", Sardinia).Replace("__AUS__", Austria);
        var state = StateFor(Sardinia, countries);
        var card = Card("italy1", state);
        var wait = (JsObject)((List<object?>)card["opts"]!)[2]!;
        Assert.Equal("Wait two more years", wait["label"]);
        ((Action)wait["run"]!).Invoke();
        Assert.Equal(24.0, ((JsObject)state.G["evWait"]!)["italy1"]);
        Assert.Equal(30.0, ((JsObject)((JsObject)state.Nations[Sardinia]!)["rel"]!)[Austria]);
    }

    [Fact]
    public void GermanySchleswigCardsBuildForPrussiaAndDenmark()
    {
        var prussia = Card("germany1", StateFor(Prussia));
        Assert.Equal("Schleswig and Holstein, 1864", prussia["title"]);
        Assert.Equal("both", prussia["def"]);
        Assert.Equal(new[] { "both", "alone", "drop" }, OptionKeys(prussia));
        var denmark = Card("germany1", StateFor(Denmark));
        Assert.Equal("Prussia and Austria march on Schleswig, 1864", denmark["title"]);
        Assert.Equal("fight", denmark["def"]);
        Assert.Equal(new[] { "fight", "cede", "help" }, OptionKeys(denmark));
    }

    [Fact]
    public void GermanyLeadershipCardsBuildForBothPhasesAndSeats()
    {
        var prussiaState = StateFor(Prussia);
        var first = Card("germany2", prussiaState);
        Assert.Equal("Who leads Germany? 1866", first["title"]);
        Assert.Equal("war", first["def"]);
        Assert.Equal(new[] { "war", "wait" }, OptionKeys(first));
        var successor = Card("germany4", prussiaState);
        Assert.Equal("Who leads Germany? 1868", successor["title"]);
        Assert.Equal("war", successor["def"]);

        var austriaState = StateFor(Austria);
        var firstAustria = Card("germany2", austriaState);
        Assert.Equal("Prussia wants the leadership of Germany, 1866", firstAustria["title"]);
        Assert.Equal("war", firstAustria["def"]);
        Assert.Equal(new[] { "war", "yield" }, OptionKeys(firstAustria));
        var nextAustria = Card("germany4", austriaState);
        Assert.Equal("Prussia renews its claim to lead Germany, 1868", nextAustria["title"]);
        Assert.Equal("war", nextAustria["def"]);
    }

    [Fact]
    public void EmsCardsBuildForPrussiaAndFrance()
    {
        var prussia = Card("germany3", StateFor(Prussia));
        Assert.Equal("The Ems telegram, 1870", prussia["title"]);
        Assert.Equal("war", prussia["def"]);
        Assert.Equal(new[] { "war", "peace" }, OptionKeys(prussia));
        var france = Card("germany3", StateFor(France));
        Assert.Equal("Prussia and the Spanish throne, 1870", france["title"]);
        Assert.Equal("war", france["def"]);
        Assert.Equal(new[] { "war", "back" }, OptionKeys(france));
    }

    [Fact]
    public void RegistrationAttachesBuildersAndWhoListsForEveryCard()
    {
        var expected = new Dictionary<string, string[]>
        {
            ["italy1"] = new[] { Sardinia, Austria },
            ["italy3"] = new[] { Sardinia, Austria },
            ["germany1"] = new[] { Prussia, Denmark },
            ["germany2"] = new[] { Prussia, Austria },
            ["germany3"] = new[] { Prussia, France },
            ["germany4"] = new[] { Prussia, Austria },
        };
        foreach (var (id, who) in expected)
        {
            var handler = Events.Handlers[id];
            Assert.NotNull(handler.Who);
            Assert.NotNull(handler.Build);
            Assert.NotNull(handler.Run);
            Assert.Equal(who, handler.Who!(StateFor(who[0])));
            Assert.True(Events.EventChoiceBuilders.ContainsKey(id));
            Assert.Equal(handler.Build!(StateFor(who[0]))["title"],
                Events.EventChoiceBuilders[id](StateFor(who[0]))!["title"]);
        }
    }

    [Fact]
    public void NationTagAndFormableTagReadDataTables()
    {
        Assert.Equal(NationTags.Of("Sardinia-Piedmont"), Call("NationTag", "Sardinia-Piedmont"));
        Assert.Equal(NationTags.Of("United Kingdom"), Call("NationTag", "United Kingdom"));
        var unify = (JsObject)Tables.Get("UNIFY")!;
        Assert.Equal(unify.Keys.ElementAt(0), Call("FormableTag", 0));
        Assert.Equal(unify.Keys.ElementAt(1), Call("FormableTag", 1));
    }

    [Fact]
    public void AdjustRelationAddsToExistingOrStartsFromZero()
    {
        var state = State.FromCore(
            """{"t":0,"prov":{},"c":{"AAA":{"tag":"AAA","rel":{"BBB":10}},"BBB":{"tag":"BBB","rel":{}}}}""");
        Call("AdjustRelation", state, "AAA", "BBB", 5.0);
        Assert.Equal(15.0, ((JsObject)((JsObject)state.Nations["AAA"]!)["rel"]!)["BBB"]);
        Call("AdjustRelation", state, "AAA", "CCC", 2.5);
        Assert.Equal(2.5, ((JsObject)((JsObject)state.Nations["AAA"]!)["rel"]!)["CCC"]);
        Call("AdjustRelation", state, "AAA", "BBB", -5.0);
        Assert.Equal(10.0, ((JsObject)((JsObject)state.Nations["AAA"]!)["rel"]!)["BBB"]);
    }

    [Fact]
    public void RecordUnificationSetsRouteAndKeepsOtherRoutes()
    {
        var state = State.FromCore("""{"t":0,"prov":{},"c":{}}""");
        Call("RecordUnification", state, "ITA", "SAR");
        Assert.Equal("SAR", ((JsObject)state.G["unif"]!)["ITA"]);
        Call("RecordUnification", state, "GER", "PRU");
        var routes = (JsObject)state.G["unif"]!;
        Assert.Equal("SAR", routes["ITA"]);
        Assert.Equal("PRU", routes["GER"]);
        Call("RecordUnification", state, "ITA", "PIE");
        Assert.Equal("PIE", ((JsObject)state.G["unif"]!)["ITA"]);
    }

    [Fact]
    public void DeclareConquestReturnsNullWhenNationsAreMissing()
    {
        var state = State.FromCore("""{"t":0,"prov":{},"c":{}}""");
        Assert.Null(Call("DeclareConquest", state, "AAA", "BBB", "IRE"));
    }
}
