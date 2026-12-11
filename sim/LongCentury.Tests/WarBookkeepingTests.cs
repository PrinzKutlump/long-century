#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class WarBookkeepingTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void WarIdsParticipantsAndPaymentsMatchFrozenReference()
    {
        var fixture = (JsObject)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "war-bookkeeping-fixture.json")))!;
        var state = State.FromCore(Canon.Write(fixture["before"]));
        var ids = (List<object?>)fixture["ids"]!;
        Assert.Equal(ids[0], Diplomacy.NextWarId(state));
        state = State.FromCore(state.CoreText());
        Assert.Equal(ids[1], Diplomacy.NextWarId(state));

        var war = War.WarOf(state, "w119")!;
        Diplomacy.JoinWar(state, war, "BBB", 2);
        Diplomacy.JoinWar(state, war, "BBB", 1);
        Diplomacy.JoinWar(state, war, "DDD", 2);
        Diplomacy.JoinWar(state, war, "missing", 1);
        Steps.Ported["owesMonth"](state, []);
        Assert.Equal(State.FromCore(Canon.Write(fixture["after"])).FullText(), state.FullText());
        Diplomacy.EndWar(state, war, "att");
        Assert.Equal(State.FromCore(Canon.Write(fixture["afterPeace"])).FullText(), state.FullText());
    }
}
