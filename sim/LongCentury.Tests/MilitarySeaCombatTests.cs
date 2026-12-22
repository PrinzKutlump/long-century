#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-MilitarySeaCombat (B513): pin the current behaviour of MilitarySeaCombat.cs.</summary>
public sealed class MilitarySeaCombatTests
{
    private static JsObject Fleet(string tag, string loc, params (string Kind, double Str, double Org)[] units) => new()
    {
        ["o"] = tag,
        ["loc"] = loc,
        ["u"] = units.Select(unit => (object?)new JsObject
        {
            ["k"] = unit.Kind, ["str"] = unit.Str, ["org"] = unit.Org,
        }).ToList(),
        ["naval"] = 1.0,
        ["path"] = new List<object?>(),
        ["hold"] = 0.0,
        ["eta"] = 2.0,
    };

    private static JsObject Province(string id, string owner, double port, bool waste = false) => new()
    {
        ["id"] = id, ["n"] = id, ["o"] = owner, ["ctl"] = owner, ["port"] = port, ["sea"] = 1.0,
        ["pop"] = 100.0, ["t"] = "p",
        ["pops"] = new List<object?> { new JsObject { ["t"] = "SOL", ["n"] = 100.0 } },
        ["waste"] = waste,
    };

    private static JsObject Nation(string name) => new()
    {
        ["n"] = name, ["ally"] = new List<object?>(), ["war"] = new List<object?> { 1.0 },
        ["tech"] = new JsObject(), ["we"] = 0.0, ["stat"] = new JsObject { ["pop"] = 100.0 },
    };

    private static State MakeState(JsObject[] armies, JsObject[] provinces)
    {
        var active = new JsObject();
        foreach (var province in provinces) active[Js.Str(province.Get("id"))] = province;
        var prov = new JsObject();
        foreach (var id in World.Map.Order)
            prov[id] = active[id] ?? new JsObject { ["waste"] = true };
        foreach (var province in provinces)
        {
            var id = Js.Str(province.Get("id"));
            if (!prov.ContainsKey(id)) prov[id] = province;
        }
        return new State(new JsObject
        {
            ["t"] = 17.0, ["seed"] = 7.0, ["player"] = "HOM",
            ["armies"] = new List<object?>(armies), ["prov"] = prov,
            ["c"] = new JsObject { ["HOM"] = Nation("Home"), ["FOE"] = Nation("Enemy") },
            ["wars"] = new List<object?>
            {
                new JsObject
                {
                    ["id"] = 1.0, ["att"] = new List<object?> { "HOM" },
                    ["def"] = new List<object?> { "FOE" }, ["ws"] = 0.0,
                },
            },
            ["msgs"] = new List<object?>(),
        });
    }

    private static JsObject Battle(State state) => (JsObject)((List<object?>)state.G["battles"]!)[0]!;
    private static JsObject Unit(JsObject army, int index = 0) => (JsObject)((List<object?>)army["u"]!)[index]!;

    [Fact]
    public void BattleTickRetreatsLosingFleetToOwnPort()
    {
        var winner = Fleet("HOM", "LON", ("frig", 1.0, 1.0), ("clip", 1.0, 1.0));
        var loser = Fleet("FOE", "LON", ("frig", 0.7, 0.3));
        var state = MakeState([winner, loser], [Province("LON", "HOM", 1.0), Province("PAR", "FOE", 3.0)]);

        Military.BattleTick(state);

        Assert.Equal("PAR", loser["loc"]);
        Assert.Equal(1.0, Js.Num(loser["_lost"]));
        Assert.Equal(1.0, Js.Num(loser["_fought"]));
        Assert.Empty((List<object?>)loser["path"]!);
        Assert.Equal(0.6802630722694387, Js.Num(Unit(loser)["str"]), 12);
        Assert.Equal(0.24258348296563997, Js.Num(Unit(loser)["org"]), 12);
        Assert.Equal("LON", winner["loc"]);
        Assert.Equal(0.9949083256057598, Js.Num(Unit(winner)["str"]), 12);
        var battle = Battle(state);
        Assert.Equal("LON", battle["p"]);
        Assert.Equal("Naval battle of LON", battle["n"]);
        Assert.Equal("HOM", battle["w"]);
        Assert.Equal("FOE", battle["l"]);
        Assert.Equal(1.0, Js.Num(battle["m"]));
    }

    [Fact]
    public void BattleTickBlockedRetreatKeepsFleetAndDropsStrength()
    {
        var winner = Fleet("HOM", "LON", ("frig", 1.0, 1.0));
        var loser = Fleet("FOE", "LON", ("frig", 0.7, 0.3));
        var state = MakeState([winner, loser],
            [Province("LON", "HOM", 1.0), Province("PAR", "FOE", 3.0, waste: true)]);

        Military.BattleTick(state);

        Assert.Equal("LON", loser["loc"]);
        Assert.Equal(1.0, Js.Num(loser["_lost"]));
        Assert.Equal(0.20412628523678536, Js.Num(Unit(loser)["str"]), 12);
        Assert.Equal(0.243042765932464, Js.Num(Unit(loser)["org"]), 12);
        Assert.Equal(0.9903247105216292, Js.Num(Unit(winner)["str"]), 12);
        Assert.Equal(0.9718537033356485, Js.Num(Unit(winner)["org"]), 12);
        Assert.Equal("FOE", Battle(state)["l"]);
    }

    [Fact]
    public void MoveArmiesStationaryPatrolInterceptsAndCancelsMove()
    {
        var mover = Fleet("HOM", "LON", ("frig", 0.3, 0.2));
        mover["path"] = new List<object?> { "PAR" };
        var patrol = Fleet("FOE", "PAR", ("frig", 1.0, 1.0));
        patrol["ms"] = "patrol";
        var state = MakeState([mover, patrol], [Province("LON", "HOM", 1.0), Province("PAR", "FOE", 3.0)]);

        Military.MoveArmies(state);

        Assert.Equal("LON", mover["loc"]);
        Assert.Empty((List<object?>)mover["path"]!);
        Assert.Null(mover.Get("_ic"));
        Assert.Equal(0.0, Js.Num(mover["_lost"]));
        Assert.Equal(1.0, Js.Num(mover["_fought"]));
        Assert.Equal(0.28914697142206297, Js.Num(Unit(mover)["str"]), 12);
        Assert.Equal(0.16842755322781955, Js.Num(Unit(mover)["org"]), 12);
        Assert.Equal("patrol", patrol["ms"]);
        Assert.Empty((List<object?>)patrol["path"]!);
        Assert.Equal(0.9996741485714286, Js.Num(Unit(patrol)["str"]), 12);
        var battle = Battle(state);
        Assert.Equal("PAR", battle["p"]);
        Assert.Equal("FOE", battle["w"]);
        Assert.Equal("HOM", battle["l"]);
    }

    [Fact]
    public void MoveArmiesOppositeLanesInterceptEachOther()
    {
        var hom = Fleet("HOM", "LON", ("frig", 1.0, 1.0));
        hom["path"] = new List<object?> { "PAR" };
        var foe = Fleet("FOE", "PAR", ("frig", 1.0, 1.0));
        foe["path"] = new List<object?> { "LON" };
        var state = MakeState([hom, foe], [Province("LON", "HOM", 1.0), Province("PAR", "FOE", 3.0)]);

        Military.MoveArmies(state);

        Assert.Equal("PAR", hom["loc"]);
        Assert.Empty((List<object?>)hom["path"]!);
        Assert.Equal(0.0, Js.Num(hom["_lost"]));
        Assert.Equal(0.9597724340792102, Js.Num(Unit(hom)["str"]), 12);
        Assert.Equal(0.8829743536849752, Js.Num(Unit(hom)["org"]), 12);
        Assert.Equal("PAR", foe["loc"]);
        Assert.Equal(new object?[] { "LON" }, (List<object?>)foe["path"]!);
        Assert.Equal(0.9773740753427432, Js.Num(Unit(foe)["str"]), 12);
        Assert.Equal(0.9341791282697989, Js.Num(Unit(foe)["org"]), 12);
        Assert.Equal("LON", Battle(state)["p"]);
        Assert.Equal("FOE", Battle(state)["w"]);
    }

    [Fact]
    public void MoveArmiesDoesNotInterceptANonHostilePatrol()
    {
        var mover = Fleet("HOM", "LON", ("frig", 0.3, 0.2));
        mover["path"] = new List<object?> { "PAR" };
        var patrol = Fleet("HOM", "PAR", ("frig", 1.0, 1.0));
        patrol["ms"] = "patrol";
        var state = MakeState([mover, patrol], [Province("LON", "HOM", 1.0), Province("PAR", "HOM", 3.0)]);

        Military.MoveArmies(state);

        Assert.Equal("LON", mover["loc"]);
        Assert.Equal(new object?[] { "PAR" }, (List<object?>)mover["path"]!);
        Assert.Equal(1.0, Js.Num(mover["eta"]));
        Assert.Equal(0.3, Js.Num(Unit(mover)["str"]), 12);
        Assert.Equal(0.2, Js.Num(Unit(mover)["org"]), 12);
        Assert.False(state.G.ContainsKey("battles"));
    }

    [Fact]
    public void CancelInterceptedMoveClearsPathDestinationAndLane()
    {
        var fleet = Fleet("HOM", "LON", ("frig", 1.0, 1.0));
        fleet["path"] = new List<object?> { "PAR" };
        fleet["dest"] = "PAR";
        fleet["_ic"] = "LON>PAR";
        var method = typeof(Military).GetMethod("CancelInterceptedMove", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        method!.Invoke(null, [fleet]);

        Assert.Empty((List<object?>)fleet["path"]!);
        Assert.Null(fleet.Get("dest"));
        Assert.Null(fleet.Get("_ic"));
    }
}
