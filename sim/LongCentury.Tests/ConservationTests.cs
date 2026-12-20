#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>H2a (B313): a nation with no producers earns no production income.</summary>
public sealed class ConservationTests
{
    [Theory]
    [InlineData("GBR")]
    [InlineData("CHI")]
    public void NoProducersMeansNoProductionIncome(string tag)
    {
        var state = State.NewGame(7);
        var nation = (JsObject)state.Nations[tag]!;
        var provinces = Helpers.ProvsOf(state, tag);
        Assert.NotEmpty(provinces);

        // Keep the factory objects with their last month's output but remove every producer:
        // level-0 factories, no farm or mine, and no artisans.
        foreach (var province in provinces)
        {
            province["farm"] = null;
            province["mine"] = null;
            foreach (var fo in (List<object?>)province["factories"]!)
                ((JsObject)fo!)["lv"] = 0.0;
            foreach (var qo in (List<object?>)province["pops"]!)
            {
                var pop = (JsObject)qo!;
                if (Js.StrictEquals(pop.Get("t"), "ART")) pop["n"] = 0.0;
            }
        }

        EconCore.Month(state, warm: true);

        foreach (var province in provinces)
            foreach (var fo in (List<object?>)province["factories"]!)
            {
                var factory = (JsObject)fo!;
                Assert.Equal(0.0, Js.Num(factory.Get("_out")));
                Assert.Equal(0.0, Js.Num(factory.Get("_e")));
            }
        var stat = (JsObject)nation["stat"]!;
        Assert.Equal(0.0, Js.Num(stat.Get("gdp")));
    }
}
