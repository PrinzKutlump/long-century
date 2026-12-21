#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class DiplomacyDeclarationTests
{
    private static JsObject Country(string tag, bool alive = true) =>
        new()
        {
            ["tag"] = tag, ["n"] = tag, ["alive"] = alive ? 1.0 : 0.0, ["civ"] = 1.0,
            ["war"] = new List<object?>(), ["truce"] = new JsObject(),
            ["rel"] = new JsObject { ["AAA"] = 5.0, ["BBB"] = 5.0 }, ["ally"] = new List<object?>(),
            ["guar"] = new List<object?>(), ["infamy"] = 10.0, ["pres"] = 15.0, ["sphere"] = "",
            ["cul"] = "", ["acc"] = new List<object?>(), ["ai"] = 1.0,
        };

    private static State Build(params string[] extra)
    {
        var countries = new JsObject { ["AAA"] = Country("AAA"), ["BBB"] = Country("BBB") };
        foreach (var tag in extra) countries[tag] = Country(tag);
        var province = new JsObject
        {
            ["id"] = "PAR", ["n"] = "Paris", ["core"] = new List<object?>(), ["pops"] = new List<object?>(),
        };
        return new State(new JsObject
        {
            ["t"] = 10.0, ["seed"] = 7.0, ["player"] = "AAA", ["msgs"] = new List<object?>(),
            ["log"] = new List<object?>(), ["wars"] = new List<object?>(),
            ["c"] = countries, ["prov"] = new JsObject { ["PAR"] = province },
        });
    }

    private static JsObject Goal(string kind, bool managed = true) =>
        new() { ["k"] = kind, ["cong"] = 1.0, ["managed"] = managed ? 1.0 : 0.0 };

    [Fact]
    public void DeclareWarReturnsNullWhenACountryIsMissing()
    {
        var state = Build();
        Assert.Null(Diplomacy.DeclareWar(state, "AAA", "ZZZ", Goal("humble")));
        Assert.Null(Diplomacy.DeclareWar(state, "ZZZ", "BBB", Goal("humble")));
        Assert.Empty((List<object?>)state.G["wars"]!);
    }

    [Fact]
    public void DeclareWarRejectsSharedWarAndFutureTruce()
    {
        var state = Build();
        var a = Helpers.C(state, "AAA")!;
        var b = Helpers.C(state, "BBB")!;
        ((List<object?>)a["war"]!).Add("w1");
        ((List<object?>)b["war"]!).Add("w1");
        Assert.Null(Diplomacy.DeclareWar(state, "AAA", "BBB", Goal("humble")));
        ((List<object?>)a["war"]!).Clear();
        ((List<object?>)b["war"]!).Clear();
        ((JsObject)a["truce"]!)["BBB"] = 11.0;
        Assert.Null(Diplomacy.DeclareWar(state, "AAA", "BBB", Goal("humble")));
        ((JsObject)a["truce"]!)["BBB"] = 10.0;
        Assert.NotNull(Diplomacy.DeclareWar(state, "AAA", "BBB", Goal("humble")));
    }

    [Fact]
    public void DeclareWarRefusesUnknownGoalAndConquestWithoutProvince()
    {
        var state = Build();
        Assert.Null(Diplomacy.DeclareWar(state, "AAA", "BBB", new JsObject { ["k"] = "nonsense" }));
        var json = new JsObject { ["k"] = "conquer" };
        Assert.Null(Diplomacy.DeclareWar(state, "AAA", "BBB", json));
        Assert.Empty((List<object?>)state.G["wars"]!);
        var msgs = (List<object?>)state.G["msgs"]!;
        Assert.Equal(2, msgs.Count);
        Assert.Equal("War declaration refused: invalid war goal or target province.",
            ((JsObject)msgs[0]!)["txt"]);
    }

    [Fact]
    public void DeclareWarNormalizesConquestAndCreatesWar()
    {
        var state = Build();
        var request = new JsObject { ["k"] = "conquest", ["prov"] = "PAR", ["cong"] = 1.0, ["managed"] = 1.0 };
        var war = Diplomacy.DeclareWar(state, "AAA", "BBB", request);
        Assert.NotNull(war);
        Assert.Equal("w100", war!["id"]);
        Assert.Equal("AAA", Assert.Single((List<object?>)war["att"]!));
        Assert.Equal("BBB", Assert.Single((List<object?>)war["def"]!));
        var goal = (JsObject)war["goal"]!;
        Assert.Equal("conquer", goal["k"]);
        Assert.Equal("BBB", goal["tag"]);
        Assert.Equal("PAR", goal["prov"]);
        Assert.Equal(0.0, war["ws"]);
        Assert.Equal(10.0, war["start"]);
        Assert.Equal(101.0, state.G["nextWarId"]);
        Assert.Equal(-80.0, ((JsObject)Helpers.C(state, "AAA")!["rel"]!)["BBB"]);
        Assert.Equal(-82.0, ((JsObject)Helpers.C(state, "BBB")!["rel"]!)["AAA"]);
        Assert.Equal(12.0, Js.Num(Helpers.C(state, "AAA")!.Get("infamy")), 10);
        var msg = (JsObject)((List<object?>)state.G["msgs"]!)[0]!;
        Assert.Equal("AAA declares war on BBB (take a province: Paris).", msg["txt"]);
    }

    [Fact]
    public void DeclareWarHistoricUsesNextWarIdAndAddsNoInfamy()
    {
        var state = Build();
        state.G["nextWarId"] = 42.0;
        var war = Diplomacy.DeclareWar(state, "AAA", "BBB",
            new JsObject { ["k"] = "humble", ["hist"] = 1.0, ["cong"] = 1.0, ["managed"] = 1.0 });
        Assert.NotNull(war);
        Assert.Equal("w42", war!["id"]);
        Assert.Equal(43.0, state.G["nextWarId"]);
        Assert.Equal("BBB", ((JsObject)war["goal"]!)["tag"]);
        Assert.Equal(1.0, ((JsObject)war["goal"]!)["hist"]);
        Assert.Equal(10.0, Js.Num(Helpers.C(state, "AAA")!.Get("infamy")), 10);
        var stringGoal = Diplomacy.DeclareWar(Build(), "AAA", "BBB", "humble");
        Assert.NotNull(stringGoal);
        Assert.Equal("humble", ((JsObject)stringGoal!["goal"]!)["k"]);
    }

    [Fact]
    public void GuarantorsReturnsOnlyLivingGuarantors()
    {
        var state = Build("CCC", "DDD");
        ((List<object?>)Helpers.C(state, "AAA")!["guar"]!).Add("BBB");
        ((List<object?>)Helpers.C(state, "CCC")!["guar"]!).Add("BBB");
        Helpers.C(state, "CCC")!["alive"] = 0.0;
        var result = new List<string>(Diplomacy.Guarantors(state, "BBB"));
        Assert.Equal(["AAA"], result);
    }

    [Fact]
    public void PurgeWarsRemovesWarsWithADeadSideAndCleansMemberships()
    {
        var state = Build("CCC", "DDD");
        var dead = new JsObject
        {
            ["id"] = "w2", ["att"] = new List<object?> { "CCC" }, ["def"] = new List<object?> { "DDD" },
        };
        var live = new JsObject
        {
            ["id"] = "w1", ["att"] = new List<object?> { "AAA" }, ["def"] = new List<object?> { "BBB" },
        };
        var wars = (List<object?>)state.G["wars"]!;
        wars.Add(live);
        wars.Add(dead);
        foreach (var tag in new[] { "AAA", "BBB", "CCC", "DDD" })
            ((List<object?>)Helpers.C(state, tag)!["war"]!).Add(tag is "CCC" or "DDD" ? "w2" : "w1");
        Helpers.C(state, "CCC")!["alive"] = 0.0;
        Diplomacy.PurgeWars(state);
        Assert.Same(live, Assert.Single((List<object?>)state.G["wars"]!));
        Assert.Equal("w1", Assert.Single((List<object?>)Helpers.C(state, "AAA")!["war"]!));
        Assert.Empty((List<object?>)Helpers.C(state, "DDD")!["war"]!);
    }

    [Fact]
    public void PurgeWarsKeepsActiveWarAndDropsDeadMembers()
    {
        var state = Build("CCC");
        var war = new JsObject
        {
            ["id"] = "w1", ["att"] = new List<object?> { "AAA", "CCC" },
            ["def"] = new List<object?> { "BBB" },
        };
        ((List<object?>)state.G["wars"]!).Add(war);
        Helpers.C(state, "CCC")!["alive"] = 0.0;
        Diplomacy.PurgeWars(state);
        Assert.Same(war, Assert.Single((List<object?>)state.G["wars"]!));
        Assert.Equal("AAA", Assert.Single((List<object?>)war["att"]!));
    }
}
