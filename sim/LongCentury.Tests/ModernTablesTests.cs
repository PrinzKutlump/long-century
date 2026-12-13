#nullable enable
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>
/// GD17d-1 (#1225, B241): the modernisation reform table, the status and inclination helpers and modRoll, checked against
/// node running the JS expressions (modern-roll-cases.txt: seed 7, months and tags as listed in the file).
/// </summary>
public sealed class ModernTablesTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void ReformTableMatchesJs()
    {
        var reforms = ModernTables.Reforms();
        var ids = reforms.Select(r => Js.Str(((JsObject)r!).Get("id"))).ToList();
        Assert.Equal(new[] { "a1", "a2", "a3", "e1", "e2", "e3", "d1", "d2", "d3" }, ids);
        Assert.Equal(new double[] { 150, 250, 350, 150, 250, 350, 150, 250, 350 },
            reforms.Select(r => Js.Num(((JsObject)r!).Get("cost"))).ToArray());
        Assert.Equal(new double[] { 10, 12, 13, 10, 12, 13, 10, 10, 10 },
            reforms.Select(r => Js.Num(((JsObject)r!).Get("pr"))).ToArray());
        Assert.Equal(12, Js.Num(ModernTables.Reform("a2").Get("pr")));
        Assert.Equal(6, ModernTables.Gap);
    }

    [Fact]
    public void RollMatchesNodeAnswerKey()
    {
        var lines = File.ReadAllLines(Path.Combine(Here(), "modern-roll-cases.txt")).Where(l => l.Length > 0).ToList();
        Assert.Equal(84, lines.Count);
        foreach (var line in lines)
        {
            var parts = line.Split(' ');
            var got = ModernTables.Roll(int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture), parts[2]);
            var expected = double.Parse(parts[3], CultureInfo.InvariantCulture);
            Assert.True(got.Equals(expected), line + " gave " + got.ToString("R", CultureInfo.InvariantCulture));
        }
    }

    [Fact]
    public void StatusValuesMatchJs()
    {
        var civ = new JsObject { ["civ"] = 1.0, ["modern"] = 5.0 };
        var westernising = new JsObject { ["modern"] = 5.0 };
        Assert.Equal(1, ModernTables.ResearchStatus(civ));
        Assert.Equal(1, ModernTables.CostStatus(civ));
        Assert.Equal(.5 + .5 * 5 / 100, ModernTables.ResearchStatus(westernising));
        Assert.Equal(1.3 - .3 * 5 / 100, ModernTables.CostStatus(westernising));
    }

    [Fact]
    public void InclinationFollowsTheTableAndJapanSteps()
    {
        var chi = new JsObject { ["tag"] = "CHI" };
        var jap = new JsObject { ["tag"] = "JAP" };
        var tur = new JsObject { ["tag"] = "TUR" };
        Assert.Equal(.03, ModernTables.InclinationOf(chi, 0));
        Assert.Equal(ModernTables.DefaultInclination, ModernTables.InclinationOf(tur, 0));
        Assert.Equal(.01, ModernTables.InclinationOf(jap, (1855 - 1836) * 12));
        Assert.Equal(.05, ModernTables.InclinationOf(jap, (1861 - 1836) * 12));
    }
}
