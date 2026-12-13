#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>NG2 (B261): the new-game relations, alliances, Mexico-Texas war, leaders and cash against the JS key.</summary>
public sealed class NewGameStartTests
{
    private static JsObject Fixture() => (JsObject)Canon.Parse(File.ReadAllText(PathOf("newgame_seed7_start.json")))!;
    private static JsObject Pops() => (JsObject)Canon.Parse(File.ReadAllText(PathOf("newgame_seed7_pops.json")))!;

    private static string PathOf(string name)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            foreach (var path in new[]
                     {
                         Path.Combine(dir.FullName, "Fixtures", name),
                         Path.Combine(dir.FullName, "sim", "LongCentury.Tests", "Fixtures", name),
                     })
                if (File.Exists(path)) return path;
        throw new FileNotFoundException(name);
    }

    private static IEnumerable<List<object?>> Rows(JsObject obj, string key) =>
        ((List<object?>)obj[key]!).OfType<List<object?>>();

    [Fact]
    public void RelationsAlliancesAndWarMatchTheAnswerKey()
    {
        var fixture = Fixture();
        var pairs = new Dictionary<string, double>(StringComparer.Ordinal);
        var tags = new SortedSet<string>(StringComparer.Ordinal) { "MEX", "TEX" };
        foreach (var row in Rows(fixture, "relations"))
        {
            var a = Js.Str(row[0]);
            var b = Js.Str(row[1]);
            pairs[$"{a}|{b}"] = Js.Num(row[2]);
            tags.Add(a);
            tags.Add(b);
        }
        foreach (var row in Rows(fixture, "alliances"))
        {
            tags.Add(Js.Str(row[0]));
            tags.Add(Js.Str(row[1]));
        }

        var state = Campaign(tags);
        NewGameStart.Start(state);

        foreach (var a in tags)
            foreach (var b in tags)
            {
                if (a == b) continue;
                var expected = pairs.GetValueOrDefault($"{a}|{b}", pairs.GetValueOrDefault($"{b}|{a}", 0));
                Assert.Equal(expected, Js.Num(((JsObject)Helpers.C(state, a)!["rel"]!)[b]));
            }

        var alliances = Rows(fixture, "alliances").Select(row => (Js.Str(row[0]), Js.Str(row[1]))).ToList();
        foreach (var (a, b) in alliances)
        {
            Assert.Contains(b, (List<object?>)Helpers.C(state, a)!["ally"]!);
            Assert.Contains(a, (List<object?>)Helpers.C(state, b)!["ally"]!);
        }
        Assert.All(tags, tag => Assert.Equal(
            alliances.Count(pair => pair.Item1 == tag || pair.Item2 == tag),
            ((List<object?>)Helpers.C(state, tag)!["ally"]!).Count));

        var war = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["wars"]!));
        var expectedWar = (JsObject)fixture["war"]!;
        Assert.Equal(Js.Str(expectedWar.Get("id")), Js.Str(war.Get("id")));
        Assert.Equal(((List<object?>)expectedWar["att"]!).Select(Js.Str), ((List<object?>)war["att"]!).Select(Js.Str));
        Assert.Equal(((List<object?>)expectedWar["def"]!).Select(Js.Str), ((List<object?>)war["def"]!).Select(Js.Str));
        Assert.Contains("w1", (List<object?>)Helpers.C(state, "MEX")!["war"]!);
        Assert.Contains("w1", (List<object?>)Helpers.C(state, "TEX")!["war"]!);
    }

    [Fact]
    public void LeadersAndCashMatchTheAnswerKey()
    {
        var fixture = Fixture();
        var cashState = CashState(fixture);
        Economy.SeedCash(cashState);

        foreach (var entry in ((JsObject)fixture["nations"]!).Select(item => (item.Key, (JsObject)item.Value!)))
        {
            var tag = entry.Key;
            var row = entry.Item2;
            var country = new JsObject { ["tag"] = tag, ["cul"] = row.Get("cul"), ["alive"] = true };
            var units = new List<object?>();
            for (var i = 0; i < (int)Js.Num(row.Get("units")); i++) units.Add(new JsObject { ["k"] = "inf" });
            var state = new State(new JsObject
            {
                ["t"] = 0.0, ["seed"] = row.Get("seed"), ["gid"] = row.Get("gid"), ["player"] = null,
                ["c"] = new JsObject { [tag] = country },
                ["prov"] = new JsObject(),
                ["armies"] = new List<object?> { new JsObject { ["o"] = tag, ["u"] = units } },
            });

            Military.StartLeaders(state, country);

            Assert.Equal(Js.Num(row.Get("lead")), Js.Num(country.Get("lead")), 12);
            var expected = ((List<object?>)row["leaders"]!).OfType<List<object?>>().ToList();
            var actual = ((List<object?>)country["leaders"]!).OfType<JsObject>().ToList();
            Assert.Equal(expected.Count, actual.Count);
            var fields = new[] { "id", "n", "atk", "def", "mv", "age" };
            for (var i = 0; i < expected.Count; i++)
                for (var f = 0; f < fields.Length; f++)
                    Assert.Equal(Js.Str(expected[i][f]), Js.Str(actual[i].Get(fields[f])));
        }

        foreach (var entry in ((JsObject)fixture["cash"]!).Select(item => (item.Key, (List<object?>)item.Value!)))
        {
            var province = Helpers.P(cashState, entry.Key)!;
            double cash = 0, inc = 0;
            foreach (var pop in ((List<object?>)province["pops"]!).OfType<JsObject>())
            {
                cash += Js.Num(pop.Get("cash"));
                inc += Js.Num(pop.Get("inc"));
            }
            Assert.Equal(Js.Num(entry.Item2[0]), cash, 6);
            Assert.Equal(Js.Num(entry.Item2[1]), inc, 6);
        }
    }

    private static State CashState(JsObject fixture)
    {
        var data = (JsObject)((JsObject)Pops()["pops"]!)["7"]!;
        var nations = new JsObject();
        var provinces = new JsObject();
        foreach (var row in ((List<object?>)data["provinces"]!).OfType<JsObject>())
        {
            var owner = Js.Str(row.Get("o"));
            if (!nations.ContainsKey(owner))
                nations[owner] = new JsObject { ["tag"] = owner, ["bp"] = new JsObject(), ["tech"] = new JsObject() };
            var pops = ((List<object?>)row["pops"]!).OfType<List<object?>>()
                .Select(pop => (object?)new JsObject { ["t"] = pop[0], ["n"] = pop[2] }).ToList();
            provinces[Js.Str(row.Get("id"))] = new JsObject
            {
                ["id"] = row.Get("id"), ["o"] = row.Get("o"), ["pops"] = pops,
            };
        }
        var price = new JsObject();
        foreach (var pair in Rows(fixture, "price")) price[Js.Str(pair[0])] = pair[1];
        return new State(new JsObject
        {
            ["t"] = 0.0, ["seed"] = 7.0, ["player"] = "SWI",
            ["c"] = nations, ["prov"] = provinces, ["price"] = price,
        });
    }

    private static State Campaign(IEnumerable<string> tags)
    {
        var nations = new JsObject();
        foreach (var tag in tags)
            nations[tag] = new JsObject
            {
                ["tag"] = tag, ["alive"] = true, ["rel"] = new JsObject(),
                ["ally"] = new List<object?>(), ["war"] = new List<object?>(),
            };
        return new State(new JsObject
        {
            ["t"] = 0.0, ["seed"] = 7.0, ["player"] = "SWI", ["c"] = nations,
            ["prov"] = new JsObject(), ["wars"] = new List<object?>(),
        });
    }
}
