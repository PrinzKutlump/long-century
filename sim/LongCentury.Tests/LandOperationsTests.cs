#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class LandOperationsTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void LandOrderThroughOccupationMatchesFrozenReference()
    {
        var path = Path.Combine(Here(), "land-operations-fixture.json");
        var fixture = (JsObject)Canon.Parse(File.ReadAllText(path))!;
        var state = Expand((JsObject)fixture["initial"]!);
        var armies = ((List<object?>)state.G["armies"]!).Cast<JsObject>().ToArray();
        Assert.True(Military.OrderLandMove(state, armies[0], Js.Str(fixture.Get("target"))));
        Assert.Equal(Expand((JsObject)fixture["ordered"]!).FullText(), state.FullText());

        foreach (var entry in ((List<object?>)fixture["months"]!).Cast<JsObject>())
        {
            var expected = Expand((JsObject)entry["state"]!);
            state.G["t"] = expected.G["t"];
            foreach (var army in armies)
            {
                army["_fought"] = 0.0;
                army["_lost"] = 0.0;
                army["bt"] = 0.0;
            }
            Military.MoveLandArmies(state);
            Military.LandBattleTick(state);
            Military.SiegeTick(state);
            Assert.Equal(expected.FullText(), state.FullText());
            var hops = ((List<object?>)entry["hops"]!).Select(value => value is double n ? (int?)n : null);
            Assert.Equal(hops, armies.Select(army => Military.LandSupplyHops(state, army)));
        }
    }

    private static State Expand(JsObject snapshot)
    {
        var active = (JsObject)snapshot["prov"]!;
        var provinces = new JsObject();
        foreach (var id in World.Map.Order)
            provinces[id] = active[id] ?? new JsObject
            {
                ["id"] = id, ["t"] = "p", ["rail"] = 0.0, ["fort"] = 0.0, ["waste"] = true,
            };
        var copy = (JsObject)Canon.Parse(Canon.Write(snapshot))!;
        copy["prov"] = Canon.Parse(Canon.Write(provinces));
        return new State(copy);
    }
}
