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
    public void StalemateCountsEachMonthOnceBeforeWhitePeace()
    {
        var fixture = (JsObject)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "peace-month-fixture.json")))!;
        var state = State.FromCore(Canon.Write(fixture["monthStart"]));
        foreach (var expected in (List<object?>)fixture["months"]!)
        {
            var snapshot = State.FromCore(Canon.Write(expected));
            state.G["t"] = snapshot.G["t"];
            Steps.Ported["peaceMonth"](state, []);
            Assert.Equal(snapshot.FullText(), state.FullText());
        }
    }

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

        state = State.FromCore(Canon.Write(fixture["after"]));
        war = War.WarOf(state, "w119")!;
        string[] keys = ["reps", "hum"];
        Assert.Equal(Canon.Write(fixture["menu"]), Canon.Write(Diplomacy.PeaceTerms(state, war, 1).ConvertAll(x => (object?)x)));
        Assert.Equal(Canon.Write(fixture["verdict"]), Canon.Write(Diplomacy.JudgePeaceDeal(state, war, 1, keys)));
        Assert.Equal(Canon.Write(fixture["offer"]), Canon.Write(Diplomacy.OfferPeace(state, war, "deal", keys)));
        Assert.Equal(State.FromCore(Canon.Write(fixture["afterDeal"])).FullText(), state.FullText());
    }
}
