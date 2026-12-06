#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>creditInvestmentFactor (GD9h3 #803), on constructed states: no shock, a shock, a bank cushion, and an expired shock.</summary>
public class CreditTests
{
    private static State Make(double t, JsObject? shock, JsObject? decDone)
    {
        var g = new JsObject();
        g["t"] = t;
        g["c"] = new JsObject();
        if (shock != null) g["creditShock"] = shock;
        if (decDone != null) g["decDone"] = decDone;
        return new State(g);
    }

    private static JsObject Shock(double until, double rate, bool worldwide)
    {
        var s = new JsObject();
        s["until"] = until;
        s["rate"] = rate;
        s["worldwide"] = worldwide;
        return s;
    }

    private static JsObject Nation(string tag)
    {
        var c = new JsObject();
        c["tag"] = tag;
        c["creditRelief"] = 0.0;
        return c;
    }

    [Fact]
    public void NoShockIsOne()
    {
        var state = Make(10, null, null);
        Assert.Equal(1.0, Money.CreditInvestmentFactor(state, Nation("GBR")));
    }

    [Fact]
    public void ShockCutsInvestmentUnlessBankCushions()
    {
        var state = Make(10, Shock(100, .2, true), null);
        Assert.Equal(.8, Money.CreditInvestmentFactor(state, Nation("GBR")), 12);
        var decDone = new JsObject();
        decDone["GBR"] = new List<object?> { "bank" };
        var cushioned = Make(10, Shock(100, .2, true), decDone);
        Assert.Equal(.9, Money.CreditInvestmentFactor(cushioned, Nation("GBR")), 12);
    }

    [Fact]
    public void ExpiredOrNotWorldwideShockIsOne()
    {
        Assert.Equal(1.0, Money.CreditInvestmentFactor(Make(100, Shock(100, .2, true), null), Nation("GBR")));
        Assert.Equal(1.0, Money.CreditInvestmentFactor(Make(10, Shock(100, .2, false), null), Nation("GBR")));
        Assert.Equal(.8, Money.CreditInvestmentFactor(Make(10, Shock(100, .2, false), null), Nation("USA")), 12);
    }
}
