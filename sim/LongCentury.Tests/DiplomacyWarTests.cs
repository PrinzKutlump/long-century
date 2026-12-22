#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-DiplomacyWar (B513): pin the current behaviour of DiplomacyWar.cs.</summary>
public sealed class DiplomacyWarTests
{
    private static JsObject Country(string tag, double tr = 0, double inc = 0, bool alive = true) => new()
    {
        ["tag"] = tag, ["alive"] = alive, ["tr"] = tr, ["stat"] = new JsObject { ["inc"] = inc },
        ["war"] = new List<object?>(),
    };

    private static State MakeState(params JsObject[] countries)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = 10.0, ["seed"] = 7.0, ["player"] = null, ["c"] = nations,
            ["wars"] = new List<object?>(), ["armies"] = new List<object?>(),
            ["prov"] = new JsObject(), ["msgs"] = new List<object?>(),
        });
    }

    private static List<object?> Wars(State state) => (List<object?>)state.G["wars"]!;

    [Fact]
    public void NextWarIdScansWarsWhenCounterIsMissing()
    {
        var state = MakeState();
        foreach (var id in new[] { "w99", "w150", "wabc", "w0" })
            Wars(state).Add(new JsObject { ["id"] = id });

        Assert.Equal("w151", Diplomacy.NextWarId(state));
        Assert.Equal(152.0, Js.Num(state.G["nextWarId"]));
        Assert.Equal("w152", Diplomacy.NextWarId(state));
        Assert.Equal(153.0, Js.Num(state.G["nextWarId"]));
    }

    [Fact]
    public void NextWarIdUsesExplicitCounterAsIs()
    {
        var state = MakeState();
        Wars(state).Add(new JsObject { ["id"] = "w500" });
        state.G["nextWarId"] = 5.0;

        Assert.Equal("w5", Diplomacy.NextWarId(state));
        Assert.Equal(6.0, Js.Num(state.G["nextWarId"]));

        state.G["nextWarId"] = 205.5;
        Assert.Equal("w205.5", Diplomacy.NextWarId(state));
        Assert.Equal(206.5, Js.Num(state.G["nextWarId"]));
    }

    [Fact]
    public void JoinWarAddsNationToSideAndMembershipOnce()
    {
        var state = MakeState(Country("AAA"), Country("BBB"));
        var war = new JsObject
        {
            ["id"] = "w7", ["att"] = new List<object?>(), ["def"] = new List<object?>(),
        };

        Diplomacy.JoinWar(state, war, "AAA", 1);
        Diplomacy.JoinWar(state, war, "AAA", 2);
        Diplomacy.JoinWar(state, war, "BBB", 2);
        Diplomacy.JoinWar(state, war, "BBB", 1);

        Assert.Equal(new[] { "AAA" }, ((List<object?>)war["att"]!).Cast<string>());
        Assert.Equal(new[] { "BBB" }, ((List<object?>)war["def"]!).Cast<string>());
        Assert.Equal(new[] { "w7" }, ((List<object?>)Helpers.C(state, "AAA")!["war"]!).Cast<string>());
        Assert.Equal(new[] { "w7" }, ((List<object?>)Helpers.C(state, "BBB")!["war"]!).Cast<string>());
    }

    [Fact]
    public void JoinWarIgnoresMissingAndDeadNations()
    {
        var state = MakeState(Country("AAA", alive: false), Country("BBB"));
        var war = new JsObject
        {
            ["id"] = "w7", ["att"] = new List<object?>(), ["def"] = new List<object?>(),
        };

        Diplomacy.JoinWar(state, war, "AAA", 1);
        Diplomacy.JoinWar(state, war, "missing", 2);

        Assert.Empty((List<object?>)war["att"]!);
        Assert.Empty((List<object?>)war["def"]!);
        Assert.Empty((List<object?>)Helpers.C(state, "AAA")!["war"]!);
        Assert.Empty((List<object?>)Helpers.C(state, "BBB")!["war"]!);
    }

    [Fact]
    public void PaymentsMonthPaysSubjectAgreementToLivingOverlord()
    {
        var ruler = Country("AAA", tr: 100, inc: 100);
        var subject = Country("BBB", tr: 10);
        subject["overlord"] = "AAA";
        subject["subjectAgreement"] = new JsObject { ["ruler"] = "AAA", ["share"] = .5, ["until"] = 11.0 };
        var expired = Country("CCC", tr: 10);
        expired["overlord"] = "AAA";
        expired["subjectAgreement"] = new JsObject { ["ruler"] = "AAA", ["share"] = .5, ["until"] = 10.0 };
        var wrongRuler = Country("DDD", tr: 10);
        wrongRuler["overlord"] = "CCC";
        wrongRuler["subjectAgreement"] = new JsObject { ["ruler"] = "AAA", ["share"] = .5, ["until"] = 11.0 };
        var state = MakeState(ruler, subject, expired, wrongRuler);

        Diplomacy.PaymentsMonth(state);

        Assert.Equal(50.0, Js.Num(ruler["tr"]));
        Assert.Equal(60.0, Js.Num(subject["tr"]));
        Assert.Equal(10.0, Js.Num(expired["tr"]));
        Assert.Equal(10.0, Js.Num(wrongRuler["tr"]));
    }

    [Fact]
    public void PaymentsMonthPaysOwesAndPrunesInactiveAgreements()
    {
        var payer = Country("AAA", tr: 50, inc: 100);
        payer["owes"] = new List<object?>
        {
            new JsObject { ["to"] = "BBB", ["share"] = .5, ["until"] = 11.0 },
            new JsObject { ["to"] = "CCC", ["share"] = .5, ["until"] = 13.0 },
            new JsObject { ["to"] = "DDD", ["share"] = .2, ["until"] = 20.0 },
            new JsObject { ["to"] = "BBB", ["share"] = .5, ["until"] = 10.0 },
            new JsObject { ["to"] = "MISS", ["share"] = .1, ["until"] = 20.0 },
        };
        var creditorB = Country("BBB", tr: 10);
        var creditorC = Country("CCC", tr: 5);
        var deadD = Country("DDD", alive: false);
        var state = MakeState(payer, creditorB, creditorC, deadD);

        Diplomacy.PaymentsMonth(state);

        Assert.Equal(0.0, Js.Num(payer["tr"]));
        Assert.Equal(60.0, Js.Num(creditorB["tr"]));
        Assert.Equal(5.0, Js.Num(creditorC["tr"]));
        Assert.Equal(0.0, Js.Num(deadD["tr"]));
        var remaining = (List<object?>)payer["owes"]!;
        Assert.Equal(2, remaining.Count);
        Assert.Equal(new[] { "BBB", "CCC" }, remaining.Cast<JsObject>().Select(row => Js.Str(row.Get("to"))));
    }
}
