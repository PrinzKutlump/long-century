#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Theatre
{
    private static readonly Lazy<Dictionary<string, string>> PortSeaRegions = new(() =>
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var region in Tables.List("SEAREGS").Cast<JsObject>())
            foreach (var port in ((List<object?>)region["p"]!).Cast<string>())
                map[port] = Js.Str(region.Get("id"));
        return map;
    });

    private static object SeaRegionValue(string id) =>
        PortSeaRegions.Value.TryGetValue(id, out var region) ? region : JsUndefined.Value;
    private static string SeaRegionOf(string id) => Js.Str(SeaRegionValue(id));
    private static JsObject? FindSeaRegion(object? id) => ((JsObject)Tables.Get("SEAREG"))[Js.Str(id)] as JsObject;
    private static bool IsWarship(JsObject unit) => Military.IsWarship(unit);

    public static JsObject? GetStation(State state, string tag, string region, bool make)
    {
        var all = state.G["ns"] as JsObject ?? new JsObject();
        state.G["ns"] = all;
        var own = all[tag] as JsObject ?? new JsObject();
        all[tag] = own;
        var station = own[region] as JsObject;
        if (station is null && make)
        {
            station = new JsObject { ["m"] = "port", ["tg"] = "" };
            own[region] = station;
        }
        return station;
    }

    private static bool IsFleet(JsObject army, string tag) =>
        Js.StrictEquals(army.Get("o"), tag) && Js.Truthy(army.Get("naval")) && !Js.Truthy(army.Get("reb"));

    private static IEnumerable<JsObject> NavalFleets(State state, string tag) =>
        AllArmies(state).Cast<JsObject>().Where(a => IsFleet(a, tag) && ArmyUnits(a).Cast<JsObject>().Any(IsWarship));

    internal static JsObject[] SyncFleets(State state, string tag)
    {
        var fleets = NavalFleets(state, tag).ToArray();
        foreach (var fleet in fleets)
        {
            if (FindSeaRegion(fleet.Get("sr")) is not null) continue;
            fleet["sr"] = PortSeaRegions.Value.GetValueOrDefault(Location(fleet), "nort");
        }
        return fleets;
    }

    private static void SplitFleets(State state, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        foreach (var fleet in AllArmies(state).Cast<JsObject>().ToArray())
        {
            if (!IsFleet(fleet, tag) || ArmyPath(fleet).Count > 0) continue;
            var units = ArmyUnits(fleet).Cast<JsObject>().ToArray();
            var wars = units.Where(IsWarship).Cast<object?>().ToList();
            if (wars.Count == 0 || wars.Count == units.Length) continue;
            var separate = Military.NewArmy(state, tag, Location(fleet), true);
            separate["u"] = units.Where(u => !IsWarship(u)).Cast<object?>().ToList();
            fleet["u"] = wars;
            AllArmies(state).Add(separate);
        }
    }

    private static string? NavalBase(State state, JsObject country, double strength = 0, string? region = null)
    {
        var tag = Js.Str(country.Get("tag"));
        var capital = Js.Str(country.Get("cap"));
        string? best = null;
        var bestScore = -1e9;
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("sea")) || !Js.StrictEquals(p.Get("o"), tag) || !Js.StrictEquals(p.Get("ctl"), tag)) continue;
            var id = Js.Str(p.Get("id"));
            if (World.Map.SeaAdj[id].Count == 0 || (!string.IsNullOrEmpty(region) && !Js.StrictEquals(SeaRegionValue(id), region))) continue;
            if (Js.Truthy(strength) && AllArmies(state).Cast<JsObject>().Any(enemy =>
                Location(enemy) == id && Js.Truthy(enemy.Get("naval")) && War.Hostile(state, tag, ArmyTag(enemy)) &&
                ArmyUnits(enemy).Cast<JsObject>().Any(IsWarship) && ArmyStrength(state, enemy) > strength * .6)) continue;
            var score = Js.Or0(p.Get("port")) * 40 - TheatreDistance(state, id, capital) / 6 + (id == capital ? 60 : 0);
            if (!(score > bestScore)) continue;
            best = id;
            bestScore = score;
        }
        return best;
    }

    private static string? NavalDestination(State state, JsObject country, string region)
    {
        var best = NavalBase(state, country, region: region);
        if (best is not null) return best;
        var tag = Js.Str(country.Get("tag"));
        var bestScore = -1.0;
        foreach (var p in state.PList)
        {
            var id = Js.Str(p.Get("id"));
            if (!Js.Truthy(p.Get("sea")) || !Js.StrictEquals(SeaRegionValue(id), region) || World.Map.SeaAdj[id].Count == 0) continue;
            var controller = Js.Truthy(p.Get("ctl")) ? Js.Str(p.Get("ctl")) : "";
            var score = (Military.FriendlyLand(state, tag, controller) ? 1e6 : 0) + Js.Num(p.Get("pop"));
            if (!(score > bestScore)) continue;
            best = id;
            bestScore = score;
        }
        return best;
    }

    public static JsObject TransferFleet(State state, string tag, string from, string to, double requested, bool dry = false)
    {
        var country = Helpers.C(state, tag)!;
        var fleets = SyncFleets(state, tag);
        if (from == to) return TransferError("They are already there.");
        var available = fleets.Where(a => Js.StrictEquals(a.Get("sr"), from) && Idle(a)).ToArray();
        if (available.Length == 0) return TransferError("No ships are free to sail from there.");
        var dest = NavalDestination(state, country, to);
        if (dest is null) return TransferError($"There is no port in {FindSeaRegion(to)!.Get("n")} to sail to.");

        var left = requested;
        var eta = 0.0;
        var sent = 0.0;
        foreach (var fleet in available.OrderBy(a => TheatreDistance(state, Location(a), dest)))
        {
            if (left <= 0) break;
            var units = ArmyUnits(fleet);
            var count = Math.Min(left, units.Count);
            var location = Location(fleet);
            if (dry)
            {
                var route = location == dest ? [] : Military.MovementPath(state, fleet, dest);
                if (route is null) continue;
                eta = Math.Max(eta, TransferEta(state, fleet, route));
                left -= count;
                sent += count;
                continue;
            }

            var split = count < units.Count;
            var ship = fleet;
            if (split)
            {
                ship = Military.NewArmy(state, tag, location, true);
                var index = (int)count;
                ship["u"] = units.Take(index).ToList();
                fleet["u"] = units.Skip(index).ToList();
                AllArmies(state).Add(ship);
            }
            var previous = ship.Get("sr");
            ship["sr"] = to;
            if (location != dest)
            {
                if (Military.MovementPath(state, ship, dest) is null || !Military.OrderMove(state, ship, dest))
                {
                    ship["sr"] = previous;
                    if (split)
                    {
                        fleet["u"] = ArmyUnits(ship).Concat(ArmyUnits(fleet)).ToList();
                        ship["u"] = new List<object?>();
                        AllArmies(state).Remove(ship);
                    }
                    continue;
                }
                eta = Math.Max(eta, TransferEta(state, ship, ArmyPath(ship).Cast<string>().ToList()));
            }
            left -= count;
            sent += count;
        }
        return new JsObject { ["ok"] = sent > 0 ? 1.0 : 0.0, ["n"] = sent, ["eta"] = eta, ["txt"] = sent > 0 ? "" : "No sea route from there." };
    }
}
