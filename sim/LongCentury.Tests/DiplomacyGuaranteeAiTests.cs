#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class DiplomacyGuaranteeAiTests
{
    private const string Alpha = "testland";
    private const string Rival = "rivalland";
    private const string Ally = "allyland";
    private const string Target = "targetland";

    private static JsObject Country(string tag)
    {
        return new JsObject
        {
            ["tag"] = tag, ["n"] = tag, ["alive"] = true, ["ai"] = false, ["civ"] = false,
            ["ally"] = new List<object?>(), ["war"] = new List<object?>(), ["guar"] = new List<object?>(),
            ["rel"] = new JsObject(), ["modRef"] = new List<object?>(), ["sphere"] = null, ["pres"] = 0.0,
        };
    }

    private static JsObject Army(string owner, params string[] kinds)
    {
        var units = new List<object?>();
        foreach (var kind in kinds) units.Add(new JsObject { ["k"] = kind, ["str"] = 1.0, ["org"] = 1.0 });
        return new JsObject { ["o"] = owner, ["naval"] = false, ["reb"] = false, ["u"] = units };
    }

    private static State NewState(IEnumerable<JsObject> countries, params JsObject[] armies)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = 0.0, ["seed"] = 7.0, ["player"] = null, ["c"] = nations,
            ["armies"] = armies.Cast<object?>().ToList(), ["prov"] = new JsObject(),
            ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
        });
    }

    private static JsObject Province(string id, string owner, double x, double y, double pop)
    {
        return new JsObject { ["id"] = id, ["o"] = owner, ["x"] = x, ["y"] = y, ["pop"] = pop };
    }

    [Fact]
    public void BackingWithNoArmiesReturnsZero()
    {
        var state = NewState(new[] { Country(Alpha), Country(Rival) });
        Assert.Equal(0.0, Diplomacy.Backing(state, Alpha, Rival), 9);
    }

    [Fact]
    public void BackingCountsAllyStrengthButSkipsRivalAsAlly()
    {
        var a = Country(Alpha);
        ((List<object?>)a["ally"]!).Add(Rival);
        ((List<object?>)a["ally"]!).Add(Ally);
        var state = NewState(new[] { a, Country(Rival), Country(Ally) }, Army(Ally, "inf"));
        Assert.Equal(3.6, Diplomacy.Backing(state, Alpha, Rival), 9);
    }

    [Fact]
    public void BackingAddsUnseenGuarantorStrength()
    {
        var guarantor = Country(Ally);
        ((List<object?>)guarantor["guar"]!).Add(Alpha);
        var state = NewState(new[] { Country(Alpha), Country(Rival), guarantor }, Army(Ally, "inf"));
        Assert.Equal(3.6, Diplomacy.Backing(state, Alpha, Rival), 9);
    }

    [Fact]
    public void BackingSkipsAllyWhoIsAlsoAGuarantor()
    {
        var a = Country(Alpha);
        ((List<object?>)a["ally"]!).Add(Ally);
        var guarantor = Country(Ally);
        ((List<object?>)guarantor["guar"]!).Add(Alpha);
        var state = NewState(new[] { a, Country(Rival), guarantor }, Army(Ally, "inf"));
        Assert.Equal(3.6, Diplomacy.Backing(state, Alpha, Rival), 9);
    }

    [Fact]
    public void BackingAddsCoalitionMemberAtHalfStrength()
    {
        var state = NewState(new[] { Country(Alpha), Country(Rival), Country(Ally) }, Army(Ally, "inf"));
        state.G["coal"] = new JsObject
        {
            [Rival] = new JsObject { ["mem"] = new List<object?> { Ally } },
        };
        Assert.Equal(3.0, Diplomacy.Backing(state, Alpha, Rival), 9);
    }

    [Fact]
    public void BackingSkipsCoalitionMemberAlreadySeenThroughSphere()
    {
        var a = Country(Alpha);
        a["sphere"] = Ally;
        var state = NewState(new[] { a, Country(Rival), Country(Ally) }, Army(Ally, "inf"));
        state.G["coal"] = new JsObject
        {
            [Rival] = new JsObject { ["mem"] = new List<object?> { Ally } },
        };
        Assert.Equal(4.2, Diplomacy.Backing(state, Alpha, Rival), 9);
    }

    [Fact]
    public void AiGuaranteesRevokesNonGreatPowerAiGuaranteesOnAnnualReview()
    {
        var ai = Country(Alpha);
        ai["ai"] = true;
        ((List<object?>)ai["guar"]!).Add(Target);
        var human = Country(Ally);
        ((List<object?>)human["guar"]!).Add(Target);
        var target = Country(Target);
        ((JsObject)target["rel"]!)[Alpha] = 10.0;
        var state = NewState(new[] { ai, human, target });
        state.G["t"] = 3.0;
        state.G["gp"] = new List<object?>();

        Diplomacy.AiGuarantees(state);

        Assert.Empty((List<object?>)ai["guar"]!);
        Assert.Equal(5.0, Js.Num(((JsObject)target["rel"]!).Get(Alpha)), 9);
        Assert.Contains(Target, (List<object?>)human["guar"]!);
    }

    [Fact]
    public void AiGuaranteesRevokesGreatPowerGuaranteeWhenPartnerIsInAnotherSphere()
    {
        var power = Country(Alpha);
        power["ai"] = true;
        ((List<object?>)power["guar"]!).Add(Target);
        var target = Country(Target);
        target["sphere"] = Ally;
        ((JsObject)target["rel"]!)[Alpha] = 10.0;
        var state = NewState(new[] { power, target });
        state.G["t"] = 3.0;
        state.G["gp"] = new List<object?> { Alpha };

        Diplomacy.AiGuarantees(state);

        Assert.Empty((List<object?>)power["guar"]!);
        Assert.Equal(5.0, Js.Num(((JsObject)target["rel"]!).Get(Alpha)), 9);
    }

    [Fact]
    public void AiGuaranteesRevokesGreatPowerGuaranteeWhenPartnerRelationIsTooLow()
    {
        var power = Country(Alpha);
        power["ai"] = true;
        ((List<object?>)power["guar"]!).Add(Target);
        var target = Country(Target);
        ((JsObject)target["rel"]!)[Alpha] = -70.0;
        var state = NewState(new[] { power, target });
        state.G["t"] = 3.0;
        state.G["gp"] = new List<object?> { Alpha };

        Diplomacy.AiGuarantees(state);

        Assert.Empty((List<object?>)power["guar"]!);
        Assert.Equal(-75.0, Js.Num(((JsObject)target["rel"]!).Get(Alpha)), 9);
    }

    [Fact]
    public void AiGuaranteesSkipsGreatPowerAtWar()
    {
        var power = Country(Alpha);
        power["ai"] = true;
        ((List<object?>)power["guar"]!).Add(Target);
        ((List<object?>)power["war"]!).Add("w1");
        var target = Country(Target);
        var state = NewState(new[] { power, target });
        state.G["t"] = 3.0;
        state.G["gp"] = new List<object?> { Alpha };

        Diplomacy.AiGuarantees(state);

        Assert.Contains(Target, (List<object?>)power["guar"]!);
    }

    [Fact]
    public void AiGuaranteesMakesANewGuaranteeForAValidTarget()
    {
        var power = Country(Alpha);
        power["ai"] = true;
        power["cap"] = "PCAP";
        var rival = Country(Rival);
        rival["rel"] = new JsObject { [Target] = 0.0 };
        var target = Country(Target);
        target["civ"] = true;
        target["cap"] = "TCAP";
        target["score"] = new JsObject { ["pres"] = 20.0, ["ind"] = 0.0, ["mil"] = 0.0 };
        ((JsObject)target["rel"]!)[Alpha] = 0.0;
        var state = NewState(new[] { power, rival, target });
        state.G["gp"] = new List<object?> { Alpha, Rival };
        state.G["prov"] = new JsObject
        {
            ["PCAP"] = Province("PCAP", Alpha, 0.0, 0.0, 0.0),
            ["TCAP"] = Province("TCAP", Target, 0.0, 0.0, 0.0),
        };

        Diplomacy.AiGuarantees(state);

        Assert.Contains(Target, (List<object?>)power["guar"]!);
        Assert.Equal(15.0, Js.Num(((JsObject)target["rel"]!).Get(Alpha)), 9);
        Assert.Equal("testland guarantees the independence of targetland.",
            Js.Str(((JsObject)((List<object?>)state.G["msgs"]!)[0]!).Get("txt")));
    }
}
