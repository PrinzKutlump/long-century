#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Military
{
    public static bool CanEnterLand(State state, string tag, JsObject province, string? rebellionTarget = null)
    {
        if (Js.Truthy(province.Get("waste"))) return false;
        var owner = province.Get("o");
        if (!string.IsNullOrEmpty(rebellionTarget)) return Js.StrictEquals(owner, rebellionTarget);
        if (!Js.Truthy(owner) || Js.StrictEquals(owner, tag)) return true;

        var other = Js.Str(owner);
        return FriendlyLand(state, tag, other) || War.Hostile(state, tag, other);
    }

    public static List<string>? FindLandPath(State state, JsObject army, string destination)
        => FindMovementPath(state, army, destination, landOnly: true);

    private static List<string>? FindMovementPath(State state, JsObject army, string destination, bool landOnly, bool ignoreCapacity = false)
    {
        var start = Js.Str(army.Get("loc"));
        if (start == destination) return new List<string>();
        var tag = Js.Str(army.Get("o"));
        var rebellionTarget = (army["reb"] as JsObject)?["vs"] as string;
        var units = BrigadeCount(army);
        var naval = !landOnly && Js.Truthy(army.Get("naval"));
        var embarked = Js.Truthy(army.Get("tr"));
        var armies = landOnly ? Array.Empty<JsObject>() : BattleArray(state.G, "armies").Cast<JsObject>().ToArray();
        var distances = new Dictionary<string, double>(StringComparer.Ordinal) { [start] = 0 };
        var previous = new Dictionary<string, string>(StringComparer.Ordinal);
        var visited = new HashSet<string>(StringComparer.Ordinal);
        // The reference uses a stable sort, so neighbours discovered first win ties.
        var queue = new PriorityQueue<string, (double Distance, int Order)>();
        var order = 0;
        queue.Enqueue(start, (0, order++));
        while (queue.TryDequeue(out var current, out var priority))
        {
            if (!visited.Add(current)) continue;
            if (current == destination)
            {
                var path = new List<string>();
                for (var location = destination; location != start; location = previous[location])
                    path.Add(location);
                path.Reverse();
                return path;
            }

            if (!naval)
            {
                foreach (var next in World.Map.Adj[current])
                {
                    var province = Helpers.P(state, next)!;
                    if (landOnly && (visited.Contains(next) || !CanEnterLand(state, tag, province, rebellionTarget))) continue;
                    var overcrowding = next != destination && units > SupplyLimit(province) * 1.5 ? 1.5 : 0;
                    Visit(next, LandTerrainTime(province) + overcrowding);
                }
            }

            if (!landOnly && Js.Truthy(Helpers.P(state, current)!.Get("sea")) &&
                (naval || ignoreCapacity || embarked || PortCapacity(armies, tag, current, army) >= units - .01))
            {
                foreach (var (next, months) in World.Map.SeaAdj[current])
                    Visit(next, months * (naval ? .8 : 1.2));
            }

            void Visit(string next, double cost)
            {
                if (visited.Contains(next)) return;
                var province = Helpers.P(state, next)!;
                if (naval ? !Js.Truthy(province.Get("sea")) : !CanEnterLand(state, tag, province, rebellionTarget)) return;
                var distance = priority.Distance + cost;
                if (distances.TryGetValue(next, out var best) && distance >= best) return;
                distances[next] = distance;
                previous[next] = current;
                queue.Enqueue(next, (distance, order++));
            }
        }

        return null;
    }

    public static bool OrderLandMove(State state, JsObject army, string destination)
    {
        var route = FindLandPath(state, army, destination);
        if (route is null) return false;
        var from = Js.Str(army.Get("loc"));
        army["path"] = route.Cast<object?>().ToList();
        army["dest"] = destination;
        army["eta"] = route.Count == 0 ? 0.0 : LandEdgeTime(state, army, route[0]);
        return true;
    }

    private static double LandEdgeTime(State state, JsObject army, string destination)
    {
        var types = (JsObject)Tables.Get("UNITS")!;
        var units = ((List<object?>)army["u"]!).Cast<JsObject>();
        var speed = units.Select(unit => Num(((JsObject)types[Js.Str(unit.Get("k"))]!).Get("sp")))
            .DefaultIfEmpty(double.PositiveInfinity).Min();
        var country = Helpers.C(state, Js.Str(army.Get("o")));
        var tech = country is null ? 0 : Techs.TechFx(country, "move");
        var general = Js.Or0((army["gen"] as JsObject)?.Get("mv"));
        var initiative = army["it"] is null ? 1 : Num(army.Get("it"));
        speed = speed * (1 + tech) * (1 + .1 * general) * (1 + .12 * (initiative - 1));
        return Math.Max(1, Helpers.Round(LandTerrainTime(Helpers.P(state, destination)!) / speed));
    }

    public static void MoveLandArmies(State state) => MoveArmies(state, landOnly: true);

    public static void MoveArmies(State state) => MoveArmies(state, landOnly: false);

    private static void MoveArmies(State state, bool landOnly)
    {
        var armies = ((List<object?>)state.G["armies"]!).Cast<JsObject>().ToArray();
        foreach (var army in armies)
        {
            var naval = Js.Truthy(army.Get("naval"));
            if ((landOnly && (naval || Js.Truthy(army.Get("tr")))) || Js.Truthy(army.Get("_fought")) ||
                army["path"] is not List<object?> path || path.Count == 0) continue;
            var location = Js.Str(army.Get("loc"));
            var next = Js.Str(path[0]);
            if (landOnly && !World.Map.Adj[location].Contains(next)) continue;
            var hold = Num(army.Get("hold"));
            if (hold > 0)
            {
                army["hold"] = hold - 1;
                continue;
            }

            army["dig"] = 0.0;
            if (naval && BrigadeCount(army) > 0)
            {
                var lane = location + ">" + next;
                if (!Js.StrictEquals(army.Get("_ic"), lane))
                {
                    army["_ic"] = lane;
                    if (InterceptLane(state, army, location, next))
                    {
                        army["_fought"] = 1.0;
                        continue;
                    }
                }
            }
            var remaining = Num(army.Get("eta")) - 1;
            army["eta"] = remaining;
            if (remaining > 0) continue;
            path.RemoveAt(0);
            army["loc"] = next;
            army["siege"] = 0.0;
            army["_mv"] = 1.0;
            if (path.Count == 0)
            {
                if (!landOnly) PrepareMovementLeg(state, army);
                army["dest"] = null;
                army["_ic"] = null;
                continue;
            }

            var following = Js.Str(path[0]);
            if (landOnly ? World.Map.Adj[next].Contains(following) : PrepareMovementLeg(state, army))
                army["eta"] = landOnly ? LandEdgeTime(state, army, following) : MovementEdgeTime(state, army, following);
            if (BattleArray(army, "path").Count > 0 && armies.Any(other => Js.StrictEquals(other.Get("loc"), next) &&
                Js.Truthy(other.Get("naval")) == naval && ((List<object?>)other["u"]!).Count > 0 &&
                War.Hostile(state, LandArmyTag(army), LandArmyTag(other))))
                army["path"] = new List<object?>();
        }
    }

    private static string LandArmyTag(JsObject army) =>
        Js.Truthy(army.Get("reb")) ? "REB" : Js.Str(army.Get("o"));

    public static string? LandRetreatDestination(State state, JsObject army, string from)
    {
        var tag = LandArmyTag(army);
        var armies = ((List<object?>)state.G["armies"]!).Cast<JsObject>();
        string? best = null;
        var bestScore = -1e9;
        foreach (var next in World.Map.Adj[from])
        {
            var province = Helpers.P(state, next)!;
            if (Js.Truthy(province.Get("waste"))) continue;
            var controller = province["ctl"] as string ?? "";
            if (Js.Truthy(army.Get("reb")) ? controller != "REB" : !FriendlyLand(state, tag, controller)) continue;
            var enemy = armies.Any(other => Js.StrictEquals(other.Get("loc"), next) &&
                War.Hostile(state, tag, LandArmyTag(other)));
            var score = (enemy ? -50 : 0) + (controller == tag ? 10 : 0) + Helpers.Rng(state);
            if (score <= bestScore) continue;
            best = next;
            bestScore = score;
        }

        return best;
    }

    // The land branch of the losing-army update in settle (src/mil.js).
    public static void RetreatLandArmy(State state, JsObject army, string battlefield)
    {
        ResetLosingArmy(army);
        var destination = LandRetreatDestination(state, army, battlefield);
        if (destination is not null)
        {
            army["loc"] = destination;
            return;
        }

        foreach (var unit in ((List<object?>)army["u"]!).Cast<JsObject>())
            unit["str"] = Num(unit.Get("str")) * .3;
    }

    private static void ResetLosingArmy(JsObject army)
    {
        army["path"] = new List<object?>();
        army["_lost"] = 1.0;
        army["dig"] = 0.0;
        army["bt"] = 0.0;
    }

    private static bool FriendlyLand(State state, string tag, string other)
    {
        if (tag == other) return true;
        var country = Helpers.C(state, tag);
        if (country is null) return false;
        if (((List<object?>)country["ally"]!).Contains(other)) return true;
        var partner = Helpers.C(state, other);
        return partner is not null && ((List<object?>)country["war"]!).Any(id =>
            War.WarSide(state, id, tag) == War.WarSide(state, id, other) &&
            ((List<object?>)partner["war"]!).Contains(id));
    }

    public static int? LandSupplyHops(State state, JsObject army)
    {
        var tag = Js.Str(army.Get("o"));
        var location = Js.Str(army.Get("loc"));
        var armies = BattleArray(state.G, "armies").Cast<JsObject>()
            .Where(other => BrigadeCount(other) > 0 && !Js.Truthy(other.Get("reb"))).ToArray();
        var enemies = armies.Where(other => !Js.Truthy(other.Get("naval")) &&
                War.Hostile(state, tag, Js.Str(other.Get("o"))))
            .Select(other => Js.Str(other.Get("loc"))).ToHashSet(StringComparer.Ordinal);
        var fleets = armies.Where(other => Js.Truthy(other.Get("naval"))).ToArray();
        var hostileStations = fleets.Where(fleet => War.Hostile(state, tag, Js.Str(fleet.Get("o"))) &&
                BattleArray(fleet, "path").Count == 0 && BattleUnits(fleet).Any(IsSupplyWarship))
            .Select(fleet => Js.Str(fleet.Get("loc"))).ToHashSet(StringComparer.Ordinal);

        int? coast = null;
        var seen = new HashSet<string>(StringComparer.Ordinal) { location };
        var queue = new Queue<(string Province, int Hops)>();
        queue.Enqueue((location, 0));
        while (queue.TryDequeue(out var current))
        {
            var province = Helpers.P(state, current.Province)!;
            var controller = province["ctl"] as string;
            if (!string.IsNullOrEmpty(controller) && FriendlyLand(state, tag, controller)) return current.Hops;
            if (coast is null && Js.Truthy(province.Get("sea")) && World.Map.SeaAdj[current.Province].Count > 0 &&
                !hostileStations.Contains(current.Province))
                coast = current.Hops;
            foreach (var next in World.Map.Adj[current.Province])
            {
                if (seen.Contains(next) || enemies.Contains(next) ||
                    !CanEnterLand(state, tag, Helpers.P(state, next)!)) continue;
                seen.Add(next);
                queue.Enqueue((next, current.Hops + 1));
            }
        }

        return coast is not null && CoastalSupplyOpen(state, tag, fleets) ? coast + 3 : null;
    }

    private static bool IsSupplyWarship(JsObject unit) => Js.Or0(BattleUnitDefinition(unit).Get("a")) > 0;

    private static bool CoastalSupplyOpen(State state, string tag, IEnumerable<JsObject> fleets)
    {
        var friendlyPower = 0.0;
        var hostilePower = 0.0;
        foreach (var fleetGroup in fleets.GroupBy(fleet => Js.Str(fleet.Get("o"))))
        {
            var owner = fleetGroup.Key;
            var country = Helpers.C(state, owner);
            var power = Helpers.Sum(fleetGroup.SelectMany(BattleUnits).Where(IsSupplyWarship), unit =>
                (BattleUnitStat(country, unit, true) + BattleUnitStat(country, unit, false)) *
                Num(unit.Get("str")) * (.4 + .6 * Num(unit.Get("org"))));
            if (FriendlyLand(state, tag, owner)) friendlyPower += power;
            else if (War.Hostile(state, tag, owner)) hostilePower += power;
        }

        return hostilePower <= friendlyPower * 2.5 + 10;
    }

    public static void ApplyLandCasualties(State state, string tag, double casualties)
    {
        var country = Helpers.C(state, tag);
        if (tag == "REB" || country is null || casualties <= 0) return;
        var population = ((JsObject)country["stat"]!).Get("pop");
        var divisor = Math.Max(100, (Js.Truthy(population) ? Num(population) : 1) * .004);
        country["we"] = Math.Min(100, Num(country.Get("we")) + casualties / divisor * 2);
        var soldiers = Helpers.ProvsOf(state, tag)
            .SelectMany(province => ((List<object?>)province["pops"]!).Cast<JsObject>())
            .Where(pop => Js.StrictEquals(pop.Get("t"), "SOL")).ToArray();
        var pool = soldiers.Sum(pop => Num(pop.Get("n")));
        if (pool <= 0) return;
        foreach (var pop in soldiers)
        {
            var count = Num(pop.Get("n"));
            pop["n"] = Math.Max(0, count - casualties * count / pool);
        }
    }

    private static double LandTerrainTime(JsObject province)
    {
        var terrain = (JsObject)((JsObject)Tables.Get("TERRAIN")!)[Js.Str(province.Get("t"))]!;
        var rail = 1 + .15 * Num(province.Get("rail")) + .06 * Projects.Bxl(province, "depot");
        return Num(terrain.Get("move")) / rail;
    }
}
