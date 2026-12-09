#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class TheatreStateTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void TheatreStateAndQueriesMatchFrozenReference()
    {
        var fixture = (JsObject)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "theatre-state-fixture.json")))!;
        var initial = (JsObject)fixture["before"]!;
        var active = (JsObject)initial["prov"]!;
        var provinces = new JsObject();
        foreach (var id in World.Map.Order)
            provinces[id] = active[id] ?? new JsObject { ["id"] = id, ["waste"] = 1.0 };
        initial["prov"] = provinces;
        var state = new State(initial);
        var region = Js.Str(fixture.Get("region"));
        var missing = Theatre.Get(state, "HOM", region, false);
        var created = Theatre.Get(state, "HOM", region, true);
        var actual = new JsObject
        {
            ["missing"] = missing, ["created"] = created, ["state"] = state.G["th"],
            ["counts"] = Theatre.BrigadeCounts(state, "HOM", region), ["hub"] = Theatre.Hub(state, "HOM", region),
            ["regions"] = Theatre.ListRegions(state, "HOM"), ["foes"] = Theatre.Foes(state, "HOM"),
            ["fronts"] = Theatre.Fronts(state, "HOM", region), ["peaceFronts"] = Theatre.Fronts(state, "PEACE", region),
        };
        Assert.Equal(Canon.Write(fixture["expected"]), Canon.Write(actual));
    }
}
