using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class EndWarTests
{
    [Theory]
    [InlineData("att", true)]
    [InlineData("def", false)]
    public void UnificationAndGermanSettlementFollowTheFrozenJsWrapper(string winner, bool attackerWon)
    {
        var state = State.FromCore("""
            {"t":364,"player":"HAN","prov":{},"c":{
              "PRU":{"tag":"PRU","alive":true,"n":"Prussia","war":["w123"]},
              "AUS":{"tag":"AUS","alive":true,"n":"Austria","war":["w123"]},
              "HAN":{"tag":"HAN","alive":true,"n":"Hanover","ai":false},
              "SAX":{"tag":"SAX","alive":true,"overlord":"AUS"},
              "BAV":{"tag":"BAV","alive":true},"WUR":{"tag":"WUR","alive":true}},
             "wars":[{"id":"w123","att":["PRU"],"def":["AUS"],"goal":{"k":"white"},
                      "unify":"GER","german":true}]}
            """);

        Diplomacy.EndWar(state, War.WarOf(state, "w123")!, winner);

        Assert.Equal(attackerWon, Js.Truthy(state.G.Get("unif")));
        if (attackerWon)
        {
            Assert.Equal("PRU", Assert.IsType<JsObject>(state.G["unif"])["GER"]);
            var card = Assert.IsType<JsObject>(state.G["card"]);
            Assert.Equal("The German war is won", card["title"]);
        }
        else Assert.False(Js.Truthy(state.G.Get("card")));

        foreach (var tag in new[] { "SAX", "BAV", "WUR" })
            Assert.Equal(attackerWon, Js.StrictEquals(Helpers.C(state, tag)!.Get("sphere"), "PRU"));
    }
}
