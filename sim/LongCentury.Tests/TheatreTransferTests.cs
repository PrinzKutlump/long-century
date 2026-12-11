#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class TheatreTransferTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void TheatreTransfersAndRecruitmentMatchFrozenReference()
    {
        var path = Path.Combine(Here(), "theatre-transfer-fixture.json");
        var fixtures = (List<object?>)Canon.Parse(File.ReadAllText(path))!;
        foreach (var entry in fixtures)
        {
            var fixture = (JsObject)entry!;
            var state = Expand((JsObject)fixture["before"]!);
            var region = Js.Str(fixture.Get("region"));
            Assert.Equal(Canon.Write(fixture["objectives"]), Canon.Write(Theatre.Objectives(state, "HOM", region, "fall")));
            if (Js.Truthy(fixture.Get("recruit")))
                Military.RecruitTick(state, Helpers.C(state, "HOM")!);
            else
            {
                var actual = Theatre.Transfer(state, "HOM", region, "res", new JsObject { ["inf"] = 1.0 },
                    Js.Truthy(fixture.Get("dry")), Js.Str(fixture.Get("target")));
                Assert.Equal(Canon.Write(fixture["result"]), Canon.Write(actual));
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
