#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-TheatreEvaluation (B513): pins Theatre.Evaluate, Advice and ApplyAiStances.</summary>
public sealed class TheatreEvaluationTests
{
    private static JsObject Place(string id, string owner, string ctl, double pop = 0) => new()
    {
        ["id"] = id, ["n"] = id, ["o"] = owner, ["ctl"] = ctl, ["t"] = "p", ["rail"] = 0.0,
        ["fort"] = 0.0, ["sea"] = 0.0, ["pop"] = pop, ["x"] = 0.0, ["y"] = 0.0,
    };

    private static JsObject PeaceProvinces()
    {
        var provinces = new JsObject();
        foreach (var id in World.Map.Order)
            provinces[id] = new JsObject
            {
                ["id"] = id, ["waste"] = 1.0, ["t"] = "p", ["rail"] = 0.0, ["fort"] = 0.0,
                ["pop"] = 0.0, ["x"] = 0.0, ["y"] = 0.0,
            };
        provinces["MID"] = Place("MID", "HOM", "HOM", 100);
        provinces["LON"] = Place("LON", "FOE", "FOE", 100);
        return provinces;
    }

    private static JsObject Army(string id, string owner, string loc, int infantry, string? th = null, JsObject? reb = null)
    {
        var units = new List<object?>();
        for (var i = 0; i < infantry; i++) units.Add(new JsObject { ["k"] = "inf", ["str"] = 1.0, ["org"] = 1.0 });
        var army = new JsObject
        {
            ["id"] = id, ["o"] = owner, ["loc"] = loc, ["u"] = units, ["naval"] = false,
            ["dest"] = null, ["path"] = new List<object?>(), ["eta"] = 0.0, ["siege"] = 0.0, ["gen"] = null,
        };
        if (th != null) army["th"] = th;
        if (reb != null) army["reb"] = reb;
        return army;
    }

    private static JsObject Country(string tag, string cap, bool atWar) => new()
    {
        ["tag"] = tag, ["cap"] = cap, ["war"] = atWar ? new List<object?> { 1.0 } : new List<object?>(),
        ["ally"] = new List<object?>(), ["tech"] = new JsObject(), ["ai"] = 1.0,
    };

    private static State Build(bool atWar, double t = 12, bool rebel = false, bool withEnemyArmy = true)
    {
        var armies = new List<object?> { Army("a1", "HOM", "MID", 5, "brit") };
        if (atWar && withEnemyArmy) armies.Add(Army("a2", "FOE", "LON", 1));
        if (rebel) armies.Add(Army("a2", "FOE", "LON", 1, null, new JsObject { ["vs"] = "HOM" }));
        var wars = atWar
            ? new List<object?> { new JsObject { ["id"] = 1.0, ["att"] = new List<object?> { "HOM" },
                ["def"] = new List<object?> { "FOE" }, ["goal"] = new JsObject { ["prov"] = "LON" } } }
            : new List<object?>();
        var g = new JsObject
        {
            ["t"] = t, ["seed"] = 7.0, ["player"] = "HOM",
            ["c"] = new JsObject { ["HOM"] = Country("HOM", "MID", atWar), ["FOE"] = Country("FOE", "LON", atWar) },
            ["armies"] = armies, ["wars"] = wars, ["msgs"] = new List<object?>(), ["prov"] = PeaceProvinces(),
            ["nextArmyId"] = 3.0,
        };
        if (atWar)
            g["th"] = new JsObject
            {
                ["HOM"] = new JsObject
                {
                    ["brit"] = new JsObject
                        { ["st"] = "attack", ["ob"] = "LON", ["it"] = 1.0, ["pr"] = 2.0, ["t0"] = 12.0 },
                },
            };
        return new State(g);
    }

    private static JsObject Option(JsObject evaluation, string key) => (JsObject)evaluation[key]!;

    [Fact]
    public void EvaluateAtPeaceReturnsEmptyOptions()
    {
        var evaluation = Theatre.Evaluate(Build(false), "HOM", "brit");
        Assert.Empty((List<object?>)evaluation["att"]!);
        Assert.Empty((List<object?>)evaluation["Ds"]!);
        Assert.Empty(((JsObject)evaluation["Vh"]!).Keys);
        Assert.Equal(0.0, Js.Num(evaluation.Get("totH")));
        Assert.Null(evaluation["best"]);
        var hold = Option(evaluation, "hold");
        Assert.Equal(0.0, Js.Num(hold.Get("ev")));
        Assert.Equal(0.0, Js.Num(hold.Get("lo")));
        Assert.Equal(0.0, Js.Num(hold.Get("lt")));
        Assert.Equal(1.0, Js.Num(hold.Get("odds")));
        Assert.Equal("dig", Js.Str(Option(evaluation, "dig").Get("st")));
        Assert.Equal("fall", Js.Str(Option(evaluation, "fall").Get("st")));
        Assert.Equal(0.0, Js.Num(Option(evaluation, "fall").Get("ev")));
    }

    [Fact]
    public void EvaluateAtWarPinsAttackFields()
    {
        var evaluation = Theatre.Evaluate(Build(true), "HOM", "brit");
        var attack = Assert.Single((List<object?>)evaluation["att"]!);
        var option = (JsObject)attack!;
        Assert.Equal("brit", Js.Str(option.Get("E")));
        Assert.Equal("att", Js.Str(option.Get("mode")));
        Assert.Equal(0.97, Js.Num(option.Get("odds")));
        Assert.Equal(3.3130572171527417, Js.Num(option.Get("ratio")));
        Assert.Equal(0.12057196104996569, Js.Num(option.Get("lo")));
        Assert.Equal(0.3004729822991209, Js.Num(option.Get("lt")));
        Assert.Equal(0.0, Js.Num(option.Get("terr")));
        Assert.Equal(0.2, Js.Num(option.Get("fog")));
        Assert.Equal(5.0, Js.Num(option.Get("ours")));
        Assert.Equal(1.117911180201918, Js.Num(option.Get("theirs")));
        Assert.True(Js.Truthy(option.Get("seen")));
        Assert.Equal(43.1, Js.Num(option.Get("Va")));
        Assert.Equal(41.09052906019919, Js.Num(option.Get("ev")));
        Assert.Equal("attack", Js.Str(Option(evaluation, "best").Get("st")));
        Assert.Equal("brit", Js.Str(Option(evaluation, "best").Get("ob")));
    }

    [Fact]
    public void EvaluateAtWarPinsHoldDigAndFall()
    {
        var evaluation = Theatre.Evaluate(Build(true), "HOM", "brit");
        var hold = Option(evaluation, "hold");
        Assert.Equal(-0.4474993514858213, Js.Num(hold.Get("ev")));
        Assert.Equal(0.10248616689247084, Js.Num(hold.Get("lo")));
        Assert.Equal(0.3004729822991209, Js.Num(hold.Get("lt")));
        Assert.Equal(0.9700000000000001, Js.Num(hold.Get("odds")));
        var dig = Option(evaluation, "dig");
        Assert.Equal(-0.4474993514858213, Js.Num(dig.Get("ev")));
        Assert.Equal("dig", Js.Str(dig.Get("st")));
        Assert.Equal("", Js.Str(dig.Get("ob")));
        var fall = Option(evaluation, "fall");
        Assert.Equal(-9.886752442364418, Js.Num(fall.Get("ev")));
        Assert.Equal(0.04099446675698834, Js.Num(fall.Get("lo")));
        Assert.Equal(0.15023649114956045, Js.Num(fall.Get("lt")));
        Assert.Equal(0.0, Js.Num(fall.Get("odds")));
        Assert.Equal("fall", Js.Str(fall.Get("st")));
        Assert.Equal("", Js.Str(fall.Get("ob")));
        Assert.Equal(new object?[] { "brit" }, (List<object?>)evaluation["Ds"]!);
        Assert.Equal(18.1, Js.Num(((JsObject)evaluation["Vh"]!).Get("brit")));
        Assert.Equal(18.1, Js.Num(evaluation.Get("totH")));
    }

    [Fact]
    public void AdviceFormatsAttackDigAndFallRows()
    {
        var advice = Theatre.Advice(Build(true), "HOM", "brit")!;
        Assert.Equal("attack", Js.Str(Option(advice, "best").Get("st")));
        Assert.Equal(0.2, Js.Num(advice.Get("fog")));
        var rows = (List<object?>)advice["rows"]!;
        Assert.Equal(3, rows.Count);
        var attack = (JsObject)rows[0]!;
        Assert.Equal("attack", Js.Str(attack.Get("st")));
        Assert.Equal("brit", Js.Str(attack.Get("ob")));
        Assert.Equal(
            "Attack in the British Isles: odds of taking ground 97%, expected losses 0.1 brigades over three months (theirs 0.3)",
            Js.Str(attack.Get("txt")));
        var dig = (JsObject)rows[1]!;
        Assert.Equal("dig", Js.Str(dig.Get("st")));
        Assert.Equal(
            "Dig in: odds of holding 97%, expected losses 0.1 brigades over three months (theirs 0.3)",
            Js.Str(dig.Get("txt")));
        var fall = (JsObject)rows[2]!;
        Assert.Equal("fall", Js.Str(fall.Get("st")));
        Assert.Null(fall["odds"]);
        Assert.Equal("Fall back: gives up ground, but losses fall to about 0 brigades", Js.Str(fall.Get("txt")));
        Assert.NotNull(advice["E"]);
    }

    [Fact]
    public void AdviceIsNullAtPeace()
    {
        Assert.Null(Theatre.Advice(Build(false), "HOM", "brit"));
    }

    [Fact]
    public void ApplyAiStancesAtPeaceSetsHold()
    {
        var state = Build(false);
        Theatre.ApplyAiStances(state, Helpers.C(state, "HOM")!);
        var order = Theatre.Get(state, "HOM", "brit", false)!;
        Assert.Equal("hold", Js.Str(order.Get("st")));
        Assert.Equal("", Js.Str(order.Get("ob")));
        Assert.Equal(1.0, Js.Num(order.Get("it")));
        Assert.Equal(1.0, Js.Num(order.Get("pr")));
    }

    [Fact]
    public void ApplyAiStancesAtPeaceWithRebelSetsGarr()
    {
        var state = Build(false, rebel: true);
        Theatre.ApplyAiStances(state, Helpers.C(state, "HOM")!);
        var order = Theatre.Get(state, "HOM", "brit", false)!;
        Assert.Equal("garr", Js.Str(order.Get("st")));
        Assert.Equal("", Js.Str(order.Get("ob")));
        Assert.Equal(1.0, Js.Num(order.Get("it")));
    }

    [Fact]
    public void ApplyAiStancesAtWarWritesBestOrder()
    {
        var state = Build(true);
        Theatre.ApplyAiStances(state, Helpers.C(state, "HOM")!);
        var order = Theatre.Get(state, "HOM", "brit", false)!;
        Assert.Equal("attack", Js.Str(order.Get("st")));
        Assert.Equal("brit", Js.Str(order.Get("ob")));
        Assert.Equal(1.0, Js.Num(order.Get("it")));
        Assert.Equal(2.0, Js.Num(order.Get("pr")));
    }
}
