#nullable enable
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class PoliticsTests
{
    [Theory]
    [InlineData(0.5, 0.15)]
    [InlineData(0.1, 0.1)]
    public void RulingPartySetsPoliciesAndCapsTariff(double tariff, double expectedTariff)
    {
        var country = new JsObject { ["tariff"] = tariff };

        Politics.SetRuling(country, "LIB");

        Assert.Equal("LIB", country["ideo"]);
        Assert.Equal("laissez", country["econ"]);
        Assert.Equal("free", country["trade"]);
        Assert.Equal("res", country["cit"]);
        Assert.Equal(expectedTariff, country["tariff"]);
    }

    [Fact]
    public void LandRevenueRecordsOneVotePerMonthAndCannotRevoteAfterEnactment()
    {
        var state = new State((JsObject)Canon.Parse("""
            {"t":12,"prov":{"P":{"o":"TST","ctl":"TST","pops":[{"t":"FAR","n":1000}]}}}
            """)!);
        var country = (JsObject)Canon.Parse("""
            {"tag":"TST","landRevenue":{"movement":0.7,"month":11,"enacted":false}}
            """)!;

        var failed = Assert.IsType<JsObject>(Politics.VoteOnLandRevenue(state, country, true));
        Assert.Same(failed, country["landRevenue"]);
        Assert.Equal(0.48, failed["yes"]);
        Assert.Equal(false, failed["enacted"]);
        Assert.Equal(1.0, failed["movement"]);
        Assert.Null(Politics.VoteOnLandRevenue(state, country, false));

        state.G["t"] = 13.0;
        var enacted = Assert.IsType<JsObject>(Politics.VoteOnLandRevenue(state, country, false));
        Assert.Equal(0.68, enacted["yes"]);
        Assert.Equal(true, enacted["enacted"]);
        Assert.Equal(0.0, enacted["movement"]);
        state.G["t"] = 14.0;
        Assert.Null(Politics.VoteOnLandRevenue(state, country, true));
    }

    [Fact]
    public void VotesRespectFranchiseCitizenshipAndAvailableIdeologies()
    {
        var state = new State((JsObject)Canon.Parse("""
            {"t":0,"prov":{
              "P":{"o":"TST","col":true,"pops":[
                {"t":"ARI","c":"test","n":10,"id":{"LIB":0.5,"COM":0.5}},
                {"t":"ARI","c":"other","n":40,"id":{"LIB":1}}]},
              "Q":{"o":"TST","col":false,"pops":[{"t":"ARI","c":"test","n":90,"id":{"LIB":1}}]}
            }}
            """)!);
        var country = (JsObject)Canon.Parse("""
            {"tag":"TST","cul":"test","acc":[],"cit":"limited","reforms":{"vote":1}}
            """)!;
        var votes = Politics.Votes(state, country);
        Assert.Equal(20.0, votes["LIB"]);
        Assert.Equal(0.0, votes["COM"]);
    }

    [Fact]
    public void UpperHouseUsesStratumWeights()
    {
        var state = new State((JsObject)Canon.Parse("""
            {"t":0,"prov":{"P":{"o":"TST","pops":[{"t":"ARI","n":10,"id":{"LIB":1}},
              {"t":"FAR","n":30,"id":{"CON":1}},{"t":"CAP","n":10,"id":{"CON":1}}]}}}
            """)!);
        var country = new JsObject { ["tag"] = "TST" };
        var votes = Politics.UpperHouse(state, country);
        Assert.Equal(0.5, votes["LIB"]);
        Assert.Equal(0.5, votes["CON"]);
    }

    [Fact]
    public void FranchiseGrantUsesJavaScriptSupportPressureAndTreasuryRules()
    {
        var state = new State((JsObject)Canon.Parse("""
            {"t":12,"player":"SWI","prov":{"P":{"o":"TST","pops":[
              {"t":"FAR","n":100,"mil":2,"con":4,"id":{"LIB":0.5,"SOC":0,"ANL":0,"COM":0,"REA":0.25}}]}}}
            """)!);
        var country = (JsObject)Canon.Parse("""
            {"tag":"TST","gov":"const","tr":60,"reforms":{"vote":0},
              "uh":{"LIB":0.35,"CON":0.3,"REA":0.35},"stat":{"inc":101,"pop":100}}
            """)!;
        var reform = (JsObject)Tables.List("REFORMS")[1]!;
        Assert.Equal(0.06, Politics.ReformSupport(state, country, "p"));
        Assert.Equal(0.4, Politics.ReformPressure(state, country, "p"));
        var grant = Politics.FranchiseConcession(state, country);
        Assert.Equal(51.0, grant["cost"]);
        Assert.Equal(true, grant["available"]);
        Assert.Equal("The upper house is 6% in favor; it needs half, or popular pressure.",
            Politics.CanReform(state, country, reform)["why"]);
        Assert.Equal("Moderates accept the transition grant.", Politics.CanReform(state, country, reform, true)["how"]);

        Assert.Equal(true, Politics.PassReform(state, country, "vote", true)["ok"]);
        Assert.Equal(9.0, country["tr"]);
        Assert.Equal(24.0, country["cd"]);
        Assert.Equal(1.0, ((JsObject)country["reforms"]!)["vote"]);
        var pops = (System.Collections.Generic.List<object?>)state.PList[0]["pops"]!;
        Assert.Equal(1.45, ((JsObject)pops[0]!)["mil"]);
    }
    [Fact]
    public void MovementsMatchFrozenJavaScript()
    {
        var state = RevoltState();
        var movements = Politics.Movements(state, Helpers.C(state, "TST")!);

        Assert.Collection(movements,
            movement =>
            {
                Assert.Equal("N:polish", movement.Key);
                Assert.Equal(600.0, movement.Strength);
                Assert.Equal("""{"P":600}""", Canon.Write(movement.Provinces));
            },
            movement =>
            {
                Assert.Equal("I:LIB", movement.Key);
                Assert.Equal(400.0, movement.Strength);
                Assert.Equal("""{"P":200,"Q":200}""", Canon.Write(movement.Provinces));
            });
    }

    // SHA-256 of the full state after running each scenario with the frozen JS functions.
    [Theory]
    [InlineData("uprising", "212A683E043DD7F4AD26E128F7D4BEE779A4E46EF517C74272384277A7433C41")]
    [InlineData("independence", "6A83685682CC724D2E646D5EDAF494DE12BCDE674EDE6A953EEC0EB3ADD507C3")]
    [InlineData("liberal", "12D1EAB8D13D3E26163604AAE709C37FF2EACE3919F38415CD0322E330FDF73F")]
    [InlineData("transfer", "7508A09459FE8A0183DAA37350660F15CD432BC0E71ADCA596A668C934AE2C2F")]
    public void RevoltStateMatchesFrozenJavaScript(string scenario, string expectedHash)
    {
        var state = RevoltState();
        var country = Helpers.C(state, "TST")!;
        switch (scenario)
        {
            case "uprising":
                Politics.Uprisings(state, country);
                break;
            case "independence":
                Politics.RebelWin(state, country, "N:polish");
                break;
            case "liberal":
                Politics.RebelWin(state, country, "I:LIB");
                break;
            case "transfer":
                var province = Helpers.P(state, "P")!;
                province["build"] = Canon.Parse("""[{"k":"bld","b":"rail","paid":12,"ledgerId":"job","left":{"grain":3}}]""");
                state.G["constructionLedger"] = Canon.Parse("""{"job":{}}""");
                state.G["armies"] = Canon.Parse("""[{"id":"a4","o":"TST","loc":"P","naval":false}]""");
                Politics.TransferProvince(state, province, "POL");
                break;
        }
        var hash = System.Security.Cryptography.SHA256.HashData(Canon.Utf8(state.FullText()));
        Assert.Equal(expectedHash, System.Convert.ToHexString(hash));
    }

    private static State RevoltState() => State.FromCore("""
        {"t":0,"seed":7,"player":"TST",
         "c":{"TST":{"tag":"TST","n":"Testland","gov":"abs","ideo":"CON","cul":"test","acc":[],"lit":0.25,"civ":true,
           "war":[],"stat":{"pop":5000},"reforms":{"parties":0,"press":0},"tech":{"test":1},"rel":{},"alive":true,"cap":"P","tariff":0.2}},
         "prov":{"P":{"id":"P","n":"Test Province","o":"TST","ctl":"TST","pop":5000,"un":80,"core":["TST"],"build":[],"pops":[
           {"t":"FAR","c":"polish","n":3000,"mil":6,"id":{}},{"t":"FAR","c":"test","n":1000,"mil":6,"id":{"LIB":1}},
           {"t":"FAR","c":"test","n":1000,"mil":5.25,"id":{}}]},
           "Q":{"id":"Q","n":"Second Province","o":"TST","ctl":"TST","pop":1000,"un":0,"core":["TST"],"build":[],"pops":[
           {"t":"FAR","c":"unknown","n":2000,"mil":8,"id":{}},{"t":"FAR","c":"test","n":1000,"mil":6,"id":{"LIB":1}}]}},
         "armies":[],"msgs":[],"price":{"grain":2},"ext":{},"nextArmyId":1,"saveSchema":3,"ruleset":"classic"}
        """);

    [Fact]
    public void UnificationMatchesFrozenJavaScript()
    {
        var state = State.FromCore("""
            {"t":0,"seed":7,"player":null,"c":{"SAR":{"tag":"SAR","n":"SAR","alive":true,"civ":true,"cul":"test","pres":10,"acc":[],"cap":"PIE"},
            "TUS":{"tag":"TUS","n":"TUS","alive":true,"civ":true,"cul":"test","pres":10,"acc":[],"sphere":"SAR","cap":"TUS"},
            "AUS":{"tag":"AUS","n":"AUS","alive":true,"civ":true,"cul":"test","pres":10,"acc":[],"cap":"LOM"}},
            "prov":{"PIE":{"id":"PIE","o":"SAR","ctl":"SAR","core":["SAR"],"build":[],"pops":[]},
            "TUS":{"id":"TUS","o":"TUS","ctl":"TUS","core":["TUS"],"build":[],"pops":[]},
            "ROM":{"id":"ROM","o":"SAR","ctl":"SAR","core":["SAR"],"build":[],"pops":[]},
            "NAP":{"id":"NAP","o":"SAR","ctl":"SAR","core":["SAR"],"build":[],"pops":[]},"LOM":{"id":"LOM","o":"AUS","ctl":"AUS","core":["AUS"],"build":[],"pops":[]}},
            "armies":[],"msgs":[],"log":[],"unif":{"ITA":"SAR"},"nextArmyId":1,"saveSchema":3,"ruleset":"classic"}
            """);

        Politics.Unify(state, Helpers.C(state, "SAR")!);

        // Full-state digest captured from the same scenario in the frozen JavaScript simulation.
        var hash = System.Security.Cryptography.SHA256.HashData(Canon.Utf8(state.FullText()));
        Assert.Equal("04D425149A2A9F5ECCF715D08E2BC0A8E982BAD81DC49B39D499E5A0C4CFC9C5", System.Convert.ToHexString(hash));
    }

    [Fact]
    public void MonthlyMeijiMatchesFrozenJavaScript()
    {
        var state = State.FromCore("""
            {"t":361,"seed":7,"player":null,"c":{"JAP":{"tag":"JAP","n":"JAP","alive":true,"civ":false,"cul":"test","pres":10,"acc":[],"gov":"abs","ai":true,"modern":10,"modRef":["d1"],"tariff":0.4,"stat":{},"reforms":{}}},
            "prov":{"P":{"id":"P","o":"JAP","ctl":"JAP","core":["JAP"],"build":[],"pops":[{"mil":4,"id":{"REA":0.5,"LIB":0.2}}]}},
            "armies":[],"msgs":[],"log":[],"nextArmyId":1,"saveSchema":3,"ruleset":"classic"}
            """);

        Politics.Month(state);

        // Full-state digest captured from the same scenario in the frozen JavaScript simulation.
        var hash = System.Security.Cryptography.SHA256.HashData(Canon.Utf8(state.FullText()));
        Assert.Equal("2CF2FDC55AB968B57C7DC94B09BEF0A27C65EDBD50E7EF8EF431862F2AD51EC4", System.Convert.ToHexString(hash));
    }
}
