#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class TheatreTransfersTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    private static List<object?> Fixture() =>
        (List<object?>)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "theatre-transfer-fixture.json")))!;

    private static JsObject Entry(int index) => (JsObject)Fixture()[index]!;

    private static State Fresh(int index) => Expand((JsObject)Entry(index)["before"]!);

    private static string TagOf(int index) => Js.Str(((JsObject)Entry(index)["before"]!).Get("player"));

    private static string RegionOf(int index) => Js.Str(Entry(index).Get("region"));

    private static State Expand(JsObject snapshot)
    {
        var active = (JsObject)snapshot["prov"]!;
        var provinces = new JsObject();
        foreach (var id in World.Map.Order)
            provinces[id] = active[id] ?? new JsObject
            {
                ["id"] = id, ["n"] = id, ["waste"] = 1.0, ["t"] = "p", ["rail"] = 0.0,
                ["fort"] = 0.0, ["pop"] = 0.0, ["x"] = 0.0, ["y"] = 0.0,
            };
        var copy = (JsObject)Canon.Parse(Canon.Write(snapshot))!;
        copy["prov"] = Canon.Parse(Canon.Write(provinces));
        return State.FromCore(Canon.Write(copy));
    }

    private static JsObject Province(State state, string id) => (JsObject)state.Prov[id]!;

    private static JsObject SetProv(State state, string id, string name, object? owner, object? ctl, double waste = 0)
    {
        var province = Province(state, id);
        province["n"] = name;
        province["o"] = owner;
        province["ctl"] = ctl;
        province["waste"] = waste;
        return province;
    }

    private static JsObject Request(double inf = 0, double cav = 0, double art = 0) =>
        new() { ["inf"] = inf, ["cav"] = cav, ["art"] = art };

    [Fact]
    public void ObjectivesFallListsControlledNonWasteProvincesInRegionOrder()
    {
        var state = Fresh(0);
        var tag = TagOf(0);
        var region = RegionOf(0);
        SetProv(state, "LON", "London", tag, tag);
        SetProv(state, "MID", "Midlands", tag, tag);
        SetProv(state, "SCO", "Scotland", tag, tag);
        SetProv(state, "IRE", "Ireland", tag, tag, 1.0);

        var actual = Theatre.Objectives(state, tag, region, "fall");
        var expected = new List<object?>
        {
            new List<object?> { "LON", "London" },
            new List<object?> { "MID", "Midlands" },
            new List<object?> { "SCO", "Scotland" },
        };
        Assert.Equal(Canon.Write(expected), Canon.Write(actual));
    }

    [Fact]
    public void ObjectivesWithFoesListsNearbyRegionsThenWarAims()
    {
        var state = Fresh(0);
        var tag = TagOf(0);
        var region = RegionOf(0);
        var enemy = tag + "X";
        var war = new JsObject
        {
            ["id"] = "w1",
            ["att"] = new List<object?> { tag },
            ["def"] = new List<object?> { enemy },
            ["goal"] = new JsObject { ["prov"] = "PAR" },
        };
        ((List<object?>)state.G["wars"]!).Add(war);
        ((List<object?>)Helpers.C(state, tag)!["war"]!).Add("w1");
        state.Nations[enemy] = new JsObject
        {
            ["tag"] = enemy, ["cap"] = "PAR", ["war"] = new List<object?> { "w1" },
        };

        var london = SetProv(state, "LON", "London", tag, tag);
        london["x"] = 10.0; london["y"] = 0.0;
        Province(state, "MID")["waste"] = 1.0;
        SetProv(state, "SCO", "Scotland", tag, enemy);
        SetProv(state, "PAR", "Paris", enemy, enemy);
        SetProv(state, "BDX", "Bordeaux", enemy, enemy);

        var actual = Theatre.Objectives(state, tag, region, "hold");
        var regions = (JsObject)Tables.Get("REGION");
        var regionName = Js.Str(((JsObject)regions[region]!).Get("n"));
        var franceName = Js.Str(((JsObject)regions["fran"]!).Get("n"));
        var expected = new List<object?>
        {
            new List<object?> { region, $"{regionName} (1 province)" },
            new List<object?> { "fran", $"{franceName} (2 provinces)" },
            new List<object?> { "PAR", "War aim: Paris" },
        };
        Assert.Equal(Canon.Write(expected), Canon.Write(actual));
    }

    [Fact]
    public void TransferRejectsSameLocationAndMissingBrigades()
    {
        var state = Fresh(0);
        var tag = TagOf(0);
        var region = RegionOf(0);

        var same = Theatre.Transfer(state, tag, region, region, Request(inf: 1));
        Assert.Equal(0.0, Js.Num(same.Get("ok")));
        Assert.Equal("They are already there.", Js.Str(same.Get("txt")));

        var none = Theatre.Transfer(state, tag, region, region, Request(art: 1), false, "LON");
        Assert.Equal(0.0, Js.Num(none.Get("ok")));
        Assert.Equal("There are no brigades of that kind free to move.", Js.Str(none.Get("txt")));
    }

    [Fact]
    public void TransferWithoutOwnGroundOrLandingCoastReportsRegionName()
    {
        var state = Fresh(0);
        var tag = TagOf(0);
        var region = RegionOf(0);
        var result = Theatre.Transfer(state, tag, region, "fran", Request(inf: 1));
        var franceName = Js.Str(((JsObject)((JsObject)Tables.Get("REGION"))["fran"]!).Get("n"));
        Assert.Equal(0.0, Js.Num(result.Get("ok")));
        Assert.Equal($"We hold no ground in {franceName} and have no enemy or unclaimed coast to land on.",
            Js.Str(result.Get("txt")));
    }

    [Fact]
    public void TransferDryRunReportsReachableBrigadesAndPinsUidIncrement()
    {
        var state = Fresh(0);
        var tag = TagOf(0);
        var region = RegionOf(0);
        var before = state.FullText();

        var whole = Theatre.Transfer(state, tag, region, "res", Request(inf: 2, cav: 1), true);
        Assert.Equal(1.0, Js.Num(whole.Get("ok")));
        Assert.Equal(3.0, Js.Num(whole.Get("n")));
        Assert.Equal("", Js.Str(whole.Get("txt")));
        Assert.True(Js.Num(whole.Get("eta")) > 0.0);
        Assert.Equal(before, state.FullText());

        var partial = Theatre.Transfer(state, tag, region, "res", Request(inf: 5), true);
        Assert.Equal(1.0, Js.Num(partial.Get("ok")));
        Assert.Equal(2.0, Js.Num(partial.Get("n")));
        Assert.Equal(3.0, state.Uid);
    }

    [Fact]
    public void TransferPartialSelectionCreatesDetachmentAndMovesIt()
    {
        var state = Fresh(1);
        var tag = TagOf(1);
        var region = RegionOf(1);
        var result = Theatre.Transfer(state, tag, region, "res", Request(inf: 1));
        Assert.Equal(1.0, Js.Num(result.Get("ok")));
        Assert.Equal(1.0, Js.Num(result.Get("n")));
        Assert.Equal("", Js.Str(result.Get("txt")));

        var armies = (List<object?>)state.G["armies"]!;
        Assert.Equal(2, armies.Count);
        var source = (JsObject)armies[0]!;
        var moved = (JsObject)armies[1]!;
        Assert.Equal(2, ((List<object?>)source["u"]!).Count);
        Assert.Equal(region, Js.Str(source.Get("th")));
        Assert.Single((List<object?>)moved["u"]!);
        Assert.Equal("MID", Js.Str(moved.Get("loc")));
        Assert.Equal("res", Js.Str(moved.Get("th")));
        Assert.Equal("LON", Js.Str(moved.Get("dest")));
        Assert.Equal(Canon.Write(new List<object?> { "LON" }), Canon.Write(moved.Get("path")));
        var xf = (JsObject)moved["xf"]!;
        Assert.Equal("LON", Js.Str(xf.Get("to")));
        Assert.Equal(12.0, Js.Num(xf.Get("t")));
        Assert.Equal(5.0, state.Uid);
    }

    [Fact]
    public void TransferWholeArmyReusesSourceArmy()
    {
        var state = Fresh(1);
        var tag = TagOf(1);
        var region = RegionOf(1);
        var result = Theatre.Transfer(state, tag, region, "res", Request(inf: 2, cav: 1));
        Assert.Equal(1.0, Js.Num(result.Get("ok")));
        Assert.Equal(3.0, Js.Num(result.Get("n")));
        var armies = (List<object?>)state.G["armies"]!;
        Assert.Single(armies);
        var army = (JsObject)armies[0]!;
        Assert.Equal(3, ((List<object?>)army["u"]!).Count);
        Assert.Equal("res", Js.Str(army.Get("th")));
        Assert.Equal("LON", Js.Str(army.Get("dest")));
        Assert.Equal(4.0, state.Uid);
    }

    private static void AssertDispatchBlocked(int entry, string tag, Action<JsObject, JsObject, JsObject> change)
    {
        var state = Fresh(entry);
        var country = Helpers.C(state, tag)!;
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        var recruit = new JsObject { ["k"] = "inf", ["str"] = 0.6, ["org"] = 0.5 };
        var definition = new JsObject { ["land"] = 1.0 };
        change(country, army, definition);
        var before = state.FullText();
        Theatre.DispatchRecruit(state, country, army, recruit, definition);
        Assert.Equal(before, state.FullText());
    }

    [Fact]
    public void DispatchRecruitSkipsWhenGuardsBlockIt()
    {
        var tag = TagOf(2);
        AssertDispatchBlocked(2, tag, (country, _, _) => country["ai"] = true);
        AssertDispatchBlocked(2, tag, (_, _, definition) => definition["land"] = 0.0);
        AssertDispatchBlocked(2, tag, (_, army, _) => army["naval"] = true);
        AssertDispatchBlocked(2, tag, (country, _, _) => country["rdest"] = "");
        AssertDispatchBlocked(2, tag, (country, _, _) => country["rdest"] = "no_such");
        AssertDispatchBlocked(2, tag, (country, _, _) => country["rdest"] = "fran");
    }

    [Fact]
    public void DispatchRecruitMovesRecruitToNewDetachment()
    {
        var state = Fresh(2);
        var tag = TagOf(2);
        var country = Helpers.C(state, tag)!;
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        var recruit = new JsObject { ["k"] = "inf", ["str"] = 0.6, ["org"] = 0.5 };
        var definition = new JsObject { ["land"] = 1.0 };
        ((List<object?>)army["u"]!).Add(recruit);

        Theatre.DispatchRecruit(state, country, army, recruit, definition);

        var sourceUnits = (List<object?>)army["u"]!;
        Assert.Equal(3, sourceUnits.Count);
        Assert.DoesNotContain(recruit, sourceUnits);
        var armies = (List<object?>)state.G["armies"]!;
        Assert.Equal(2, armies.Count);
        var detachment = (JsObject)armies[1]!;
        var detachmentUnits = (List<object?>)detachment["u"]!;
        Assert.Single(detachmentUnits);
        Assert.Same(recruit, detachmentUnits[0]);
        Assert.Equal("MID", Js.Str(detachment.Get("loc")));
        Assert.Equal("res", Js.Str(detachment.Get("th")));
        Assert.Equal("LON", Js.Str(detachment.Get("dest")));
        Assert.Equal(Canon.Write(new List<object?> { "LON" }), Canon.Write(detachment.Get("path")));
        var xf = (JsObject)detachment["xf"]!;
        Assert.Equal("LON", Js.Str(xf.Get("to")));
        Assert.Equal(12.0, Js.Num(xf.Get("t")));
        Assert.Equal(7.0, state.Uid);
    }

    [Fact]
    public void DispatchRecruitAtDestinationKeepsDetachmentWithoutMoveOrder()
    {
        var state = Fresh(2);
        var tag = TagOf(2);
        var country = Helpers.C(state, tag)!;
        var army = (JsObject)((List<object?>)state.G["armies"]!)[0]!;
        army["loc"] = "LON";
        var recruit = new JsObject { ["k"] = "inf", ["str"] = 0.6, ["org"] = 0.5 };
        var definition = new JsObject { ["land"] = 1.0 };
        ((List<object?>)army["u"]!).Add(recruit);

        Theatre.DispatchRecruit(state, country, army, recruit, definition);

        Assert.Equal(3, ((List<object?>)army["u"]!).Count);
        var armies = (List<object?>)state.G["armies"]!;
        Assert.Equal(2, armies.Count);
        var detachment = (JsObject)armies[1]!;
        Assert.Single((List<object?>)detachment["u"]!);
        Assert.Equal("LON", Js.Str(detachment.Get("loc")));
        Assert.Equal("res", Js.Str(detachment.Get("th")));
        Assert.Null(detachment["dest"]);
        Assert.False(detachment.ContainsKey("xf"));
    }
}
