#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>OC-T07 (B477): pins Bonuses.ModHas and Bonuses.ModTradeX.</summary>
public sealed class BonusesTests
{
    [Fact]
    public void ModHasFindsAnEnactedModifierInTheList()
    {
        var country = new JsObject { ["modRef"] = new List<object?> { "e1", "f2" } };

        Assert.True(Bonuses.ModHas(country, "e1"));
        Assert.True(Bonuses.ModHas(country, "f2"));
        Assert.False(Bonuses.ModHas(country, "e1x"));
    }

    [Fact]
    public void ModHasIsFalseWithoutModifiers()
    {
        Assert.False(Bonuses.ModHas(new JsObject(), "e1"));
        Assert.False(Bonuses.ModHas(new JsObject { ["modRef"] = null }, "e1"));
        Assert.False(Bonuses.ModHas(new JsObject { ["modRef"] = new List<object?>() }, "e1"));
        Assert.False(Bonuses.ModHas(new JsObject { ["modRef"] = "e1" }, "e1"));
    }

    [Fact]
    public void ModTradeXAppliesTheE1TradeBonusOnlyWhenPresent()
    {
        var withE1 = new JsObject { ["modRef"] = new List<object?> { "f1", "e1" } };
        var withoutE1 = new JsObject { ["modRef"] = new List<object?> { "f1" } };

        Assert.Equal(1.0 + Bonuses.ModTrade, Bonuses.ModTradeX(withE1));
        Assert.Equal(1.0, Bonuses.ModTradeX(withoutE1));
        Assert.Equal(1.0, Bonuses.ModTradeX(new JsObject()));
    }
}
