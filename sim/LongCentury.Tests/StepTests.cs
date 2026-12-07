#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD9a (#773): data tables from data/export, the full-state text and the first ported step.</summary>
public sealed class StepTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void EveryExportTableRoundTrips()
    {
        var dir = Data.FindExportDir(Here());
        var data = Data.Load(dir);
        var (files, constants) = data.Encode();
        Assert.True(files.Count > 90);
        foreach (var (name, value) in files)
            Assert.True(Canon.Write(Canon.Parse(File.ReadAllText(Path.Combine(dir, name)))) == Canon.Write(value), name + " differs");
        Assert.Equal(Canon.Write(Canon.Parse(File.ReadAllText(Path.Combine(dir, "constants.json")))), Canon.Write(constants));
        // A shared row stays one object: WORLD.provs holds the WORLD_PROVINCES_1 rows themselves.
        var world = (JsObject)data["WORLD"]!;
        Assert.Same(((List<object?>)data["WORLD_PROVINCES_1"]!)[0], ((List<object?>)world["provs"]!)[0]);
        Assert.IsType<JsSet>(data["MINE_GOODS"]);
        Assert.Equal(5.0, data["MODEL_REV"]);
    }

    [Fact]
    public void FullTextKeepsCachesButNotPlist()
    {
        var g = (JsObject)Canon.Parse(
            "{\"t\":0,\"seed\":7,\"player\":\"SWI\",\"_popD\":{\"x\":1},\"prov\":{\"A\":{\"o\":\"FRA\",\"pop\":10,\"landUse\":2,\"ext\":{}}},\"c\":{}}")!;
        var state = new State(g) { Uid = 3 };
        state.G["plist"] = new List<object?> { state.Prov["A"] };
        Assert.Equal("{\"t\":0,\"seed\":7,\"player\":\"SWI\",\"_popD\":{\"x\":1},\"prov\":{\"A\":{\"o\":\"FRA\",\"pop\":10,\"landUse\":2,\"ext\":{}}},\"c\":{}," +
                     "\"nextArmyId\":3,\"saveSchema\":3,\"ruleset\":\"classic\"}", state.FullText());
        Assert.Equal(state.FullText(), State.FromCore(state.FullText()).FullText());
    }

    [Fact]
    public void RoundHouseholdStateMatchesJavaScript()
    {
        // Answers from node: householdPrecision and roundHouseholdState as in src/turn.js (pop sums the rounded n).
        Assert.Equal(7527.04055, Turn.HouseholdPrecision(7527.040548181516));
        Assert.Equal(0.000001, Turn.HouseholdPrecision(0.000001));      // below 1e-5: unchanged
        Assert.Equal(2e9 + 0.123456, Turn.HouseholdPrecision(2e9 + 0.123456));
        Assert.Null(Turn.HouseholdPrecision(null));                      // Math.abs(null) is 0: kept as null
        Assert.True(double.IsNaN((double)Turn.HouseholdPrecision(JsUndefined.Value)!));
        var g = (JsObject)Canon.Parse("{\"seed\":7,\"prov\":{\"A\":{\"pop\":1,\"pops\":[{\"n\":1.234567,\"cash\":2,\"_tax\":0.1234567}," +
                                      "{\"n\":2.000004}]},\"B\":{\"pop\":9,\"pops\":[]}}}")!;
        var state = new State(g);
        Turn.Register();
        Steps.Ported["roundHouseholdState"](state, new List<object?>());
        Assert.Equal("{\"pop\":3.2345699999999997,\"pops\":[{\"n\":1.23457,\"cash\":2,\"_tax\":0.12346,\"inc\":null,\"lit\":null,\"mil\":null,\"con\":null," +
                     "\"ld\":null,\"ed\":null,\"xd\":null,\"job\":null},{\"n\":2,\"cash\":null,\"inc\":null,\"lit\":null,\"mil\":null,\"con\":null," +
                     "\"ld\":null,\"ed\":null,\"xd\":null,\"job\":null}]}", Canon.Write(state.Prov["A"]));
        Assert.Equal(9.0, ((JsObject)state.Prov["B"]!)["pop"]);
    }
}
