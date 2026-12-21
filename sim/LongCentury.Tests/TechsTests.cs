#nullable enable
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>OC-T05 (#1716, B477): Techs.TechFx sums table effects and Invalidate clears the per-tech cache.</summary>
public sealed class TechsTests
{
    [Fact]
    public void TechFxReturnsZeroForCountryWithNoTechs()
    {
        Assert.Equal(0.0, Techs.TechFx(new JsObject(), "atk"));
        Assert.Equal(0.0, Techs.TechFx(new JsObject { ["tech"] = new JsObject() }, "mob"));
    }

    [Fact]
    public void TechFxSumsEffectsOfOpenTechnologies()
    {
        var country = new JsObject
        {
            ["tech"] = new JsObject { ["mil_drill"] = 1.0, ["percussion"] = 1.0 },
        };
        Assert.Equal(0.25, Techs.TechFx(country, "atk"), 12);
        var mass = new JsObject { ["tech"] = new JsObject { ["army_mass"] = 1.0 } };
        Assert.Equal(0.2, Techs.TechFx(mass, "mob"), 12);
    }

    [Fact]
    public void InvalidateRemovesTheCachedTechValue()
    {
        var tech = new JsObject { ["mil_drill"] = 1.0 };
        var country = new JsObject { ["tech"] = tech };
        Assert.Equal(0.1, Techs.TechFx(country, "atk"), 12);
        tech["percussion"] = 1.0;
        Assert.Equal(0.1, Techs.TechFx(country, "atk"), 12);
        Techs.Invalidate(tech);
        Assert.Equal(0.25, Techs.TechFx(country, "atk"), 12);
    }
}
