#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>NG1 (B261): genPops, mkPop, startForces, spreadForces, ensureExt and baseIdeo against the JS answer key.</summary>
public sealed class NewGameBuildTests
{
    private static JsObject Fixture() => (JsObject)Canon.Parse(File.ReadAllText(FixturePath()))!;

    private static string FixturePath()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            foreach (var path in new[]
                     {
                         Path.Combine(dir.FullName, "Fixtures", "newgame_seed7_pops.json"),
                         Path.Combine(dir.FullName, "sim", "LongCentury.Tests", "Fixtures", "newgame_seed7_pops.json"),
                     })
                if (File.Exists(path)) return path;
        throw new FileNotFoundException("newgame_seed7_pops.json");
    }

    [Theory]
    [InlineData("7")]
    [InlineData("11")]
    public void PopsMatchTheAnswerKey(string seed)
    {
        var fixture = (JsObject)Fixture()["pops"]!;
        var data = (JsObject)fixture[seed]!;
        var nations = (JsObject)data["nations"]!;
        foreach (var row in ((List<object?>)data["provinces"]!).OfType<JsObject>())
        {
            var province = new JsObject();
            foreach (var key in new[] { "id", "o", "pop", "c", "mc", "mp", "f", "mine" }) province[key] = row.Get(key);
            var country = (JsObject)nations[Js.Str(row.Get("o"))!]!;
            NewGameBuild.GenPops(province, country);
            var expected = ((List<object?>)row["pops"]!).OfType<List<object?>>().ToList();
            var actual = ((List<object?>)province["pops"]!).OfType<JsObject>().ToList();
            Assert.Equal(expected.Count, actual.Count);
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.Equal(Js.Str(expected[i][0]), Js.Str(actual[i].Get("t")));
                Assert.Equal(Js.Str(expected[i][1]), Js.Str(actual[i].Get("c")));
                Assert.Equal(Js.Num(expected[i][2]), Js.Num(actual[i].Get("n")), 9);
                Assert.Equal(Js.Num(expected[i][3]), Js.Num(actual[i].Get("lit")), 9);
                Assert.Equal(Js.Num(expected[i][4]), Js.Num(actual[i].Get("con")), 9);
                var ideo = (JsObject)expected[i][5]!;
                var got = (JsObject)actual[i]["id"]!;
                foreach (var key in ideo.Keys) Assert.Equal(Js.Num(ideo.Get(key)), Js.Num(got.Get(key)), 9);
            }
            var factories = ((List<object?>)province["factories"]!).OfType<JsObject>().ToList();
            var expectedFactories = ((List<object?>)row["factories"]!).OfType<List<object?>>().ToList();
            Assert.Equal(expectedFactories.Count, factories.Count);
            for (var i = 0; i < expectedFactories.Count; i++)
            {
                Assert.Equal(Js.Str(expectedFactories[i][0]), Js.Str(factories[i].Get("g")));
                Assert.Equal(Js.Num(expectedFactories[i][1]), Js.Num(factories[i].Get("lv")), 9);
            }
            Assert.Equal(Js.Num(row.Get("farmCap")), Js.Num(province.Get("farmCap")), 9);
            Assert.Equal(Js.Num(row.Get("mineCap")), Js.Num(province.Get("mineCap")), 9);
        }
    }

    [Theory]
    [InlineData("7")]
    [InlineData("11")]
    public void BaseIdeoMatchesTheAnswerKey(string seed)
    {
        var fixture = (JsObject)Fixture();
        var seedPops = (JsObject)((JsObject)fixture["pops"]!)[seed]!;
        var nations = (JsObject)seedPops["nations"]!;
        var ideo = (JsObject)((JsObject)fixture["ideo"]!)[seed]!;
        foreach (var tag in ideo.Keys)
        {
            var expected = ((List<object?>)ideo.Get(tag)!).OfType<JsObject>().ToList();
            for (var stratum = 0; stratum < 3; stratum++)
            {
                var got = NewGameBuild.BaseIdeo((JsObject)nations[tag]!, stratum);
                foreach (var key in expected[stratum].Keys)
                    Assert.Equal(Js.Num(expected[stratum].Get(key)), Js.Num(got.Get(key)), 9);
            }
        }
    }

    [Fact]
    public void EnsureExtFillsTheDefaults()
    {
        var g = new JsObject
        {
            ["c"] = new JsObject { ["FRA"] = new JsObject(), ["SWI"] = new JsObject() },
            ["plist"] = new List<object?> { new JsObject(), new JsObject() },
        };
        NewGameBuild.EnsureExt(g);
        var ext = Assert.IsType<JsObject>(g["ext"]);
        Assert.Equal(1.0, Js.Num(ext.Get("rev")));
        var rules = Assert.IsType<JsObject>(ext["rules"]);
        foreach (var key in new[] { "econ2", "society2", "techTrade2", "war2" })
            Assert.False(Js.Truthy(rules.Get(key)));
        Assert.All(((JsObject)g["c"]!).Select(entry => entry.Value), c => Assert.IsType<JsObject>(((JsObject)c!)["ext"]));
        Assert.All(((List<object?>)g["plist"]!).OfType<JsObject>(), p => Assert.IsType<JsObject>(p["ext"]));
        NewGameBuild.EnsureExt(g);
        Assert.Equal(1.0, Js.Num(((JsObject)g["ext"]!).Get("rev")));
    }

    [Fact]
    public void ForcesMatchTheAnswerKey()
    {
        var forces = (JsObject)Fixture()["forces"]!;
        var nations = (JsObject)forces["nations"]!;
        var ordered = ((List<object?>)forces["provinces"]!).OfType<JsObject>()
            .OrderBy(p => World.Map.Order.IndexOf(Js.Str(p.Get("id")))).ToList();
        var provinces = new JsObject();
        foreach (var province in ordered) provinces[Js.Str(province.Get("id"))] = province;
        var state = new State(new JsObject
        {
            ["t"] = 0.0, ["seed"] = 7.0, ["player"] = "SWI",
            ["c"] = nations, ["prov"] = provinces, ["armies"] = new List<object?>(),
        });
        NewGameBuild.StartForces(state, (JsObject)nations["FRA"]!);
        NewGameBuild.SpreadForces(state, (JsObject)nations["FRA"]!);
        var actual = ((List<object?>)state.G["armies"]!).OfType<JsObject>().ToList();
        var expected = ((List<object?>)forces["armies"]!).OfType<JsObject>().ToList();
        Assert.Equal(expected.Count, actual.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            Assert.Equal(Js.Str(expected[i].Get("id")), Js.Str(actual[i].Get("id")));
            Assert.Equal(Js.Str(expected[i].Get("o")), Js.Str(actual[i].Get("o")));
            Assert.Equal(Js.Str(expected[i].Get("loc")), Js.Str(actual[i].Get("loc")));
            Assert.Equal(Js.Truthy(expected[i].Get("naval")), Js.Truthy(actual[i].Get("naval")));
            var want = ((List<object?>)expected[i]["u"]!).OfType<JsObject>().Select(u => Js.Str(u.Get("k"))).ToList();
            var got = ((List<object?>)actual[i]["u"]!).OfType<JsObject>().Select(u => Js.Str(u.Get("k"))).ToList();
            Assert.Equal(want, got);
        }
    }
}
