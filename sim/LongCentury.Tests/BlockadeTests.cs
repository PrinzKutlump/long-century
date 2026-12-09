#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class BlockadeTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void BlockadesMatchFrozenReference()
    {
        var path = Path.Combine(Here(), "blockade-fixture.json");
        var fixtures = (List<object?>)Canon.Parse(File.ReadAllText(path))!;
        foreach (var entry in fixtures)
        {
            var fixture = (JsObject)entry!;
            var state = State.FromCore(Canon.Write(fixture["before"]));
            if (Js.Truthy(fixture.Get("arrival")))
            {
                Steps.Ported["moveTick"](state, []);
                Steps.Ported["battleTick"](state, []);
            }
            Steps.Ported["blockadeMonth"](state, []);
            var expected = State.FromCore(Canon.Write(fixture["after"])).FullText();
            Assert.Equal((fixture["name"], expected), (fixture["name"], state.FullText()));
        }
    }
}
