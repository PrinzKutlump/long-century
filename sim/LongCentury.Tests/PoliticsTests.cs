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
}
