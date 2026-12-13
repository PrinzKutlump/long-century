#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B271 (#1330): the campaign view carries casus belli and relation facts for the diplomacy sheet.</summary>
public sealed class DiplomacyViewTests
{
    private const string Fixture = """
        {"t":0,"player":"AAA","prov":{"P1":{"id":"P1","o":"BBB","core":["AAA"],"pop":1000}},
         "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"rel":{"BBB":5},"truce":{"BBB":12},"ally":["BBB"],
                      "guar":[],"sphere":null,"cul":"aaa","tech":{},"cap":"P1","war":[]},
              "BBB":{"tag":"BBB","n":"Bland","alive":true,"rel":{"AAA":0},"truce":{},"ally":["AAA"],
                      "guar":[],"sphere":"AAA","cul":"bbb","infamy":0,"war":[]}},
         "wars":[],"log":[],"msgs":[]}
        """;

    [Fact]
    public void TheViewCarriesCasusBelliAndFactsForAliveRivals()
    {
        var view = new CommandBridge(State.FromCore(Fixture)).View()!;
        var diplomacy = Assert.IsType<JsObject>(view["diplomacy"]);

        var claim = Assert.IsType<JsObject>(Assert.Single((List<object?>)diplomacy["casusBelli"]!));
        Assert.Equal("BBB", claim.Get("t"));
        Assert.Equal("conquer", claim.Get("k"));
        Assert.Equal("P1", claim.Get("prov"));
        Assert.Equal("Our core", claim.Get("why"));

        var facts = Assert.IsType<JsObject>(diplomacy["facts"]);
        Assert.False(facts.ContainsKey("AAA"));
        var bland = Assert.IsType<JsObject>(facts["BBB"]);
        Assert.Equal(5.0, Js.Num(bland.Get("rel")));
        Assert.Equal(0.0, Js.Num(bland.Get("relBack")));
        Assert.Equal(true, bland.Get("ally"));
        Assert.Equal("AAA", bland.Get("sphere"));
        Assert.Equal(12.0, Js.Num(bland.Get("truce")));
        Assert.Equal(false, bland.Get("atWar"));
    }
}
