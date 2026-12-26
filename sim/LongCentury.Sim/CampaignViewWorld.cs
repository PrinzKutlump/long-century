#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>Read-only units, provinces and world prices for the live campaign view (PLAY2b).</summary>
internal static class CampaignViewWorld
{
    internal static void PopulateWorld(State state, JsObject view)
    {
        view["units"] = Units(state);
        view["provinces"] = Provinces(state);
        view["world"] = World(state);
    }

    private static List<object?> Units(State state)
    {
        var units = new List<object?>();
        if (state.G.Get("armies") is not List<object?> armies) return units;
        foreach (var item in armies)
        {
            if (item is not JsObject army) continue;
            var troops = army.Get("u") as List<object?> ?? new List<object?>();
            var kinds = new SortedDictionary<string, double>(StringComparer.Ordinal);
            double strength = 0, organisation = 0, conscripts = 0;
            foreach (var unit in troops)
            {
                if (unit is not JsObject u) continue;
                var kind = Js.Str(u.Get("k"));
                kinds[kind] = kinds.GetValueOrDefault(kind) + 1;
                strength += Js.Num(u.Get("str"));
                organisation += Js.Num(u.Get("org"));
                if (Js.Truthy(u.Get("mob"))) conscripts++;
            }
            var kindObject = new JsObject();
            foreach (var (kind, count) in kinds) kindObject[kind] = count;
            units.Add(new JsObject
            {
                ["id"] = Value(army, "id"),
                ["owner"] = Value(army, "o"),
                ["loc"] = Value(army, "loc"),
                ["naval"] = Js.Truthy(army.Get("naval")),
                ["rebel"] = Js.Truthy(army.Get("reb")),
                ["count"] = (double)troops.Count,
                ["kinds"] = kindObject,
                ["strength"] = strength,
                ["organisation"] = organisation,
                ["theatre"] = Js.Truthy(army.Get("th")) ? army.Get("th") : null,
                ["conscripts"] = conscripts,
                ["station"] = Js.Truthy(army.Get("sr")) ? army.Get("sr") : null,
                ["general"] = General(army.Get("gen")),
            });
        }
        return units;
    }

    private static object? General(object? value)
    {
        if (value is not JsObject gen) return null;
        return new JsObject
        {
            ["id"] = Value(gen, "id"),
            ["n"] = Value(gen, "n"),
            ["age"] = Value(gen, "age"),
            ["atk"] = Value(gen, "atk"),
            ["def"] = Value(gen, "def"),
            ["mv"] = Value(gen, "mv"),
        };
    }

    private static List<object?> Provinces(State state)
    {
        var provinces = new List<object?>(state.PList.Count);
        foreach (var p in state.PList)
        {
            var groups = new JsObject();
            if (p.Get("pops") is List<object?> pops)
            {
                foreach (var item in pops)
                {
                    if (item is not JsObject pop) continue;
                    var type = Js.Str(pop.Get("t"));
                    var group = groups.Get(type) as JsObject ?? new JsObject { ["n"] = 0.0, ["inc"] = 0.0, ["cash"] = 0.0 };
                    groups[type] = group;
                    group["n"] = Js.Num(group.Get("n")) + Js.Num(pop.Get("n"));
                    group["inc"] = Js.Num(group.Get("inc")) + Js.Num(pop.Get("inc"));
                    group["cash"] = Js.Num(group.Get("cash")) + Js.Num(pop.Get("cash"));
                }
            }
            provinces.Add(new JsObject
            {
                ["id"] = Value(p, "id"),
                ["name"] = Value(p, "n"),
                ["owner"] = Value(p, "o"),
                ["controller"] = Value(p, "ctl"),
                ["x"] = Value(p, "x"),
                ["y"] = Value(p, "y"),
                ["terrain"] = Value(p, "t"),
                ["sea"] = Js.Truthy(p.Get("sea")),
                ["farm"] = Value(p, "farm"),
                ["mine"] = Value(p, "mine"),
                ["population"] = Value(p, "pop"),
                ["culture"] = Value(p, "c"),
                ["religion"] = Value(p, "mc"),
                ["rail"] = Value(p, "rail"),
                ["fort"] = Value(p, "fort"),
                ["port"] = Value(p, "port"),
                ["cores"] = CampaignViewSheets.Clone(p.Get("core")),
                ["unrest"] = Value(p, "un"),
                ["occupation"] = Value(p, "occ"),
                ["rebels"] = Value(p, "rebels"),
                ["colony"] = Value(p, "col"),
                ["waste"] = Js.Truthy(p.Get("waste")),
                ["factories"] = p.Get("factories") is List<object?> factories ? (double)factories.Count : 0.0,
                ["popGroups"] = groups,
            });
        }
        return provinces;
    }

    private static JsObject World(State state) => new JsObject
    {
        ["price"] = CampaignViewSheets.Clone(state.G.Get("price")),
        ["base"] = BasePrices(),
        ["wars"] = CampaignViewSheets.Clone(state.G.Get("wars")) ?? new List<object?>(),
        ["coalitions"] = CampaignViewSheets.Clone(state.G.Get("coal")) ?? new JsObject(),
    };

    /// <summary>N27 (#2316): each good's 1836 price ("p" of GOODS), so the Markets page can stand the live
    /// price against it. Read-only: the table never changes at run time.</summary>
    private static JsObject BasePrices()
    {
        var @base = new JsObject();
        if (Tables.Get("GOODS") is not JsObject goods) return @base;
        foreach (var (good, row) in goods)
            if (row is JsObject g) @base[good] = Js.Num(g.Get("p"));
        return @base;
    }

    /// <summary>JS property read as a view value: a missing key becomes null, as JSON drops undefined.</summary>
    private static object? Value(JsObject source, string key) => CampaignViewSheets.Clone(source.Get(key));
}
