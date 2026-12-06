#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class SocietyTests
{
    [Theory]
    [InlineData(15.845362910000002, 1.1999021903868765)] // Netherlands, seed 7 month 12
    [InlineData(0.5, -0.3010299956639812)]
    [InlineData(2.0, 0.3010299956639812)]
    [InlineData(10.0, 1.0)]
    public void ResearchLogMatchesV8(double input, double expected) =>
        Assert.Equal(expected, JsMath.Log10(input));

    [Fact]
    public void PromotionCarriesHouseholdCashAndMonthlyFlows()
    {
        var province = (JsObject)Canon.Parse("""
            {"pops":[{"t":"FAR","c":"test","n":100,"lit":0.4,"mil":1,"con":2,
            "cash":50,"inc":40,"_tax":10,"_spent":20,"ld":0.8,"ed":0.5,"xd":0.1,"id":{"LIB":1}}]}
            """)!;
        var groups = (List<object?>)province["pops"]!;
        var source = (JsObject)groups[0]!;
        Assert.Equal(30.0, Society.MoveTo(province, source, "CRA", 50));
        var target = Assert.IsType<JsObject>(groups[1]);
        Assert.Equal(70.0, source["n"]);
        Assert.Equal(30.0, target["n"]);
        Assert.Equal(15.0, target["cash"]);
        Assert.Equal(12.0, target["inc"]);
        Assert.Equal(3.0, target["_tax"]);
        Assert.Equal(6.0, target["_spent"]);
        Assert.Equal(0.8, target["ld"]);
    }

    [Fact]
    public void ResearchConsumesTheQueueAndRetainsUnspentPoints()
    {
        var state = State.FromCore("""
            {"t":0,"seed":7,"player":"SWI","prov":{},"c":{"SWI":{
            "tag":"SWI","alive":true,"civ":1,"ai":false,"lit":0.5,"stat":{"pop":1000},
            "rp":900,"res":"mil_drill","resQ":["army_mass"],"tech":{},"reforms":{"press":0}}},
            "msgs":[]}
            """);
        var country = (JsObject)state.Nations["SWI"]!;
        var monthly = Research.Points(state, country);
        Research.Month(state);
        var known = (JsObject)country["tech"]!;
        Assert.Equal(1.0, known["mil_drill"]);
        Assert.Equal(1.0, known["army_mass"]);
        Assert.Empty((List<object?>)country["resQ"]!);
        Assert.Null(country["res"]);
        Assert.Equal((900 + monthly) - 800, (double)country["rp"]!, 10);
    }
}
