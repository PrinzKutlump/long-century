#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class TheatreOrdersTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void OrdersMatchFrozenReference()
    {
        var path = Path.Combine(Here(), "theatre-orders-fixture.json");
        foreach (var entry in (List<object?>)Canon.Parse(File.ReadAllText(path))!)
        {
            var fixture = (JsObject)entry!;
            var state = Expand((JsObject)fixture["before"]!);
            var region = Js.Str(fixture.Get("region"));
            Theatre.ExecuteOrders(state, "HOM", region);
            Assert.Equal(Expand((JsObject)fixture["after"]!).FullText(), state.FullText());
            if (fixture["evaluation"] is JsObject evaluation)
            {
                Assert.Equal(Canon.Write(evaluation), Canon.Write(Theatre.Evaluate(state, "HOM", region)));
                var advice = Theatre.Advice(state, "HOM", region)!;
                advice.Remove("E");
                Assert.Equal(Canon.Write(fixture["advice"]), Canon.Write(advice));
                Theatre.ApplyAiStances(state, Helpers.C(state, "HOM")!);
                Assert.Equal(Expand((JsObject)fixture["afterStances"]!).FullText(), state.FullText());
            }
        }
    }

    private static State Expand(JsObject snapshot)
    {
        var active = (JsObject)snapshot["prov"]!;
        var provinces = new JsObject();
        foreach (var id in World.Map.Order)
            provinces[id] = active[id] ?? new JsObject
            {
                ["id"] = id, ["waste"] = 1.0, ["t"] = "p", ["rail"] = 0.0, ["fort"] = 0.0, ["pop"] = 0.0, ["x"] = 0.0, ["y"] = 0.0,
            };
        var copy = (JsObject)Canon.Parse(Canon.Write(snapshot))!;
        copy["prov"] = Canon.Parse(Canon.Write(provinces));
        return State.FromCore(Canon.Write(copy));
    }
}
