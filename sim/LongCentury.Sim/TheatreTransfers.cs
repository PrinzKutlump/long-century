#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Theatre
{
    private static List<object?> ArmyUnits(JsObject army) => (List<object?>)army["u"]!;
    private static List<object?> ArmyPath(JsObject army) => (List<object?>)army["path"]!;
    private static List<object?> AllArmies(State state) => (List<object?>)state.G["armies"]!;

    private static double TheatreDistance(State state, string from, string to)
    {
        var origin = Helpers.P(state, from)!;
        var target = Helpers.P(state, to)!;
        return World.Hypot(Js.Num(origin.Get("x")) - Js.Num(target.Get("x")), Js.Num(origin.Get("y")) - Js.Num(target.Get("y")));
    }

    public static List<object?> Objectives(State state, string tag, string region, string stance)
    {
        var country = Helpers.C(state, tag)!;
        var foes = Foes(state, tag).ToHashSet();
        var objectives = new List<object?>();
        var provinces = RegionProvinces(region);
        var hub = Hub(state, tag, region) ?? provinces.First();
        if (stance == "fall")
        {
            foreach (var id in provinces)
            {
                var p = Helpers.P(state, id)!;
                if (Js.StrictEquals(p.Get("ctl"), tag) && !Js.Truthy(p.Get("waste")))
                    objectives.Add(new List<object?> { id, p.Get("n") });
                if (objectives.Count == 8) break;
            }
            return objectives;
        }

        if (foes.Count == 0) return objectives;
        var nearby = new Dictionary<string, (int Count, double Distance)>(StringComparer.Ordinal);
        foreach (var province in state.PList)
        {
            if (!Js.Truthy(province.Get("o")) || Js.Truthy(province.Get("waste"))) continue;
            var controller = province.Get("ctl");
            if (!foes.Contains(controller) && !(Js.StrictEquals(province.Get("o"), tag) && !Js.StrictEquals(controller, tag))) continue;
            var area = RegionOf(Js.Str(province.Get("id")));
            if (!nearby.TryGetValue(area, out var info))
                info = (0, TheatreDistance(state, hub, RegionProvinces(area).First()));
            nearby[area] = (info.Count + 1, info.Distance);
        }
        foreach (var (area, info) in nearby.OrderBy(pair => pair.Value.Distance).Take(7))
        {
            var suffix = info.Count > 1 ? "provinces" : "province";
            objectives.Add(new List<object?> { area, FormattableString.Invariant($"{FindRegion(area)!.Get("n")} ({info.Count} {suffix})") });
        }
        foreach (var id in (List<object?>)country["war"]!)
        {
            var goal = War.WarOf(state, id)?["goal"] as JsObject;
            if (goal is null || !Js.Truthy(goal.Get("prov"))) continue;
            var target = Js.Str(goal.Get("prov"));
            if (!objectives.Cast<List<object?>>().Any(entry => Js.StrictEquals(entry[0], target)))
                objectives.Add(new List<object?> { target, "War aim: " + Js.Str(Helpers.P(state, target)!.Get("n")) });
        }
        return objectives;
    }

    private static string? LandingPort(State state, string tag, string region)
    {
        var foes = Foes(state, tag).ToHashSet();
        string? best = null;
        var enemy = false;
        foreach (var id in RegionProvinces(region))
        {
            var p = Helpers.P(state, id)!;
            if (!Js.Truthy(p.Get("sea")) || Js.Truthy(p.Get("waste"))) continue;
            var enemyPort = foes.Contains(p.Get("ctl"));
            if (!enemyPort && Js.Truthy(p.Get("o"))) continue;
            if (best is not null && (!enemyPort || enemy)) continue;
            best = id;
            enemy = enemyPort;
        }
        return best;
    }

    private static double TransferEta(State state, JsObject army, List<string> route)
    {
        var probe = new JsObject
        {
            ["o"] = army.Get("o"), ["loc"] = army.Get("loc"), ["u"] = army.Get("u"),
            ["naval"] = Js.Truthy(army.Get("naval")), ["gen"] = army.Get("gen"),
        };
        var eta = 0.0;
        for (var i = 0; i < route.Count; i++)
        {
            probe["path"] = route.Skip(i).Cast<object?>().ToList();
            eta += Military.MovementEdgeTime(state, probe, route[i]);
            probe["loc"] = route[i];
        }
        return eta;
    }

    private static JsObject TransferError(string text) => new() { ["ok"] = 0.0, ["txt"] = text };

    public static JsObject Transfer(State state, string tag, string from, string to, JsObject requested, bool dry = false, string? destination = null)
    {
        if (from == to && string.IsNullOrEmpty(destination)) return TransferError("They are already there.");
        var country = Helpers.C(state, tag)!;
        var dest = string.IsNullOrEmpty(destination)
            ? to == "res" ? country["cap"] as string : Hub(state, tag, to) ?? LandingPort(state, tag, to)
            : destination;
        if (dest is null)
            return TransferError($"We hold no ground in {FindRegion(to)!.Get("n")} and have no enemy or unclaimed coast to land on.");

        var pool = AssignedArmies(state, tag, from).Where(a =>
            !Js.Truthy(a.Get("bt")) && ArmyUnits(a).Count > 0 &&
            !(ArmyPath(a).Count > 0 && Js.StrictEquals(a.Get("dest"), dest)) &&
            !(Js.StrictEquals(a.Get("loc"), dest) && from == to))
            .OrderBy(a => ArmyPath(a).Count > 0 ? 1 : 0).ThenBy(a => TheatreDistance(state, Js.Str(a.Get("loc")), dest));
        var remaining = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var kind in new[] { "inf", "cav", "art" }) remaining[kind] = Js.Or0(requested.Get(kind));
        var plans = new List<(JsObject Source, List<int> Selected)>();
        foreach (var army in pool)
        {
            var indices = new List<int>();
            var units = ArmyUnits(army);
            for (var index = 0; index < units.Count; index++)
            {
                var kind = BrigadeKind((JsObject)units[index]!);
                if (!(remaining[kind] > 0)) continue;
                remaining[kind]--;
                indices.Add(index);
            }
            if (indices.Count > 0) plans.Add((army, indices));
        }
        if (plans.Count == 0) return TransferError("There are no brigades of that kind free to move.");

        var moves = new List<(JsObject Source, JsObject Army, List<int> Selected)>();
        var eta = 0.0;
        var reachable = 0;
        foreach (var (source, selected) in plans)
        {
            var location = Js.Str(source.Get("loc"));
            var whole = ArmyUnits(source).Count == selected.Count;
            var army = source;
            if (!whole)
            {
                army = Military.NewArmy(state, tag, location, false);
                army["u"] = selected.Select(i => ArmyUnits(source)[i]).ToList();
                army["th"] = from;
            }

            var path = location == dest ? [] : Military.MovementPath(state, army, dest);
            if (path is null) continue;
            eta = Math.Max(eta, path.Count > 0 ? TransferEta(state, army, path) : 0);
            reachable += selected.Count;
            if (!dry) moves.Add((source, army, selected));
        }
        if (dry) return TransferResult(reachable, eta, "No way through.");

        var sent = 0;
        foreach (var (source, army, selected) in moves)
        {
            var split = !ReferenceEquals(source, army);
            if (split)
            {
                var indices = selected.ToHashSet();
                source["u"] = ArmyUnits(source).Where((_, i) => !indices.Contains(i)).ToList();
                AllArmies(state).Add(army);
            }
            var prior = army.Get("th");
            if (Js.StrictEquals(army.Get("loc"), dest))
            {
                army["path"] = new List<object?>();
                army["dest"] = null;
                army["th"] = to;
                army["xf"] = null;
                sent += ArmyUnits(army).Count;
                continue;
            }
            army["th"] = to;
            army["xf"] = new JsObject { ["to"] = dest, ["t"] = state.G.Get("t") };
            if (Military.OrderMove(state, army, dest))
            {
                sent += ArmyUnits(army).Count;
                continue;
            }

            army["xf"] = null;
            army["th"] = prior;
            if (split)
            {
                ArmyUnits(source).AddRange(ArmyUnits(army));
                army["u"] = new List<object?>();
                AllArmies(state).Remove(army);
            }
        }
        return TransferResult(sent, eta, "The brigades cannot sail or march there now (see the war messages).");
    }

    private static JsObject TransferResult(int count, double eta, string failure) => new()
    {
        ["ok"] = count > 0 ? 1.0 : 0.0, ["n"] = (double)count, ["eta"] = eta, ["txt"] = count > 0 ? "" : failure,
    };

    internal static void DispatchRecruit(State state, JsObject country, JsObject army, JsObject recruit, JsObject definition)
    {
        var region = country["rdest"] as string;
        if (string.IsNullOrEmpty(region) || Js.Truthy(country.Get("ai")) || !Js.Truthy(definition.Get("land")) ||
            Js.Truthy(army.Get("naval"))) return;
        if (region == "res" ? Js.StrictEquals(army.Get("th"), "res") : FindRegion(region) is null) return;
        var tag = Js.Str(country.Get("tag"));
        var dest = region == "res" ? country["cap"] as string : Hub(state, tag, region);
        if (dest is null) return;

        ArmyUnits(army).Remove(recruit);
        var location = Js.Str(army.Get("loc"));
        var detachment = Military.NewArmy(state, tag, location, false);
        detachment["u"] = new List<object?> { recruit };
        detachment["th"] = region;
        AllArmies(state).Add(detachment);
        if (location == dest) return;
        if (Military.OrderMove(state, detachment, dest))
            detachment["xf"] = new JsObject { ["to"] = dest, ["t"] = state.G.Get("t") };
        else
            detachment["th"] = FindRegion(army.Get("th")) is not null ? army.Get("th") : RegionOf(location);
    }
}
