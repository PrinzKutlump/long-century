#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>
/// GD9d (#777): the building effects, project completion and V8's Math.pow. investMonth itself is checked against the JS
/// game by tools/parity.py --step investMonth (quick tier).
/// </summary>
public sealed class InvestmentTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void PowMatchesNodeAnswerKey()
    {
        var lines = File.ReadAllLines(Path.Combine(Here(), "pow-cases.txt")).Where(l => l.Length > 0).ToList();
        Assert.True(lines.Count > 3000);
        foreach (var line in lines)
        {
            var parts = line.Split(' ');
            double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
            var got = Js.Pow(D(parts[0]), D(parts[1]));
            Assert.True(parts[2] == "NaN" ? double.IsNaN(got) : got.Equals(D(parts[2])), line + " gave " + got.ToString("R", CultureInfo.InvariantCulture));
        }
    }

    [Fact]
    public void EveryBuildingHasItsEffect()
    {
        var bld = (JsObject)Tables.Get("BLD");
        Assert.Equal(25, bld.Count);
        foreach (var (key, row) in bld)
        {
            var source = ((JsFunction)((JsObject)row!)["up"]!).Source;
            // The port knows each building's JS effect: its own field for the six old buildings, p.bx for the rest.
            Assert.Equal(Projects.UpSource.TryGetValue(key, out var own) ? own : Projects.BxUpSource, source);
        }
    }

    [Fact]
    public void BuildingEffectsRaiseTheirLevel()
    {
        var p = new JsObject { ["id"] = "X", ["fort"] = 1.0 };
        Projects.Up("fort", p);
        Projects.Up("port", p);
        Projects.Up("port", p);
        Projects.Up("school", p);
        Projects.Up("bank", p);
        Projects.Up("school", p);
        Assert.Equal("{\"id\":\"X\",\"fort\":2,\"port\":2,\"bx\":{\"school\":2,\"bank\":1}}", Canon.Write(p));
        var q = new JsObject();
        Projects.Up("fort", q);                                           // p.fort++ on a missing field: NaN, written null
        Assert.Equal("{\"fort\":null}", Canon.Write(q));
        Assert.Throws<KeyNotFoundException>(() => Projects.Up("castle", q));
    }

    [Fact]
    public void PlayerCompletionsAreRecordedAndAnnounced()
    {
        var g = (JsObject)Canon.Parse("{\"t\":24,\"seed\":7,\"player\":\"AAA\",\"msgs\":[],\"c\":{\"AAA\":{\"tag\":\"AAA\",\"n\":\"Aland\"}," +
            "\"BBB\":{\"tag\":\"BBB\",\"n\":\"Bland\"}},\"prov\":{\"P1\":{\"id\":\"P1\",\"n\":\"Port Royal\",\"o\":\"AAA\",\"rail\":1," +
            "\"factories\":[{\"g\":\"steel\",\"lv\":2,\"m\":0}],\"build\":[]}}}")!;
        var state = new State(g);
        var c = (JsObject)state.Nations["AAA"]!;
        var p = state.Prov["P1"] as JsObject;
        var bld = new JsObject { ["k"] = "bld", ["b"] = "school", ["left"] = new JsObject(), ["paid"] = 400.0, ["pid"] = "p1" };
        Projects.CompleteProject(state, c, p!, bld, c);
        var upg = new JsObject { ["k"] = "upg", ["g"] = "steel", ["to"] = 1.0, ["left"] = new JsObject(), ["paid"] = 9.0 };
        Projects.CompleteProject(state, c, p!, upg, c);
        var fac = new JsObject { ["k"] = "fac", ["g"] = "paper", ["left"] = new JsObject(), ["fo"] = "BBB", ["paid"] = 1.0 };
        Projects.CompleteProject(state, c, p!, fac, (JsObject)state.Nations["BBB"]!);
        Projects.CompleteProject(state, c, p!, new JsObject { ["k"] = "rail", ["left"] = new JsObject() }, c);
        Assert.Equal(new[]
        {
            "A railway is finished in Port Royal.",
            "A paper factory opens in Port Royal, built with capital from Bland.",
            "The steel works in Port Royal is modernized: Steel-age process.",
            "School completed in Port Royal.",
        }, ((List<object?>)g["msgs"]!).Select(m => (string)((JsObject)m!)["txt"]!));
        Assert.Equal("{\"id\":\"P1\",\"n\":\"Port Royal\",\"o\":\"AAA\",\"rail\":2,\"factories\":[{\"g\":\"steel\",\"lv\":2,\"m\":1}," +
                     "{\"g\":\"paper\",\"lv\":1,\"own\":\"cap\",\"cash\":600,\"staff\":1,\"loss\":0,\"fo\":\"BBB\"}],\"build\":[],\"bx\":{\"school\":1}}",
            Canon.Write(p));
        Assert.Equal("[{\"t\":24,\"province\":\"P1\",\"kind\":\"school\",\"owner\":\"AAA\",\"paid\":400}]", Canon.Write(c["completedWorks"]));
        Assert.Equal(24.0, ((JsObject)state.Nations["BBB"]!)["projectDoneAt"]);
        Assert.Equal(1.0, bld["done"]);
    }

    [Fact]
    public void StartsTakeNewProjectIds()
    {
        var g = (JsObject)Canon.Parse("{\"t\":0,\"prov\":{\"P\":{\"id\":\"P\",\"build\":[]}}}")!;
        var state = new State(g);
        var p = (JsObject)state.Prov["P"]!;
        var c = new JsObject { ["tag"] = "AAA", ["econ"] = "laissez", ["civ"] = false };
        Projects.StartFactory(state, c, p, "steel", false);
        Projects.StartRail(state, p);
        Assert.Equal("[{\"k\":\"fac\",\"g\":\"steel\",\"left\":{\"timber\":6750,\"cement\":1125,\"machinery\":338},\"state\":false,\"pid\":\"p1\"}," +
                     "{\"k\":\"rail\",\"left\":{\"timber\":2400,\"cement\":300,\"steel\":250},\"state\":true,\"pid\":\"p2\"}]", Canon.Write(p["build"]));
        Assert.Equal(2.0, g["projectSeq"]);
    }
}
