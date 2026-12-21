#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>CLK3b (B349): the campaign does not advance while a decision card waits for its choice.</summary>
public sealed class EventStopTests
{
    private static JsObject DecisionCard() => new()
    {
        ["id"] = "test-decision",
        ["title"] = "A pending decision",
        ["txt"] = "The country waits for an answer.",
        ["opts"] = new List<object?>
        {
            new JsObject { ["k"] = "yes", ["label"] = "Yes", ["txt"] = "Proceed." },
            new JsObject { ["k"] = "no", ["label"] = "No", ["txt"] = "Hold." },
        },
    };

    [Fact]
    public void AdvanceWaitsForTheCardChoice()
    {
        var state = State.NewGame(7);
        var month = state.T;
        Assert.True(Events.CardOpen(state, DecisionCard()));
        var card = Assert.IsType<JsObject>(state.G["card"]);

        for (var attempt = 0; attempt < 3; attempt++)
        {
            Assert.Null(Turn.AdvanceCampaign(state, state.T, headless: false));
            Assert.Equal(month, state.T);
        }
        Assert.Same(card, state.G["card"]);
        Assert.False((state.G.Get("choices") as List<object?>) is { Count: > 0 });

        Assert.Null(Events.CardChoose(state, "missing"));
        Assert.Same(card, state.G["card"]);
        Assert.Null(Turn.AdvanceCampaign(state, state.T, headless: false));
        Assert.Equal(month, state.T);

        var chosen = Events.CardChoose(state, "yes");
        Assert.NotNull(chosen);
        Assert.Equal("yes", chosen!.Get("k"));
        Assert.False(Js.Truthy(state.G.Get("card")));

        var result = Turn.AdvanceCampaign(state, state.T, headless: false);
        Assert.NotNull(result);
        Assert.Equal(month + 1, state.T);
    }

    [Fact]
    public void HeadlessAdvanceAlsoWaitsForTheCardChoice()
    {
        var state = State.NewGame(7);
        var month = state.T;
        Assert.True(Events.CardOpen(state, DecisionCard()));
        Assert.Null(Turn.AdvanceCampaign(state, state.T, headless: true));
        Assert.Equal(month, state.T);
        Assert.True(Js.Truthy(state.G.Get("card")));
    }
}
