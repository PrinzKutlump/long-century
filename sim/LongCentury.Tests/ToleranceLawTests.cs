#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class ToleranceLawTests
{
    private static readonly Dictionary<string, int> Defaults = new()
    {
        ["abs"] = 0,
        ["const"] = 1,
        ["fasc"] = 0,
        ["dem"] = 2,
        ["pres"] = 2,
        ["prol"] = 3,
    };

    [Fact]
    public void DefaultLevelForEveryGovernmentTypeMatchesSpec()
    {
        var govs = (JsObject)Tables.Get("GOVS");
        Assert.Equal(Defaults.Keys.OrderBy(id => id), govs.Keys.OrderBy(id => id));
        foreach (var (id, level) in Defaults)
            Assert.Equal(level, ToleranceLaw.Level(new JsObject { ["gov"] = id }));
    }

    [Fact]
    public void StoredLevelOverridesDefaultAndClampsToZeroThroughThree()
    {
        Assert.Equal(3, ToleranceLaw.Level(new JsObject { ["gov"] = "abs", ["tol"] = 3.0 }));
        Assert.Equal(3, ToleranceLaw.Level(new JsObject { ["gov"] = "abs", ["tol"] = 7.0 }));
        Assert.Equal(0, ToleranceLaw.Level(new JsObject { ["gov"] = "prol", ["tol"] = -2.0 }));
        Assert.Equal(1, ToleranceLaw.Level(new JsObject { ["gov"] = "prol", ["tol"] = 1.0 }));
    }

    [Fact]
    public void NamesListTheFourLevelsInOrder()
    {
        Assert.Equal(new[] { "state", "tolerated", "equal", "secular" }, ToleranceLaw.Names);
    }
}
