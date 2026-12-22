#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B540: pin the current behaviour of Theatre helpers in Theatre.cs.</summary>
public sealed class TheatreTests
{
    private static State MakeState(params JsObject[] countries)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = 12.0, ["seed"] = 7.0, ["player"] = null, ["price"] = new JsObject(),
            ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
            ["armies"] = new List<object?>(), ["wars"] = new List<object?>(),
            ["ev"] = new JsObject(), ["gp"] = new List<object?>(), ["c"] = nations, ["prov"] = new JsObject(),
        });
    }

    private static JsObject Province(string id, string? owner, string? ctl, bool waste = false,
        double rail = 0, bool sea = false, double pop = 0, double fort = 0) => new()
    {
        ["id"] = id, ["o"] = owner, ["ctl"] = ctl, ["waste"] = waste, ["rail"] = rail,
        ["sea"] = sea, ["pop"] = pop, ["fort"] = fort,
    };

    private static void Add(State state, params JsObject[] provinces)
    {
        foreach (var province in provinces) state.Prov[Js.Str(province.Get("id"))] = province;
        state.RebuildPList();
    }

    private static JsObject Army(string owner, string region, params JsObject[] units) => new()
    {
        ["o"] = owner, ["naval"] = false, ["reb"] = false, ["th"] = region,
        ["u"] = new List<object?>(units),
    };

    private static JsObject Unit(string kind, bool mob = false) => new()
    {
        ["k"] = kind, ["mob"] = mob,
    };

    [Fact]
    public void RegionOfMapsEveryProvinceAndDefaultsUnknownToUndefined()
    {
        foreach (var region in Tables.List("REGIONS").Cast<JsObject>())
            foreach (var province in (List<object?>)region["p"]!)
                Assert.Equal(Js.Str(region.Get("id")), Theatre.RegionOf(Js.Str(province)));
        Assert.Equal("undefined", Theatre.RegionOf("NO_SUCH_PROVINCE"));
    }

    [Fact]
    public void GetCreatesTheatreAndHonoursMakeFlag()
    {
        var state = MakeState();
        Assert.Null(Theatre.Get(state, "owner-a", "region-a", false));
        var theatres = Assert.IsType<JsObject>(state.G.Get("th"));
        Assert.Equal(0, Assert.IsType<JsObject>(theatres["owner-a"]).Count);
        var made = Theatre.Get(state, "owner-a", "region-a", true);
        Assert.NotNull(made);
        Assert.Equal("hold", Js.Str(made!.Get("st")));
        Assert.Equal("", Js.Str(made.Get("ob")));
        Assert.Equal(1.0, Js.Num(made.Get("it")));
        Assert.Equal(1.0, Js.Num(made.Get("pr")));
        Assert.Equal(12.0, Js.Num(made.Get("t0")));
        Assert.Same(made, Theatre.Get(state, "owner-a", "region-a", false));
    }

    [Fact]
    public void BrigadeCountsTalliesUnitsAndMobileRegiments()
    {
        var state = MakeState();
        var withXf = Army("owner-a", "region-a",
            Unit("inf", mob: true), Unit("art"), Unit("cav", mob: true), Unit("eng"));
        withXf["xf"] = true;
        var noXf = Army("owner-a", "region-a", Unit("art"));
        var naval = Army("owner-a", "region-a", Unit("inf", mob: true));
        naval["naval"] = true;
        var rebel = Army("owner-a", "region-a", Unit("inf", mob: true));
        rebel["reb"] = true;
        var otherRegion = Army("owner-a", "region-b", Unit("inf"));
        var otherTag = Army("other-a", "region-a", Unit("inf"));
        ((List<object?>)state.G["armies"]!).AddRange(
            new object?[] { withXf, noXf, naval, rebel, otherRegion, otherTag });
        var result = Theatre.BrigadeCounts(state, "owner-a", "region-a");
        Assert.Equal("{\"inf\":2,\"cav\":1,\"art\":2,\"con\":2,\"n\":5,\"mv\":4}", Canon.Write(result));
    }

    [Fact]
    public void HubScoresControlledProvincesAndSkipsWasteAndOthers()
    {
        var region = Tables.List("REGIONS").Cast<JsObject>()
            .First(row => ((List<object?>)row["p"]!).Count == 2);
        var regionId = Js.Str(region.Get("id"));
        var ids = ((List<object?>)region["p"]!).Cast<string>().ToList();
        var country = new JsObject { ["tag"] = "owner-a", ["cap"] = ids[0] };
        var state = MakeState(country);
        Add(state, Province(ids[0], "owner-a", "owner-a"), Province(ids[1], "owner-a", "owner-a"));
        Assert.Equal(ids[0], Theatre.Hub(state, "owner-a", regionId));

        state.Prov[ids[1]] = Province(ids[1], "owner-a", "owner-a", rail: 2, sea: true);
        Assert.Equal(ids[1], Theatre.Hub(state, "owner-a", regionId));
        state.Prov[ids[1]] = Province(ids[1], "owner-a", "owner-a", waste: true, rail: 2);
        Assert.Equal(ids[0], Theatre.Hub(state, "owner-a", regionId));
        state.Prov[ids[0]] = Province(ids[0], "owner-a", "owner-a", waste: true);
        state.Prov[ids[1]] = Province(ids[1], "owner-a", "other-a", rail: 2);
        Assert.Null(Theatre.Hub(state, "owner-a", regionId));
        Assert.Null(Theatre.Hub(state, "owner-a", "NO_SUCH_REGION"));
    }

    [Fact]
    public void ListRegionsCollectsControlledProvincesAndAssignedArmies()
    {
        var regions = Tables.List("REGIONS").Cast<JsObject>().Take(2).ToList();
        var r1 = Js.Str(regions[0].Get("id"));
        var r2 = Js.Str(regions[1].Get("id"));
        var p1 = Js.Str(((List<object?>)regions[0]["p"]!)[0]);
        var p2 = Js.Str(((List<object?>)regions[1]["p"]!)[0]);
        var state = MakeState();
        Add(state,
            Province(p1, "owner-a", "owner-a"),
            Province(p2, "owner-a", "owner-a", waste: true),
            Province("NO_REGION", "owner-a", "owner-a"));
        ((List<object?>)state.G["armies"]!).AddRange(new object?[]
        {
            Army("owner-a", r2),
            Army("owner-a", r1),
            Army("owner-a", "NO_SUCH_REGION"),
            Army("other-a", r2),
        });
        var naval = Army("owner-a", r2);
        naval["naval"] = true;
        ((List<object?>)state.G["armies"]!).Add(naval);
        Assert.Equal(new object?[] { r1, null, r2 }, Theatre.ListRegions(state, "owner-a"));
    }

    [Fact]
    public void FoesReadsWarSidesAndDeduplicatesEnemies()
    {
        var tag = "owner-a";
        var country = new JsObject
        {
            ["tag"] = tag, ["war"] = new List<object?> { "w1", "w2", "w3", "missing" },
        };
        var state = MakeState(country);
        ((List<object?>)state.G["wars"]!).AddRange(new object?[]
        {
            new JsObject
            {
                ["id"] = "w1", ["att"] = new List<object?> { tag },
                ["def"] = new List<object?> { "enemy-a", "enemy-b" },
            },
            new JsObject
            {
                ["id"] = "w2", ["att"] = new List<object?> { "enemy-b", "enemy-c" },
                ["def"] = new List<object?> { tag },
            },
            new JsObject
            {
                ["id"] = "w3", ["att"] = new List<object?> { "enemy-d" },
                ["def"] = new List<object?> { "enemy-e" },
            },
        });
        Assert.Equal(new object?[] { "enemy-a", "enemy-b", "enemy-c", "enemy-d" },
            Theatre.Foes(state, tag));
    }

    [Fact]
    public void FrontsReturnsEmptyWithoutEnemiesAndCountsEnemyBorderRegions()
    {
        var tag = "owner-a";
        var empty = MakeState(new JsObject { ["tag"] = tag, ["war"] = new List<object?>() });
        Assert.Empty(Theatre.Fronts(empty, tag, "NO_SUCH_REGION"));

        JsObject? chosenRegion = null;
        string? neighbour = null;
        foreach (var region in Tables.List("REGIONS").Cast<JsObject>())
        {
            var ids = ((List<object?>)region["p"]!).Cast<string>().ToList();
            if (ids.Count != 2) continue;
            foreach (var id in ids)
                if (World.Map.Adj[id].Count > 0)
                {
                    chosenRegion = region;
                    neighbour = World.Map.Adj[id][0];
                    break;
                }
            if (chosenRegion is not null) break;
        }
        Assert.NotNull(chosenRegion);
        var regionId = Js.Str(chosenRegion!.Get("id"));
        var regionIds = ((List<object?>)chosenRegion["p"]!).Cast<string>().ToList();
        var country = new JsObject { ["tag"] = tag, ["war"] = new List<object?> { "w1" } };
        var state = MakeState(country);
        ((List<object?>)state.G["wars"]!).Add(new JsObject
        {
            ["id"] = "w1", ["att"] = new List<object?> { tag }, ["def"] = new List<object?> { "enemy-a" },
        });
        foreach (var id in regionIds.Concat(regionIds.SelectMany(id => World.Map.Adj[id])).Distinct())
            Add(state, Province(id, tag, id == neighbour ? "enemy-a" : tag));
        var expected = regionIds.Count(id => id != neighbour && World.Map.Adj[id].Contains(neighbour!));
        Assert.True(expected > 0);
        var fronts = Assert.IsType<JsObject>(Assert.Single(Theatre.Fronts(state, tag, regionId)));
        Assert.Equal(Theatre.RegionOf(neighbour!), Js.Str(fronts.Get("r")));
        Assert.Equal((double)expected, Js.Num(fronts.Get("n")));
    }
}
