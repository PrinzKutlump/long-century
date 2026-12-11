#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class MilitaryMonthTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheatreAndArmyMonthsMatchFrozenReference(bool resumeAfterEachStep)
    {
        var state = Expand(Read("military-month-initial.json"));
        for (var index = 1; index <= 4; index++)
        {
            var checkpoint = Read($"military-month-step-{index}.json");
            var expected = Expand((JsObject)checkpoint["state"]!);
            if (resumeAfterEachStep) state = State.FromCore(state.CoreText());
            state.G["t"] = expected.G["t"];

            Steps.Ported[Js.Str(checkpoint["step"])](state, new List<object?>());
            Assert.Equal(expected.FullText(), state.FullText());
        }
    }

    [Fact]
    public void MilitaryPhaseMatchesTurnOrder()
    {
        var state = Expand(Read("military-phase-initial.json"));
        var expected = Expand(Read("military-phase-after.json"));
        Turn.MilitaryPhase(state, (_, _) => throw new System.InvalidOperationException("No country in this fixture is AI-controlled."));
        Assert.Equal(expected.FullText(), state.FullText());
    }

    private static JsObject Read(string file) => (JsObject)Canon.Parse(File.ReadAllText(Path.Combine(Here(), file)))!;

    private static State Expand(JsObject snapshot)
    {
        var active = (JsObject)snapshot["prov"]!;
        var provinces = new JsObject();
        foreach (var id in World.Map.Order)
        {
            provinces[id] = active[id] ?? new JsObject
            {
                ["id"] = id, ["waste"] = 1.0, ["t"] = "p", ["rail"] = 0.0,
                ["fort"] = 0.0, ["pop"] = 0.0, ["x"] = 0.0, ["y"] = 0.0,
            };
        }
        snapshot["prov"] = provinces;
        return State.FromCore(Canon.Write(snapshot));
    }
}
