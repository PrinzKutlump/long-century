#nullable enable
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class EndWarUnifyTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Theory]
    [InlineData("unifyWin", "att")]
    [InlineData("germanWin", "att")]
    [InlineData("defenderWin", "def")]
    [InlineData("annexUnify", "att")]
    public void EndWarMatchesTheFrozenReference(string key, string winner)
    {
        var fixture = (JsObject)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "endwar-unify-fixture.json")))!;
        var scenario = (JsObject)fixture[key]!;
        var state = State.FromCore(Canon.Write(scenario["before"]));
        var war = War.WarOf(state, "w1")!;
        Diplomacy.EndWar(state, war, winner);
        Assert.Equal(State.FromCore(Canon.Write(scenario["after"])).FullText(), state.FullText());
    }
}
