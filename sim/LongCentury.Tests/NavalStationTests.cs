#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class NavalStationTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void NavalMissionsAndTransfersMatchFrozenReference()
    {
        var fixturePath = Path.Combine(Here(), "naval-station-fixture.json");
        foreach (var entry in (List<object?>)Canon.Parse(File.ReadAllText(fixturePath))!)
        {
            var fixture = (JsObject)entry!;
            var state = Expand((JsObject)fixture["before"]!);
            var action = Js.Str(fixture.Get("action"));
            if (action == "run") Theatre.RunNavalOrders(state, Helpers.C(state, "HOM")!);
            else
            {
                var transfer = Theatre.TransferFleet(state, "HOM", "nort", "balt", 1, action == "dry");
                Assert.Equal(Canon.Write(fixture["result"]), Canon.Write(transfer));
            }
            Assert.Equal(Expand((JsObject)fixture["after"]!).FullText(), state.FullText());
        }
    }

    private static State Expand(JsObject snapshot)
    {
        var active = (JsObject)snapshot["prov"]!;
        var provinces = new JsObject();
        foreach (var id in World.Map.Order)
            provinces[id] = active[id] ?? new JsObject { ["id"] = id, ["waste"] = 1.0, ["t"] = "p", ["rail"] = 0.0, ["fort"] = 0.0 };
        var copy = (JsObject)Canon.Parse(Canon.Write(snapshot))!;
        copy["prov"] = Canon.Parse(Canon.Write(provinces));
        return State.FromCore(Canon.Write(copy));
    }
}
