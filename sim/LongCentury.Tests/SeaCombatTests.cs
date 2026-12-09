#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class SeaCombatTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void NavalBattlesAndInterceptionMatchFrozenReference()
    {
        var path = Path.Combine(Here(), "sea-combat-fixture.json");
        var fixtures = (List<object?>)Canon.Parse(File.ReadAllText(path))!;
        foreach (var entry in fixtures)
        {
            var fixture = (JsObject)entry!;
            var state = Expand((JsObject)fixture["before"]!);
            Steps.Ported[Js.Str(fixture.Get("step"))](state, []);
            var expected = Expand((JsObject)fixture["after"]!).FullText();
            Assert.Equal((fixture["name"], expected), (fixture["name"], state.FullText()));
        }
    }

    private static State Expand(JsObject snapshot)
    {
        var active = (JsObject)snapshot["prov"]!;
        var provinces = new JsObject();
        foreach (var id in World.Map.Order)
            provinces[id] = active[id] ?? new JsObject { ["waste"] = true };
        var copy = (JsObject)Canon.Parse(Canon.Write(snapshot))!;
        copy["prov"] = Canon.Parse(Canon.Write(provinces));
        return new State(copy);
    }
}
