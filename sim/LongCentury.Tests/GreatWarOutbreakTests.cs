#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

[Collection("Static event tables")]
public sealed class GreatWarOutbreakTests
{
    [Theory]
    [InlineData(-26, true, true)]
    [InlineData(-25, true, false)]
    [InlineData(-26, false, false)]
    public void AiDispatchRequiresHostilityAndRivalGreatPowerBlocs(int relations, bool rivalBloc, bool outbreak)
    {
        var state = Crisis();
        ((JsObject)state.Nations["AUS"]!)["rel"] = new JsObject { ["SER"] = (double)relations };
        if (!rivalBloc) ((JsObject)state.Nations["BBB"]!)["ally"] = new List<object?>();
        Events.EventsMonth(state);

        Assert.False(Js.Truthy(state.G.Get("card")));
        var wars = (List<object?>)state.G["wars"]!;
        if (outbreak)
        {
            var war = Assert.IsType<JsObject>(Assert.Single(wars));
            Assert.Equal(new object?[] { "AUS" }, (List<object?>)war["att"]!);
            Assert.Equal(new object?[] { "SER" }, (List<object?>)war["def"]!);
            var july = Assert.IsType<JsObject>(war.Get("july"));
            Assert.Equal(0.45, ((JsObject)july["wear"]!).Get("AUS"));
            Assert.Equal(0.45, ((JsObject)july["wear"]!).Get("SER"));
            Assert.Empty((JsObject)july["answers"]!);

            state.G["t"] = (double)state.T + 1;
            Events.EventsMonth(state);
            Assert.Equal(new object?[] { "AUS", "AAA" }, (List<object?>)war["att"]!);
            Assert.Equal(new object?[] { "SER", "BBB" }, (List<object?>)war["def"]!);
            Assert.Equal(0.45, ((JsObject)july["wear"]!).Get("BBB"));
        }
        else
        {
            Assert.Empty(wars);
            var austria = (JsObject)state.Nations["AUS"]!;
            Assert.Equal((double)relations + 20, ((JsObject)austria["rel"]!).Get("SER"));
            Assert.Equal(20.0, ((JsObject)austria["rel"]!).Get("RUS"));
            var message = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["msgs"]!));
            Assert.Equal("Austria seeks mediation with Serbia.", message.Get("txt"));
        }
    }

    [Theory]
    [InlineData("0", false)]
    [InlineData("1", true)]
    public void ExistingHumanDispatchKeepsBothChoices(string key, bool outbreak)
    {
        var state = Crisis("AUS");
        Events.EventsMonth(state);

        var card = Assert.IsType<JsObject>(state.G["card"]);
        Assert.Equal("july1914", card.Get("id"));
        Assert.Equal("The July Crisis", card.Get("title"));
        Assert.NotNull(Events.CardChoose(state, key));
        Assert.Equal(outbreak, ((List<object?>)state.G["wars"]!).Count == 1);
    }

    [Theory]
    [InlineData("join", false, "joined")]
    [InlineData("join", true, null)]
    [InlineData("neutral", false, "neutral")]
    public void TreatyPartnerCanJoinOrDeclineAndTheChoiceRechecksCurrentTies(string key, bool removeTie, string? answer)
    {
        var state = Crisis("AAA");
        Events.EventsMonth(state);
        var war = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["wars"]!));
        state.G["t"] = (double)state.T + 1;
        Events.EventsMonth(state);
        var card = Assert.IsType<JsObject>(state.G["card"]);
        Assert.Equal("july-entry", card.Get("id"));
        Assert.Equal("neutral", card.Get("def"));
        Assert.Equal("Join Austria", ((List<object?>)card["opts"]!).OfType<JsObject>().First().Get("label"));
        if (removeTie) ((JsObject)state.Nations["AAA"]!)["ally"] = new List<object?>();
        Assert.NotNull(Events.CardChoose(state, key));

        var july = (JsObject)war["july"]!;
        var answers = (JsObject)july["answers"]!;
        if (answer is null) Assert.False(answers.ContainsKey("AAA"));
        else Assert.Equal(answer, answers.Get("AAA"));
        Assert.Equal(answer == "joined", ((List<object?>)war["att"]!).Contains("AAA"));
        state.G["t"] = (double)state.T + 1;
        Events.EventsMonth(state);
        Assert.False(Js.Truthy(state.G.Get("card")));
    }

    private static State Crisis(string? player = null)
    {
        var state = new State(new JsObject
        {
            ["t"] = (1914 - 1836) * 12.0 + 6, ["player"] = player, ["prov"] = new JsObject(),
            ["ev"] = new JsObject(), ["log"] = new List<object?>(), ["msgs"] = new List<object?>(),
            ["wars"] = new List<object?>(), ["gp"] = new List<object?> { "AAA", "BBB" },
            ["c"] = new JsObject
            {
                ["AUS"] = Country("AUS", "Austria"), ["SER"] = Country("SER", "Serbia"), ["RUS"] = Country("RUS", "Russia"),
                ["AAA"] = Country("AAA", "Aland", "AUS"), ["BBB"] = Country("BBB", "Bland", "SER"),
            },
        });
        ((JsObject)((JsObject)state.Nations["AUS"]!)["rel"]!)["SER"] = -40.0;
        if (player is not null) ((JsObject)state.Nations[player]!)["ai"] = false;
        var seen = (JsObject)state.G["ev"]!;
        foreach (var row in Tables.List("EVENTS").OfType<JsObject>())
        {
            var id = Js.Str(row.Get("id"));
            if (id != "july1914") seen[id] = true;
        }
        return state;
    }

    private static JsObject Country(string tag, string name, params string[] allies) => new()
    {
        ["tag"] = tag, ["n"] = name, ["alive"] = true, ["ai"] = true, ["tr"] = 100.0, ["infamy"] = 0.0,
        ["ally"] = allies.Cast<object?>().ToList(), ["war"] = new List<object?>(),
        ["rel"] = new JsObject(), ["truce"] = new JsObject(),
        ["stat"] = new JsObject { ["inc"] = 100.0, ["net"] = 0.0, ["gov"] = 0.0 },
    };
}
