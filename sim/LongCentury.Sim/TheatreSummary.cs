#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>What the Army page shows (B620): one card per front and the muster list. It only reads the state:
/// Theatre.Get and Evaluate create entries in G.th, so neither is called here.</summary>
public static partial class Theatre
{
    private const int MaxObjectives = 8;

    public static JsObject ArmySummary(State state, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        var summary = new JsObject { ["fronts"] = new List<object?>(), ["reserve"] = 0.0, ["muster"] = Muster(state, country) };
        if (state.G.Get("armies") is not List<object?> || country.Get("war") is not List<object?>) return summary;

        var foes = Foes(state, tag).ToHashSet();
        var armies = AllArmies(state).Cast<JsObject>().Where(a => ArmyUnits(a).Count > 0).ToArray();
        var own = armies.Where(a => Js.StrictEquals(a.Get("o"), tag) && !Js.Truthy(a.Get("naval")) &&
            !Js.Truthy(a.Get("reb"))).ToArray();
        var hostile = armies.Where(a => !Js.Truthy(a.Get("naval")) && !Js.Truthy(a.Get("reb")) &&
            !Js.StrictEquals(a.Get("o"), tag) && foes.Count > 0 && War.Hostile(state, tag, ArmyTag(a))).ToArray();
        var rebels = armies.Where(a => a.Get("reb") is JsObject rebel && Js.StrictEquals(rebel.Get("vs"), tag)).ToArray();
        summary["reserve"] = (double)own.Where(a => Assigned(a) == "res").Sum(a => ArmyUnits(a).Count);

        var fronts = new List<JsObject>();
        foreach (var raw in ((JsObject)Tables.Get("REGION")).Keys)
        {
            var region = raw;
            var mine = own.Where(a => Assigned(a) == region).ToArray();
            var facing = FacingRegions(state, tag, region, mine, foes);
            var held = RegionProvinces(region).Any(id => Js.StrictEquals(Helpers.P(state, id)!.Get("ctl"), tag));
            if ((mine.Length > 0 || held) && !facing.Contains(region) && hostile.Any(a => RegionOf(Location(a)) == region))
                facing.Insert(0, region);
            var rising = rebels.Where(a => RegionOf(Location(a)) == region).Sum(a => ArmyUnits(a).Count);
            if (mine.Length == 0 && facing.Count == 0 && rising == 0) continue;
            fronts.Add(FrontCard(state, country, region, mine, facing, hostile, rising));
        }

        summary["fronts"] = fronts
            .OrderByDescending(f => Js.Num(f.Get("enemy")) > 0 || Js.Num(f.Get("rebels")) > 0)
            .ThenByDescending(f => Js.Num(f.Get("brigades")) > 0)
            .ThenByDescending(f => Js.Num(f.Get("enemy")))
            .ThenByDescending(f => Js.Num(f.Get("brigades")))
            .Cast<object?>().ToList();
        return summary;
    }

    /// <summary>The theatre Synchronize would give this army: its own, or else the region it stands in.</summary>
    private static string Assigned(JsObject army)
    {
        var saved = army.Get("th");
        return Js.StrictEquals(saved, "res") || FindRegion(saved) is not null ? Js.Str(saved) : RegionOf(Location(army));
    }

    private static JsObject FrontCard(State state, JsObject country, string region, JsObject[] mine,
        List<string> facing, JsObject[] hostile, int rising)
    {
        var tag = Js.Str(country.Get("tag"));
        var count = mine.Sum(a => ArmyUnits(a).Count);
        var units = mine.SelectMany(a => ArmyUnits(a).Cast<JsObject>()).ToArray();
        var strength = units.Sum(u => Js.Num(u.Get("str")));
        var cavalry = units.Where(u => BrigadeKind(u) == "cav").Sum(u => Js.Num(u.Get("str")));
        var fog = new FrontForce(strength, strength, cavalry, 0, 0, null).Fog;

        // The same fogged estimate the theatre's general works from (FrontEvaluation.Calculate).
        var enemy = 0.0;
        foreach (var area in facing)
        {
            var seen = hostile.Where(a => RegionOf(Location(a)) == area)
                .SelectMany(a => ArmyUnits(a).Cast<JsObject>()).Sum(u => Js.Num(u.Get("str")));
            enemy += seen * (1 + (FrontHash(tag + region + area + Js.Str(state.G.Get("t"))) * 2 - 1) * fog);
        }

        var order = ((state.G.Get("th") as JsObject)?.Get(tag) as JsObject)?.Get(region) as JsObject;
        var stance = order?.Get("st") is string saved ? saved : "hold";
        return new JsObject
        {
            ["id"] = region,
            ["name"] = RegionName(region),
            ["brigades"] = (double)count,
            ["enemy"] = enemy > .05 ? Math.Max(1, Helpers.Round(enemy)) : 0.0,
            ["rebels"] = (double)rising,
            ["facing"] = facing.Select(area => (object?)RegionName(area)).ToList(),
            ["stance"] = stance,
            ["intensity"] = order?.Get("it") is { } it ? Js.Num(it) : 1.0,
            ["priority"] = order?.Get("pr") is { } pr ? Js.Num(pr) : 1.0,
            ["objective"] = order?.Get("ob") is string objective ? objective : "",
            ["attack"] = AttackObjectives(state, country, region),
            ["fall"] = FallObjectives(state, tag, region),
        };
    }

    /// <summary>thFronts (Fronts above) for armies that may not carry a theatre yet.</summary>
    private static List<string> FacingRegions(State state, string tag, string region, JsObject[] mine,
        HashSet<object?> foes)
    {
        var crossings = new Dictionary<string, int>(StringComparer.Ordinal);
        if (foes.Count == 0) return [];
        var ground = RegionProvinces(region).Where(id => Js.StrictEquals(Helpers.P(state, id)!.Get("ctl"), tag));
        foreach (var id in ground.Concat(mine.Select(Location)).Distinct(StringComparer.Ordinal))
        foreach (var adjacent in World.Map.Adj[id])
        {
            var province = Helpers.P(state, adjacent)!;
            if (Js.Truthy(province.Get("waste")) || !foes.Contains(province.Get("ctl"))) continue;
            crossings[RegionOf(adjacent)] = crossings.GetValueOrDefault(RegionOf(adjacent)) + 1;
        }
        return crossings.OrderByDescending(pair => pair.Value).Select(pair => pair.Key).ToList();
    }

    private static string RegionName(string region) =>
        FindRegion(region)?.Get("n") is string name ? name : region;

    private static JsObject Choice(string id, string name) => new() { ["id"] = id, ["name"] = name };

    /// <summary>thObjs (src/theatre.js 23) for Fall back: our own ground in the region.</summary>
    private static List<object?> FallObjectives(State state, string tag, string region) =>
        RegionProvinces(region).Select(id => Helpers.P(state, id)!)
            .Where(p => Js.StrictEquals(p.Get("ctl"), tag) && !Js.Truthy(p.Get("waste")))
            .Take(MaxObjectives)
            .Select(p => (object?)Choice(Js.Str(p.Get("id")), Js.Str(p.Get("n")))).ToList();

    /// <summary>thObjs for Attack and Probe: the nearest regions with enemy or lost ground, then the war aims.</summary>
    private static List<object?> AttackObjectives(State state, JsObject country, string region)
    {
        var tag = Js.Str(country.Get("tag"));
        var foes = Foes(state, tag).ToHashSet();
        var list = new List<object?>();
        if (foes.Count == 0) return list;
        var origin = Helpers.P(state, Hub(state, tag, region) ?? RegionProvinces(region).First())!;
        var found = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o")) || Js.Truthy(p.Get("waste"))) continue;
            var lost = Js.StrictEquals(p.Get("o"), tag) && !Js.StrictEquals(p.Get("ctl"), tag);
            if (!foes.Contains(p.Get("ctl")) && !lost) continue;
            var area = RegionOf(Js.Str(p.Get("id")));
            if (FindRegion(area) is null || found.ContainsKey(area)) continue;
            var first = Helpers.P(state, RegionProvinces(area).First())!;
            var dx = Js.Num(origin.Get("x")) - Js.Num(first.Get("x"));
            var dy = Js.Num(origin.Get("y")) - Js.Num(first.Get("y"));
            found[area] = dx * dx + dy * dy;
        }

        foreach (var area in found.OrderBy(pair => pair.Value).Take(MaxObjectives - 1).Select(pair => pair.Key))
            list.Add(Choice(area, RegionName(area)));
        foreach (var id in (List<object?>)country["war"]!)
        {
            if (War.WarOf(state, id)?.Get("goal") is not JsObject goal || goal.Get("prov") is not string province) continue;
            if (Helpers.P(state, province) is { } target && !list.Cast<JsObject>().Any(c => Js.StrictEquals(c.Get("id"), province)))
                list.Add(Choice(province, Js.Str(target.Get("n"))));
        }
        return list;
    }

    /// <summary>One row for each unit the nation knows: where it would be raised, its materials, and why not.</summary>
    private static List<object?> Muster(State state, JsObject country)
    {
        var rows = new List<object?>();
        if (country.Get("tech") is not JsObject tech || country.Get("stat") is not JsObject) return rows;
        var tag = country.Get("tag");
        var goods = (JsObject)Tables.Get("GOODS");
        var sites = state.PList.Where(p => Js.StrictEquals(p.Get("o"), tag) && Js.StrictEquals(p.Get("ctl"), tag)).ToArray();
        var capital = country.Get("cap");
        foreach (var (kind, raw) in (JsObject)Tables.Get("UNITS"))
        {
            var unit = (JsObject)raw!;
            if (Js.Truthy(unit.Get("tech")) && !Js.Truthy(tech.Get(Js.Str(unit.Get("tech"))))) continue;
            var land = Js.Truthy(unit.Get("land"));
            var candidates = land
                ? sites.OrderByDescending(p => Js.StrictEquals(p.Get("id"), capital)).ToArray()
                : sites.Where(p => Js.Truthy(p.Get("sea"))).ToArray();
            var site = candidates.FirstOrDefault(p =>
                Js.Truthy(Military.RecruitmentCheck(state, country, kind, Js.Str(p.Get("id"))).Get("ok"))) ??
                candidates.FirstOrDefault();
            var check = site is null
                ? new JsObject
                {
                    ["ok"] = false,
                    ["txt"] = land ? "No controlled province." : "Requires a controlled coastal province.",
                }
                : Military.RecruitmentCheck(state, country, kind, Js.Str(site.Get("id")));
            var cost = string.Join(", ", ((JsObject)unit["cost"]!).Select(pair =>
                Js.Str(pair.Value) + " " + Js.Str((goods.Get(pair.Key) as JsObject)?.Get("n") ?? pair.Key).ToLowerInvariant()));
            rows.Add(new JsObject
            {
                ["unit"] = kind,
                ["name"] = unit.Get("n"),
                ["province"] = site is null ? "" : Js.Str(site.Get("id")),
                ["place"] = site is null ? "" : Js.Str(site.Get("n")),
                ["cost"] = cost,
                ["naval"] = !land,
                ["ok"] = Js.Truthy(check.Get("ok")),
                ["why"] = check.Get("txt") is string why ? why : "",
            });
        }
        return rows;
    }
}
