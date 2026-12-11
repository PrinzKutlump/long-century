#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Theatre
{
    private static readonly Lazy<Dictionary<string, string>> ProvinceRegions = new(() =>
    {
        var regions = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var region in Tables.List("REGIONS").Cast<JsObject>())
            foreach (var province in ((List<object?>)region["p"]!).Cast<string>())
                regions[province] = Js.Str(region.Get("id"));
        return regions;
    });

    internal static string RegionOf(string province) => ProvinceRegions.Value.GetValueOrDefault(province, "undefined");
    private static JsObject? FindRegion(object? id) => ((JsObject)Tables.Get("REGION"))[Js.Str(id)] as JsObject;
    private static IEnumerable<string> RegionProvinces(string id) => ((List<object?>)FindRegion(id)!["p"]!).Cast<string>();

    public static JsObject? Get(State state, string tag, string region, bool make)
    {
        var theatres = state.G["th"] as JsObject ?? new JsObject();
        state.G["th"] = theatres;
        var theatresForCountry = theatres[tag] as JsObject ?? new JsObject();
        theatres[tag] = theatresForCountry;
        var current = theatresForCountry[region] as JsObject;
        if (current is null && make)
        {
            current = new JsObject { ["st"] = "hold", ["ob"] = "", ["it"] = 1.0, ["pr"] = 1.0, ["t0"] = state.G.Get("t") };
            theatresForCountry[region] = current;
        }
        return current;
    }

    private static IEnumerable<JsObject> LandArmies(State state, string tag) =>
        ((List<object?>)state.G["armies"]!).Cast<JsObject>().Where(a =>
            Js.StrictEquals(a.Get("o"), tag) && !Js.Truthy(a.Get("naval")) && !Js.Truthy(a.Get("reb")));

    private static IEnumerable<JsObject> AssignedArmies(State state, string tag, string region) =>
        LandArmies(state, tag).Where(army => Js.StrictEquals(army.Get("th"), region));

    private static string BrigadeKind(JsObject unit)
    {
        var kind = Js.Str(unit.Get("k"));
        var definition = (JsObject)((JsObject)Tables.Get("UNITS"))[kind]!;
        return kind == "cav" ? "cav" : Js.StrictEquals(definition.Get("sup2"), 1.0) ? "art" : "inf";
    }

    public static JsObject BrigadeCounts(State state, string tag, string region)
    {
        var result = new JsObject { ["inf"] = 0.0, ["cav"] = 0.0, ["art"] = 0.0, ["con"] = 0.0, ["n"] = 0.0, ["mv"] = 0.0 };
        foreach (var army in AssignedArmies(state, tag, region))
        foreach (var unit in ((List<object?>)army["u"]!).Cast<JsObject>())
        {
            var group = BrigadeKind(unit);
            result[group] = Js.Num(result[group]) + 1;
            if (Js.Truthy(unit.Get("mob"))) result["con"] = Js.Num(result["con"]) + 1;
            result["n"] = Js.Num(result["n"]) + 1;
            if (Js.Truthy(army.Get("xf"))) result["mv"] = Js.Num(result["mv"]) + 1;
        }
        return result;
    }

    public static string? Hub(State state, string tag, string region)
    {
        if (FindRegion(region) is null) return null;
        var country = Helpers.C(state, tag)!;
        var bestScore = -1.0;
        string? best = null;
        foreach (var id in RegionProvinces(region))
        {
            var province = Helpers.P(state, id)!;
            if (!Js.StrictEquals(province.Get("ctl"), tag) || Js.Truthy(province.Get("waste"))) continue;
            var score = Js.Num(province.Get("rail")) * 3 + (Js.Truthy(province.Get("sea")) ? 1.5 : 0) +
                Js.Num(province.Get("pop")) / 3000 + Js.Num(province.Get("fort")) + (Js.StrictEquals(id, country.Get("cap")) ? 4 : 0);
            if (!(score > bestScore)) continue;
            best = id;
            bestScore = score;
        }
        return best;
    }

    public static List<object?> ListRegions(State state, string tag) =>
        state.PList.Where(p => Js.StrictEquals(p.Get("ctl"), tag) && !Js.Truthy(p.Get("waste")))
            .Select(p => ProvinceRegions.Value.TryGetValue(Js.Str(p.Get("id")), out var region) ? (object?)region : null)
            .Concat(LandArmies(state, tag).Where(a => FindRegion(a.Get("th")) is not null).Select(a => a.Get("th")))
            .Distinct().ToList();

    public static List<object?> Foes(State state, string tag)
    {
        var country = Helpers.C(state, tag)!;
        var enemies = new List<object?>();
        var seen = new HashSet<object?>();
        foreach (var id in (List<object?>)country["war"]!)
        {
            var war = War.WarOf(state, id);
            if (war is null) continue;
            foreach (var enemy in (List<object?>)war[War.WarSide(state, id, tag) == 1 ? "def" : "att"]!)
                if (seen.Add(enemy)) enemies.Add(enemy);
        }
        return enemies;
    }

    public static List<object?> Fronts(State state, string tag, string region)
    {
        var enemies = Foes(state, tag).ToHashSet();
        if (enemies.Count == 0) return [];
        var controlled = RegionProvinces(region).Where(id => Js.StrictEquals(Helpers.P(state, id)!.Get("ctl"), tag));
        var armyLocations = AssignedArmies(state, tag, region).Select(a => Js.Str(a.Get("loc")));
        var crossings = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var id in controlled.Concat(armyLocations).Distinct(StringComparer.Ordinal))
        foreach (var adjacent in World.Map.Adj[id])
        {
            var province = Helpers.P(state, adjacent)!;
            if (Js.Truthy(province.Get("waste")) || !enemies.Contains(province.Get("ctl"))) continue;
            var front = RegionOf(adjacent);
            crossings[front] = crossings.GetValueOrDefault(front) + 1;
        }
        return crossings.OrderByDescending(pair => pair.Value)
            .Select(pair => (object?)new JsObject { ["r"] = pair.Key, ["n"] = (double)pair.Value }).ToList();
    }
}
