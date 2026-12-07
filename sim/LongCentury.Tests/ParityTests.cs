#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD8 (#741): the canonical writer, key order, save filters and helpers against JS answers.</summary>
public sealed class ParityTests
{
    // The answer key sits beside this file (read from the source folder, so the project file stays as GD2 made it).
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void NumbersMatchJavaScriptAnswerKey()
    {
        var lines = File.ReadAllLines(Path.Combine(Here(), "canon-numbers.txt"));
        Assert.True(lines.Length > 3000);
        foreach (var line in lines)
        {
            var parts = line.Split(' ');
            var value = BitConverter.Int64BitsToDouble(unchecked((long)ulong.Parse(parts[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture)));
            Assert.Equal(parts[1], Canon.Number(value));
            Assert.Equal(parts[1], Canon.Write(Canon.Parse(parts[1])));
        }
    }

    [Fact]
    public void NonFiniteNumbersAreNull()
    {
        Assert.Equal("[null,null,null]", Canon.Write(new List<object?> { double.NaN, double.PositiveInfinity, double.NegativeInfinity }));
    }

    [Fact]
    public void StringsEscapeAsJsonStringify()
    {
        // Answer from node: JSON.stringify("a\"\\\b\f\n\r\t\u0001\u001f/é\ud800x\udc00😀")
        var text = new StringBuilder();
        Canon.WriteString(text, "a\"\\\b\f\n\r\t\u0001\u001f/é\ud800x\udc00😀");
        Assert.Equal("\"a\\\"\\\\\\b\\f\\n\\r\\t\\u0001\\u001f/é\\ud800x\\udc00😀\"", text.ToString());
        Assert.Equal("é😀\ud800", Canon.Parse("\"\\u00e9\\ud83d\\ude00\\ud800\""));
    }

    [Fact]
    public void KeysKeepJavaScriptOrder()
    {
        var o = new JsObject { ["b"] = 1.0, ["2"] = 2.0, ["a"] = 3.0, ["0"] = 4.0, ["01"] = 5.0, ["4294967295"] = 6.0 };
        Assert.Equal(["0", "2", "b", "a", "01", "4294967295"], o.Keys.ToArray());
        o.Remove("b");
        o["b"] = 7.0;
        o["a"] = 8.0;   // overwriting keeps the place
        Assert.Equal("{\"0\":4,\"2\":2,\"a\":8,\"01\":5,\"4294967295\":6,\"b\":7}", Canon.Write(o));
        Assert.Equal("{\"1\":2,\"x\":1}", Canon.Write(Canon.Parse("{\"x\":1,\"1\":2}")));
    }

    [Fact]
    public void CoreTextAppliesTheSaveFilters()
    {
        var g = (JsObject)Canon.Parse(
            "{\"t\":0,\"seed\":7,\"player\":\"SWI\",\"plist\":[1],\"prov\":{\"A\":{\"o\":\"SWI\",\"pop\":10,\"localMarket\":1,\"ext\":{\"x\":1}}," +
            "\"B\":{\"o\":\"FRA\",\"pop\":5,\"landUse\":2,\"_gdp\":3}},\"c\":{},\"q\":{\"landUse\":4}}")!;
        var state = new State(g) { Uid = 12 };
        Assert.Equal(
            "{\"t\":0,\"seed\":7,\"player\":\"SWI\",\"prov\":{\"A\":{\"o\":\"SWI\",\"pop\":10,\"localMarket\":1},\"B\":{\"o\":\"FRA\",\"pop\":5}}," +
            "\"c\":{},\"q\":{},\"nextArmyId\":12,\"saveSchema\":3,\"ruleset\":\"classic\"}", state.CoreText());
        var back = State.FromCore(state.CoreText());
        Assert.Equal(12, back.Uid);
        Assert.Equal(state.CoreText(), back.CoreText());
        Assert.Equal(15, Helpers.PopOf(state, "SWI") + Helpers.PopOf(state, "FRA"));
        Assert.Same(state.Prov["B"], Helpers.ProvsOf(state, "FRA").Single());
        Assert.Same(Helpers.P(state, "A"), state.PList[0]);
        Assert.Null(Helpers.P(state, "Z"));
    }

    [Fact]
    public void RngAndPickMatchJavaScript()
    {
        // Answer from node with the frozen rng(): G.seed=7, three draws.
        var state = new State(new JsObject { ["seed"] = 7.0 });
        Assert.Equal(0.00044065131805837154, Helpers.Rng(state));
        Assert.Equal(0.10952103300951421, Helpers.Rng(state));
        Assert.Equal(0.9038964069914073, Helpers.Rng(state));
        Assert.Equal(3882205507.0, state.G["seed"]);
        var again = new State(new JsObject { ["seed"] = 7.0 });
        Assert.Equal("a", Helpers.Pick(again, new[] { "a", "b", "c" }));   // floor(0.00044 * 3) = 0
        Assert.Equal(0u, Helpers.ToUint32(double.NaN));
        Assert.Equal(4294967295u, Helpers.ToUint32(-1));
    }

    [Fact]
    public void HelpersMatchJavaScript()
    {
        Assert.Equal(0, Helpers.Round(0.49999999999999994));
        Assert.Equal(-2, Helpers.Round(-2.5));
        Assert.Equal(3, Helpers.Round(2.5));
        Assert.Equal(1.01, Helpers.R2(1.005 + 1e-12));
        Assert.Equal(1, Helpers.R2(1.005));    // JS: Math.round(100.49999999999999)/100 = 1
        Assert.Equal(5, Helpers.Clamp(9, 0, 5));
        Assert.True(double.IsNaN(Helpers.Clamp(double.NaN, 0, 5)));
        Assert.Equal("January 1836", Helpers.DateStr(0));
        Assert.Equal("December 1936", Helpers.DateStr(1211));
        Assert.Equal(1936, Helpers.YearOf(1200));
        Assert.Equal(6.0, Helpers.Sum(new[] { 1.0, 2.0, 3.0 }, x => x));
    }
}
