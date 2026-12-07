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
}
