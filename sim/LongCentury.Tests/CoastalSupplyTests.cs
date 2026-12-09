#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class CoastalSupplyTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void CoastalSupplyMatchesFrozenReference()
    {
        var cases = (List<object?>)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "coastal-supply-fixture.json")))!;
        foreach (var entry in cases)
        {
            var fixture = (JsObject)entry!;
            var active = (JsObject)fixture["active"]!;
            var provinces = new JsObject();
            foreach (var id in World.Map.Order)
                provinces[id] = active[id] ?? new JsObject { ["waste"] = true };

            var state = new State(new JsObject
            {
                ["prov"] = provinces, ["armies"] = fixture["forces"], ["c"] = fixture["c"], ["wars"] = fixture["wars"],
            });
            var army = (JsObject)((List<object?>)fixture["forces"]!)[0]!;
            var expected = fixture["expected"] is double hops ? (int?)hops : null;
            var actual = Military.LandSupplyHops(state, army);
            Assert.True(expected == actual, $"{fixture["name"]}: expected {expected}, got {actual}");
        }
    }
}
