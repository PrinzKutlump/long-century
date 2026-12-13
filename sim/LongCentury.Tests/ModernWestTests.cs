#nullable enable
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class ModernWestTests
{
    private static State Campaign() => State.FromCore("""
        {
          "t": 24, "player": "AAA", "msgs": [],
          "c": {"AAA":{"tag":"AAA","n":"Test nation","alive":true,"modern":80,"pres":4,"stat":{"lit":0.25}}},
          "prov":{"A":{"o":"AAA","pops":[{"mil":9,"id":{"REA":1}},{"mil":0.5,"id":{"LIB":1}}]}}
        }
        """);

    [Theory]
    [InlineData(79.9, .25, false)]
    [InlineData(80, .249, false)]
    [InlineData(80, .25, true)]
    [InlineData(100, 0, true)]
    public void EligibilityMatchesModernisationAndLiteracyThresholds(double modern, double literacy, bool eligible)
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;
        country["modern"] = modern;
        ((JsObject)country["stat"]!)["lit"] = literacy;
        Assert.Equal(eligible, ModernWest.Eligible(state, country));
    }

    [Theory]
    [InlineData("yes", true)]
    [InlineData("no", false)]
    public void DecisionUsesTheExistingCardHandler(string choice, bool proclaims)
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;
        Assert.True(ModernWest.TryHandle(state, "AAA", country));
        Assert.Equal(36.0, country["westWait"]);
        Assert.False(Js.Truthy(country.Get("civ")));

        // Answer after a save round trip so the card does not depend on an in-memory closure.
        state = State.FromCore(state.CoreText());
        Assert.NotNull(Events.CardChoose(state, choice));
        country = Helpers.C(state, "AAA")!;
        Assert.Equal(proclaims, Js.Truthy(country.Get("civ")));
        Assert.Equal(proclaims ? 14.0 : 4.0, country["pres"]);
        Assert.Equal(proclaims ? 100.0 : 80.0, country["modern"]);
        if (proclaims)
        {
            Assert.Equal(24.0, country["civT"]);
            var pops = Assert.IsType<System.Collections.Generic.List<object?>>(state.PList[0]["pops"]);
            Assert.Equal(10.0, Assert.IsType<JsObject>(pops[0])["mil"]);
            Assert.Equal(0.0, Assert.IsType<JsObject>(pops[1])["mil"]);
        }
        Assert.False(ModernWest.TryHandle(state, "AAA", country));
    }

    [Fact]
    public void ShiftMilUsesIdeologyWeightsAndClampsOnlyOwnedPops()
    {
        var state = State.FromCore("""
            {"prov":{
              "A":{"o":"AAA","pops":[
                {"mil":4,"id":{"LIB":0.5,"REA":0.25}},
                {"mil":9,"id":{"LIB":1}},
                {"mil":0.5,"id":{"REA":1}},
                {"mil":4,"id":{}}
              ]},
              "B":{"o":"BBB","pops":[{"mil":4,"id":{"LIB":1}}]}
            }}
            """);

        ModernWest.ShiftMil(state, "AAA", "LIB", 4, "REA", -2);

        var owned = Assert.IsType<System.Collections.Generic.List<object?>>(state.PList[0]["pops"]);
        Assert.Collection(owned,
            pop => Assert.Equal(5.5, Assert.IsType<JsObject>(pop)["mil"]),
            pop => Assert.Equal(10.0, Assert.IsType<JsObject>(pop)["mil"]),
            pop => Assert.Equal(0.0, Assert.IsType<JsObject>(pop)["mil"]),
            pop => Assert.Equal(4.0, Assert.IsType<JsObject>(pop)["mil"]));
        var foreign = Assert.IsType<System.Collections.Generic.List<object?>>(state.PList[1]["pops"]);
        Assert.Equal(4.0, Assert.IsType<JsObject>(Assert.Single(foreign))["mil"]);
    }

    [Fact]
    public void AiProclaimsWithoutOpeningACard()
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;
        country["ai"] = true;
        Assert.True(ModernWest.TryHandle(state, "AAA", country));
        Assert.True(Js.Truthy(country.Get("civ")));
        Assert.False(Js.Truthy(state.G.Get("card")));
    }

    [Fact]
    public void MonthlyStepWesternisesBeforeCheckingTheReformGap()
    {
        // Relevant fields from the seed-7 SWI modWestDo dump at month 404.
        var state = State.FromCore("""
            {"t":404,"seed":2316709806,"player":"SWI","msgs":[],"prov":{},"c":{"CHI":{
              "tag":"CHI","n":"Qing China","alive":true,"ai":true,"civ":false,
              "modern":82,"modLast":403,"pres":30.02527542454195,"stat":{"lit":0.27293226084596633}
            }}}
            """);

        ModernMonth.Run(state);

        var country = Helpers.C(state, "CHI")!;
        Assert.Equal(1.0, country["civ"]);
        Assert.Equal(404.0, country["civT"]);
        Assert.Equal(100.0, country["modern"]);
        Assert.Equal(40.025275424541945, country["pres"]);
        Assert.Equal(2316709806.0, state.G["seed"]);
    }
}
