#nullable enable
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>OC-T06 (B477): pins the Projects constants and the BuildCost and RailCost tables.</summary>
public sealed class ProjectsTests
{
    [Fact]
    public void ConstantsMatchPinnedValues()
    {
        Assert.Equal(0.1, Projects.BuildRate);
        Assert.Equal(600.0, Projects.FacIn);
        Assert.Equal(10.0, Projects.FacWork);
        Assert.Equal(1.5, Projects.ModFac);
    }

    [Fact]
    public void BuildCostPinsTimberCementAndMachinery()
    {
        var cost = Projects.BuildCost();
        Assert.Equal(new[] { "timber", "cement", "machinery" }, cost.Keys.ToArray());
        Assert.Equal(3000.0, Js.Num(cost.Get("timber")));
        Assert.Equal(500.0, Js.Num(cost.Get("cement")));
        Assert.Equal(150.0, Js.Num(cost.Get("machinery")));
    }

    [Fact]
    public void RailCostPinsTimberCementAndSteel()
    {
        var cost = Projects.RailCost();
        Assert.Equal(new[] { "timber", "cement", "steel" }, cost.Keys.ToArray());
        Assert.Equal(2400.0, Js.Num(cost.Get("timber")));
        Assert.Equal(300.0, Js.Num(cost.Get("cement")));
        Assert.Equal(250.0, Js.Num(cost.Get("steel")));
    }
}
