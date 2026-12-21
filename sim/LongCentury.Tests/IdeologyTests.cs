#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>POL5 (#1490, B379): ideology shift movements through Politics.Movements.</summary>
public sealed class IdeologyTests
{
    private static State MakeState(string gov, string ideo, string pops, string extraNation = "")
    {
        var json = "{\"t\":0,\"seed\":7,\"player\":\"Testland\",\"c\":{" +
            "\"Testland\":{\"tag\":\"Testland\",\"n\":\"Testland\",\"alive\":true,\"gov\":\"" + gov +
            "\",\"ideo\":\"" + ideo + "\",\"cul\":\"test\",\"acc\":[],\"reforms\":{\"parties\":0,\"press\":0}," +
            "\"stat\":{\"pop\":100},\"war\":[],\"rel\":{},\"tech\":{},\"cap\":\"P\"}" + extraNation + "}," +
            "\"prov\":{\"P\":{\"id\":\"P\",\"n\":\"P\",\"o\":\"Testland\",\"ctl\":\"Testland\",\"pop\":100," +
            "\"core\":[\"Testland\"],\"build\":[],\"pops\":[" + pops + "]}}," +
            "\"armies\":[],\"msgs\":[],\"log\":[],\"nextArmyId\":1,\"saveSchema\":3,\"ruleset\":\"classic\"}";
        return State.FromCore(json);
    }

    private static IReadOnlyList<Politics.Movement> Movements(State state) =>
        Politics.Movements(state, Helpers.C(state, "Testland")!);

    [Fact]
    public void LiberalPopUnderConservativeNationMakesStrength()
    {
        var state = MakeState("abs", "CON",
            """{"t":"FAR","c":"test","n":100,"mil":7,"id":{"LIB":1}}""");
        var movement = Assert.Single(Movements(state));
        Assert.Equal("I:LIB", movement.Key);
        Assert.Equal(40.0, movement.Strength);
    }

    [Fact]
    public void LiberalPopMakesNoMovementWhenNationIsAlreadyLiberal()
    {
        var state = MakeState("abs", "LIB",
            """{"t":"FAR","c":"test","n":100,"mil":7,"id":{"LIB":1}}""");
        Assert.Empty(Movements(state));
    }

    [Fact]
    public void ReactionaryInDemocracyMakesNoMovement()
    {
        var state = MakeState("dem", "REA",
            """{"t":"FAR","c":"test","n":100,"mil":7,"id":{"REA":1}}""");
        Assert.Empty(Movements(state));
    }

    [Fact]
    public void FutureIdeologyIsSkippedForTheNextBest()
    {
        var state = MakeState("abs", "CON",
            """{"t":"FAR","c":"test","n":100,"mil":7,"id":{"FAS":0.9,"LIB":0.5}}""");
        var movement = Assert.Single(Movements(state));
        Assert.Equal("I:LIB", movement.Key);
        Assert.Equal(40.0, movement.Strength);
    }

    [Fact]
    public void UnacceptedCultureMakesNationMovementOnlyWhenACounterpartExists()
    {
        var dormant = MakeState("abs", "CON",
            """{"t":"FAR","c":"polish","n":100,"mil":6,"id":{}}""");
        Assert.Equal("N:polish", Assert.Single(Movements(dormant)).Key);

        var living = MakeState("abs", "CON",
            """{"t":"FAR","c":"odd","n":100,"mil":6,"id":{}}""",
            ",\"Otherland\":{\"tag\":\"Otherland\",\"n\":\"Otherland\",\"alive\":true,\"cul\":\"odd\",\"ideo\":\"CON\",\"gov\":\"abs\",\"reforms\":{}}");
        Assert.Equal("N:odd", Assert.Single(Movements(living)).Key);

        var none = MakeState("abs", "CON",
            """{"t":"FAR","c":"unknown","n":100,"mil":6,"id":{}}""");
        Assert.Empty(Movements(none));
    }
}
