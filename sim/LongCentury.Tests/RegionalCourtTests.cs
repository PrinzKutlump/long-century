#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

[Collection("Static event tables")]
public sealed class RegionalCourtTests
{
    private static State MakeState() => new((JsObject)Canon.Parse("""
        {"t":122,"player":null,"ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"GBR":{"tag":"GBR","alive":true,"ai":true,"war":[],"rel":{},"n":"Britain","tr":100,"pres":10,"rp":0,"cap":"LON"},
              "PUN":{"tag":"PUN","alive":true,"ai":true,"war":[],"rel":{}}},
         "prov":{"DEL":{"id":"DEL","o":"GBR","ctl":"GBR","pops":[{"t":"BUR","n":10,"_tax":100,"cash":0}]},
                 "LAH":{"id":"LAH","o":"PUN","ctl":"PUN","pops":[]}}}
        """)!);

    [Theory]
    [InlineData("ai", "offer", true)]
    [InlineData("accept", "offer", true)]
    [InlineData("refuse", null, false)]
    [InlineData("hostile", null, false)]
    [InlineData("at-war", null, false)]
    [InlineData("hold", "hold", false)]
    public void LahoreChoicesUseTheExistingEventAndAnswerPaths(string response, string? choice, bool hasRoute)
    {
        var state = MakeState();
        var company = Helpers.C(state, "GBR")!;
        var punjab = Helpers.C(state, "PUN")!;
        var human = response is "accept" or "refuse";
        if (human)
        {
            state.G["player"] = "PUN";
            punjab["ai"] = false;
        }
        if (response == "hostile") ((JsObject)punjab["rel"]!)["GBR"] = -1.0;
        if (response == "at-war") company["war"] = punjab["war"] = new List<object?> { "w1" };

        var row = Assert.Single(Tables.List("EVENTS").OfType<JsObject>(), row => Equals(row.Get("id"), "companyLahore"));
        Assert.Equal(122.0, row.Get("date"));
        var handler = Events.Handlers["companyLahore"];
        Assert.True(handler.Condition!(state));
        if (response == "hold")
        {
            var card = Events.EventChoiceBuilders["companyLahore"](state)!;
            var options = (List<object?>)card["opts"]!;
            ((System.Action)((JsObject)options[1]!)["run"]!)();
        }
        else
        {
            // The earlier Punjab Trade dispatch changes relations and can present its own card.
            ((JsObject)state.G["ev"]!)["punjabTrade"] = 122.0;
            Events.EventsMonth(state);
            Assert.Equal(122.0, ((JsObject)state.G["ev"]!).Get("companyLahore"));
        }
        if (human)
        {
            Assert.Null(company["commercialRoute"]);
            Assert.Equal("The Company's commercial proposal", Assert.IsType<JsObject>(state.G["card"]).Get("title"));
            Assert.NotNull(Events.CardChoose(state, response == "accept" ? "yes" : "no"));
        }

        Assert.Equal(choice, (state.G["regionalChoices"] as JsObject)?["companyLahore"]);
        Assert.Equal("PUN", Helpers.P(state, "LAH")!.Get("o"));
        Assert.Equal(100.0, company.Get("tr"));
        if (hasRoute)
        {
            var route = Assert.IsType<JsObject>(company["commercialRoute"]);
            Assert.Equal("PUN", route.Get("seller"));
            Assert.Equal("grain", route.Get("good"));
            Assert.Equal(146.0, route.Get("until"));
            Assert.Equal("trade", Assert.Single((List<object?>)route["rights"]!));
            state.G["t"] = 123.0;
            handler.Run(state);
            Assert.Same(route, company["commercialRoute"]);
        }
        else Assert.Null(company["commercialRoute"]);
    }

    [Fact]
    public void CompanyBudgetPaysOfficialsAndTransfersItsReserveToTheCrown()
    {
        var state = MakeState();
        var company = Helpers.C(state, "GBR")!;
        var delhi = Helpers.P(state, "DEL")!;
        var official = (JsObject)((List<object?>)delhi["pops"]!)[0]!;
        Assert.Equal("East India Company", LandRevenue.IndiaAdministrator(state, delhi));
        Assert.Equal(12.0, LandRevenue.CompanyBudget(state, company));
        Assert.Equal(9.0, official.Get("cash"));
        Assert.Equal(3.0, ((JsObject)company["companyBudget"]!).Get("reserve"));

        delhi["ctl"] = "PUN";
        Assert.Equal("Occupied", LandRevenue.IndiaAdministrator(state, delhi));
        delhi["ctl"] = "GBR";
        state.G["t"] = 274.0;
        Assert.Equal("Crown administration", LandRevenue.IndiaAdministrator(state, delhi));
        Assert.Equal(-3.0, LandRevenue.CompanyBudget(state, company));
        Assert.Equal(3.0, ((JsObject)company["companyBudget"]!).Get("transferred"));
        Assert.False(Events.Handlers["companyLahore"].Condition!(state));
    }

    [Theory]
    [InlineData("duplicate", "Already in the queue.", 0, 0)]
    [InlineData("start", "Started.", 1, 0)]
    [InlineData("full", "Queued.", 1, 1)]
    public void RegionalBuildingUsesTheExistingQueueContract(string mode, string message, int started, int queued)
    {
        var state = MakeState();
        var country = Helpers.C(state, "GBR")!;
        var province = Helpers.P(state, "DEL")!;
        if (mode == "duplicate")
            country["bq"] = new List<object?> { new JsObject { ["p"] = "DEL", ["b"] = "port" } };
        var starts = 0;
        var queues = 0;
        var result = Regional.OrderBuilding(state, country, province, "port", (_, _, _) =>
        {
            starts++;
            return new JsObject { ["full"] = mode == "full", ["txt"] = "Started." };
        }, (_, id, kind) =>
        {
            queues++;
            Assert.Equal("DEL", id);
            Assert.Equal("port", kind);
            return new JsObject { ["why"] = "Queued." };
        });
        Assert.NotNull(result);
        Assert.Equal(started, starts);
        Assert.Equal(queued, queues);
        var notice = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["msgs"]!));
        Assert.Equal(message, notice.Get("txt"));
    }
}
