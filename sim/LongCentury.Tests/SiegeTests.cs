#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class SiegeTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void SiegesMatchFrozenReference()
    {
        var fixtures = (List<object?>)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "siege-fixture.json")))!;
        foreach (var entry in fixtures)
        {
            var fixture = (JsObject)entry!;
            var snapshots = (List<object?>)fixture["states"]!;
            var state = State.FromCore(Canon.Write(snapshots[0]));
            for (var month = 1; month < snapshots.Count; month++)
            {
                if (month > 1)
                {
                    state = State.FromCore(state.FullText());
                    state.G["t"] = Js.Num(state.G["t"]) + 1;
                }

                Steps.Ported["siegeTick"](state, []);
                var expected = State.FromCore(Canon.Write(snapshots[month])).FullText();
                Assert.Equal((fixture["name"], expected), (fixture["name"], state.FullText()));
            }
        }
    }
}
