#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class TransportTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Theory]
    [InlineData("hostile-landing")]
    [InlineData("friendly-landing")]
    [InlineData("fleet-sail")]
    [InlineData("reserved-capacity")]
    [InlineData("moving-transport")]
    [InlineData("damaged-transport")]
    public void NavalMovementMatchesFrozenReference(string scenario)
    {
        var path = Path.Combine(Here(), $"transport-{scenario}.json");
        var fixture = (JsObject)Canon.Parse(File.ReadAllText(path))!;
        var state = Expand((JsObject)fixture["before"]!);
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        var target = Js.Str(fixture.Get("target"));
        Assert.Equal(Canon.Write(fixture["check"]), Canon.Write(Military.SeaCheck(state, army, target)));
        Assert.Equal(Js.Num(fixture.Get("capacity")), Military.TransportCapacity(state, "HOME"));
        Assert.Equal((bool)fixture["ok"]!, Military.OrderMove(state, army, target));
        Assert.Equal(Expand((JsObject)fixture["ordered"]!).FullText(), state.FullText());

        foreach (var expected in (List<object?>)fixture["months"]!)
        {
            state = State.FromCore(state.FullText());
            Steps.Ported["moveTick"](state, []);
            Assert.Equal(Expand((JsObject)expected!).FullText(), state.FullText());
        }
    }

    private static State Expand(JsObject snapshot)
    {
        var active = (JsObject)snapshot["prov"]!;
        var provinces = new JsObject();
        foreach (var id in World.Map.Order)
            provinces[id] = active[id] ?? new JsObject { ["t"] = "p", ["rail"] = 0.0, ["fort"] = 0.0, ["waste"] = true };

        var copy = (JsObject)Canon.Parse(Canon.Write(snapshot))!;
        copy["prov"] = Canon.Parse(Canon.Write(provinces));
        return new State(copy);
    }
}
