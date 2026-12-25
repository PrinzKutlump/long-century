#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Theatre
{
    private static IEnumerable<JsObject> FleetsForCountry(State state, string tag) =>
        AllArmies(state).Cast<JsObject>().Where(a =>
            Js.StrictEquals(a.Get("o"), tag) && Js.Truthy(a.Get("naval")) && !Js.Truthy(a.Get("reb")));

    private static IEnumerable<JsObject> ArmiesWithSeaLeg(State state, string tag) =>
        AllArmies(state).Cast<JsObject>().Where(a => Js.StrictEquals(a.Get("o"), tag) &&
            !Js.Truthy(a.Get("naval")) && !Js.Truthy(a.Get("reb")) && ArmyPath(a).Count > 0 &&
            !World.Map.Adj[Location(a)].Contains(Js.Str(ArmyPath(a)[0])));

    private static bool HasSeaLane(State state, string province) => state.SeaAdj[province].Count > 0;

    private static bool IsEnemyHomePort(State state, JsObject province, HashSet<object?> owners) =>
        Js.Truthy(province.Get("sea")) && Js.Truthy(province.Get("o")) && owners.Contains(province.Get("o")) &&
        Js.StrictEquals(province.Get("ctl"), province.Get("o")) && HasSeaLane(state, Js.Str(province.Get("id")));

    /// <summary>navOrders: give idle fleets the current station's mission orders.</summary>
    public static void ExecuteNavalOrders(State state, JsObject country, string region) =>
        ExecuteNavalOrders(state, country, region, SyncFleets(state, Js.Str(country.Get("tag"))));

    private static void ExecuteNavalOrders(State state, JsObject country, object? region, JsObject[] fleets)
    {
        var tag = Js.Str(country.Get("tag"));
        var station = GetStation(state, tag, Js.Str(region), true)!;
        var mission = station.Get("m");
        var enemies = Foes(state, tag).ToHashSet();
        var assigned = fleets.Where(a => Js.StrictEquals(a.Get("sr"), region)).ToArray();
        foreach (var fleet in assigned) fleet["ms"] = mission;
        var idle = assigned.Where(a => Idle(a) && ArmyUnits(a).Count > 0).ToList();
        if (idle.Count == 0) return;

        var enemyFleets = new JsObject();
        foreach (var fleet in AllArmies(state).Cast<JsObject>())
        {
            if (!Js.Truthy(fleet.Get("naval")) || Js.Truthy(fleet.Get("reb")) || ArmyUnits(fleet).Count == 0 ||
                ArmyPath(fleet).Count != 0 || !ArmyUnits(fleet).Cast<JsObject>().Any(IsWarship) ||
                !War.Hostile(state, tag, ArmyTag(fleet))) continue;
            var port = Location(fleet);
            enemyFleets[port] = Js.Or0(enemyFleets.Get(port)) + ArmyStrength(state, fleet);
        }

        void ReturnToBase(JsObject fleet)
        {
            var port = NavalBase(state, country, ArmyStrength(state, fleet), region as string);
            if (port is not null && port != Location(fleet)) Military.OrderMove(state, fleet, port);
        }

        var taken = assigned.Where(a => ArmyPath(a).Count > 0).Select(a => a.Get("dest")).ToHashSet();
        if (Js.StrictEquals(mission, "blockade") && enemies.Count > 0)
        {
            var targetOwner = station.Get("tg");
            var owners = Js.Truthy(targetOwner) && enemies.Contains(targetOwner) ? new HashSet<object?> { targetOwner } : enemies;
            var ports = state.PList.Where(p => IsEnemyHomePort(state, p, owners) && Js.StrictEquals(SeaRegionValue(Js.Str(p.Get("id"))), region)).ToList();
            World.JsSort(ports, (a, b) => Js.Num(b.Get("pop")) - Js.Num(a.Get("pop")));
            var portIds = ports.Select(p => Js.Str(p.Get("id"))).ToHashSet();
            foreach (var fleet in assigned)
                if (ArmyPath(fleet).Count == 0 && portIds.Contains(Location(fleet))) taken.Add(Location(fleet));

            // The filtered list is a snapshot. A new detachment does not get an order in this pass.
            foreach (var fleet in idle.Where(a => !portIds.Contains(Location(a))))
            {
                var open = ports.Where(p => !taken.Contains(p.Get("id")) &&
                    Js.Or0(enemyFleets.Get(Js.Str(p.Get("id")))) < ArmyStrength(state, fleet) * .8).ToList();
                if (open.Count == 0)
                {
                    ReturnToBase(fleet);
                    continue;
                }
                double Score(JsObject p) => TheatreDistance(state, Location(fleet), Js.Str(p.Get("id"))) / 90 - Js.Num(p.Get("pop")) / 400;
                World.JsSort(open, (a, b) => Score(a) - Score(b));
                var destination = Js.Str(open[0].Get("id"));
                var units = ArmyUnits(fleet);
                if (units.Count >= 6 && open.Count > 1)
                {
                    var division = Military.NewArmy(state, Js.Str(fleet.Get("o")), Location(fleet), true);
                    var kept = units.Count / 2;
                    division["u"] = units.GetRange(kept, units.Count - kept);
                    units.RemoveRange(kept, units.Count - kept);
                    division["sr"] = region;
                    division["ms"] = mission;
                    AllArmies(state).Add(division);
                }
                if (Military.OrderMove(state, fleet, destination)) taken.Add(destination);
                else ReturnToBase(fleet);
            }
            return;
        }

        if (mission is "patrol" or "landing")
        {
            var target = station.Get("tg");
            var landing = Js.StrictEquals(mission, "landing") && FindRegion(target) is not null ? Js.Str(target) : null;
            foreach (var army in ArmiesWithSeaLeg(state, tag))
            {
                var path = ArmyPath(army);
                var destination = Js.Str(path[0]);
                if (!Js.StrictEquals(SeaRegionValue(destination), region) || taken.Contains(destination)) continue;
                if (landing is not null && RegionOf(Js.Str(path[^1])) != landing && RegionOf(destination) != landing) continue;
                var fleet = idle.Find(a => ArmyPath(a).Count == 0 && Location(a) != destination);
                if (fleet is null) break;
                if (Military.OrderMove(state, fleet, destination)) taken.Add(destination);
            }

            if (landing is not null)
            {
                string? destination = null;
                foreach (var id in RegionProvinces(landing))
                {
                    var province = Helpers.P(state, id)!;
                    if (!Js.Truthy(province.Get("sea")) || !Js.StrictEquals(SeaRegionValue(id), region) || Js.Truthy(province.Get("waste")) || !HasSeaLane(state, id)) continue;
                    if (destination is null || (enemies.Contains(province.Get("ctl")) && !enemies.Contains(Helpers.P(state, destination)!.Get("ctl"))))
                        destination = id;
                }
                if (destination is not null)
                    foreach (var fleet in idle)
                        if (ArmyPath(fleet).Count == 0 && Location(fleet) != destination &&
                            Js.Or0(enemyFleets.Get(destination)) < ArmyStrength(state, fleet) * .8)
                            Military.OrderMove(state, fleet, destination);
            }

            foreach (var fleet in idle)
            {
                if (ArmyPath(fleet).Count > 0) continue;
                var location = Location(fleet);
                if (!taken.Contains(location) && !(landing is not null && Js.StrictEquals(SeaRegionValue(location), region) &&
                    Js.Truthy(Helpers.P(state, location)!.Get("sea")) && RegionOf(location) == landing))
                    ReturnToBase(fleet);
            }
            return;
        }

        if (Js.StrictEquals(mission, "seek") && enemies.Count > 0)
        {
            string? target = null;
            var strongest = 0.0;
            foreach (var (port, value) in enemyFleets)
            {
                var strength = Js.Num(value);
                if (!Js.StrictEquals(SeaRegionValue(port), region) || !(strength > strongest)) continue;
                target = port;
                strongest = strength;
            }
            foreach (var fleet in idle)
            {
                if (target is not null && Location(fleet) != target && ArmyStrength(state, fleet) >= strongest * .7 &&
                    Military.OrderMove(state, fleet, target)) continue;
                if (target is null || Location(fleet) != target) ReturnToBase(fleet);
            }
            return;
        }

        foreach (var fleet in idle) ReturnToBase(fleet);
    }

    private sealed class NavalPortGroup(JsObject largestPort)
    {
        public int Count { get; set; }
        public JsObject LargestPort { get; set; } = largestPort;
        public JsObject PopulationByOwner { get; } = new();
    }

    private static double StationNavalPower(State state, string tag)
    {
        var country = Helpers.C(state, tag);
        return Helpers.Sum(FleetsForCountry(state, tag).SelectMany(ArmyUnits).Cast<JsObject>().Where(IsWarship),
            u => Military.MilitaryUnitStrength(country, u));
    }

    /// <summary>aiStations: choose blockades or return to port based on the forces in the current war.</summary>
    public static void ApplyAiStations(State state, JsObject country) =>
        ApplyAiStations(state, country, SyncFleets(state, Js.Str(country.Get("tag"))));

    private static void ApplyAiStations(State state, JsObject country, JsObject[] fleets)
    {
        var tag = Js.Str(country.Get("tag"));
        var enemies = Foes(state, tag);
        if (state.G["ns"] is JsObject stations && stations[tag] is JsObject owned)
            foreach (var station in owned.Select(s => (JsObject)s.Value!))
            {
                station["m"] = "port";
                station["tg"] = "";
            }

        object? HomeRegion(JsObject fleet)
        {
            var home = NavalBase(state, country, ArmyStrength(state, fleet));
            return home is null ? fleet.Get("sr") : SeaRegionValue(home);
        }
        var enemyPower = Helpers.Sum(enemies.Where(t => Helpers.C(state, Js.Str(t)) is not null), t => StationNavalPower(state, Js.Str(t)));
        if (enemies.Count == 0 || StationNavalPower(state, tag) < enemyPower * 1.15)
        {
            foreach (var fleet in fleets) fleet["sr"] = HomeRegion(fleet);
            return;
        }

        var regions = new Dictionary<string, NavalPortGroup>(StringComparer.Ordinal);
        var enemyOwners = enemies.ToHashSet();
        foreach (var province in state.PList)
        {
            if (!IsEnemyHomePort(state, province, enemyOwners)) continue;
            var region = SeaRegionOf(Js.Str(province.Get("id")));
            if (!regions.TryGetValue(region, out var group)) regions[region] = group = new NavalPortGroup(province);
            group.Count++;
            var population = Js.Num(province.Get("pop"));
            if (population > Js.Num(group.LargestPort.Get("pop"))) group.LargestPort = province;
            var owner = Js.Str(province.Get("o"));
            group.PopulationByOwner[owner] = Js.Or0(group.PopulationByOwner.Get(owner)) + population;
        }

        var ranked = fleets.ToList();
        World.JsSort(ranked, (a, b) => ArmyStrength(state, b) - ArmyStrength(state, a));
        var committed = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var fleet in ranked)
        {
            string? favored = null;
            var best = -1e9;
            foreach (var (region, group) in regions)
            {
                if (committed.GetValueOrDefault(region) >= group.Count) continue;
                var port = group.LargestPort;
                var value = Js.Num(port.Get("pop")) / 400 - TheatreDistance(state, Location(fleet), Js.Str(port.Get("id"))) / 90;
                if (!(value > best)) continue;
                best = value;
                favored = region;
            }
            if (favored is null)
            {
                fleet["sr"] = HomeRegion(fleet);
                continue;
            }
            fleet["sr"] = favored;
            committed[favored] = committed.GetValueOrDefault(favored) + Math.Max(1, (int)Math.Ceiling(ArmyUnits(fleet).Count / 6.0));
            var station = GetStation(state, tag, favored, true)!;
            station["m"] = "blockade";
            var target = "";
            var mostPeople = 0.0;
            foreach (var (owner, value) in regions[favored].PopulationByOwner)
            {
                var population = Js.Num(value);
                if (!(population > mostPeople)) continue;
                mostPeople = population;
                target = owner;
            }
            station["tg"] = target;
        }

        foreach (var army in ArmiesWithSeaLeg(state, tag))
        {
            var region = SeaRegionValue(Js.Str(ArmyPath(army)[0]));
            var station = GetStation(state, tag, Js.Str(region), true)!;
            if (!Js.StrictEquals(station.Get("m"), "port")) continue;
            var available = Array.Find(fleets, f => committed.GetValueOrDefault(Js.Str(f.Get("sr"))) == 0 &&
                ArmyPath(f).Count == 0 && !Js.StrictEquals(f.Get("sr"), region));
            if (available is not null)
            {
                available["sr"] = region;
                station["m"] = "patrol";
            }
            else if (fleets.Any(f => Js.StrictEquals(f.Get("sr"), region))) station["m"] = "patrol";
        }
    }

    /// <summary>navRun and aiNavy: split mixed fleets, select stations, then execute each mission.</summary>
    public static void RunNavalOrders(State state, JsObject country)
    {
        SplitFleets(state, country);
        var fleets = SyncFleets(state, Js.Str(country.Get("tag")));
        if (fleets.Length == 0) return;
        if (Js.Truthy(country.Get("ai"))) ApplyAiStations(state, country, fleets);
        foreach (var region in fleets.Select(f => f.Get("sr")).Distinct())
            ExecuteNavalOrders(state, country, region, fleets);
    }
}
