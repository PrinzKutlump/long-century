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

    // O19 (#2201): World.Map.Adj also holds steps over open water (the province shapes face each other across a sea).
    // An army may not walk those, either way round; a pair with a sea lane is crossed with transports instead. This is
    // a list of its own, not RAIL_GAPS (RailAdj), which also holds real land borders. Key: the two codes in ordinal
    // order joined by '|'.
    private static readonly HashSet<string> OpenWaterSteps = new(StringComparer.Ordinal)
    {
        "ADD|YEM", // Abyssinia to Yemen: Red Sea
        "ALG|AND", // Algiers to Andalusia: Mediterranean
        "AND|MOR", // Andalusia to Morocco: Strait of Gibraltar
        "ATH|CAI", // Greece to Lower Egypt: Mediterranean
        "ATH|TRP", // Greece to Tripolitania: Mediterranean
        "BKH|TIF", // Transoxiana to the Caucasus: Caspian Sea
        "COP|NOR", // Denmark to Norway: Skagerrak
        "COP|STO", // Denmark to Sweden: Øresund
        "ERZ|ODE", // Armenia & Pontus to New Russia: Black Sea
        "JIN|SEO", // Shandong to Korea: Yellow Sea
        "KHA|MEC", // The Sudan to the Hejaz: Red Sea
        "MOG|YEM", // The Horn to Yemen: Bab el-Mandeb
        "MUS|SHI", // Oman to Southern Persia: Strait of Hormuz
        "MUS|SND", // Oman to Sindh: Arabian Sea
    };

    /// <summary>True when armies may step from a to b by land: they are Adj neighbours and not across open water.</summary>
    internal static bool ArmyLandLink(string a, string b) =>
        World.Map.Adj[a].Contains(b) &&
        !OpenWaterSteps.Contains(string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a);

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
                    if (!ArmyLandLink(current, next)) continue;
                    var province = Helpers.P(state, next)!;
                    if (landOnly && (visited.Contains(next) || !CanEnterLand(state, tag, province, rebellionTarget))) continue;
                    var overcrowding = next != destination && units > SupplyLimit(province) * 1.5 ? 1.5 : 0;
                    Visit(next, LandTerrainTime(province) + overcrowding);
                }
            }

            if (!landOnly && Js.Truthy(Helpers.P(state, current)!.Get("sea")) &&
                (naval || ignoreCapacity || embarked || PortCapacity(armies, tag, current, army) >= units - .01))
            {
                foreach (var (next, months) in state.SeaAdj[current])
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
            if (landOnly && !ArmyLandLink(location, next)) continue;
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
            if (landOnly ? ArmyLandLink(next, following) : PrepareMovementLeg(state, army))
                army["eta"] = landOnly ? LandEdgeTime(state, army, following) : MovementEdgeTime(state, army, following);
            if (BattleArray(army, "path").Count > 0 && armies.Any(other => Js.StrictEquals(other.Get("loc"), next) &&
                Js.Truthy(other.Get("naval")) == naval && ((List<object?>)other["u"]!).Count > 0 &&
                War.Hostile(state, LandArmyTag(army), LandArmyTag(other))))
                army["path"] = new List<object?>();
        }
    }

    private static string LandArmyTag(JsObject army) =>
        Js.Truthy(army.Get("reb")) ? NationTags.Rebels : Js.Str(army.Get("o"));

    public static string? LandRetreatDestination(State state, JsObject army, string from)
    {
        var tag = LandArmyTag(army);
        var armies = ((List<object?>)state.G["armies"]!).Cast<JsObject>();
        string? best = null;
        var bestScore = -1e9;
        foreach (var next in World.Map.Adj[from])
        {
            if (!ArmyLandLink(from, next)) continue; // O19: never retreat over open water, and before any rng draw.
            var province = Helpers.P(state, next)!;
            if (Js.Truthy(province.Get("waste"))) continue;
            var controller = province["ctl"] as string ?? "";
            if (Js.Truthy(army.Get("reb")) ? controller != NationTags.Rebels : !FriendlyLand(state, tag, controller)) continue;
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

    internal static bool FriendlyLand(State state, string tag, string other)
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

    public static int? LandSupplyHops(State state, JsObject army) =>
        LandSupplyHops(state, army, new SupplySnapshot(state));

    private static int? LandSupplyHops(State state, JsObject army, SupplySnapshot snapshot)
    {
        var tag = Js.Str(army.Get("o"));
        var location = Js.Str(army.Get("loc"));
        var key = tag + location;
        if (snapshot.Hops.TryGetValue(key, out var cached)) return cached;

        int? coast = null;
        var seen = new HashSet<string>(StringComparer.Ordinal) { location };
        var queue = new Queue<(string Province, int Hops)>();
        queue.Enqueue((location, 0));
        while (queue.TryDequeue(out var current))
        {
            var province = Helpers.P(state, current.Province)!;
            var controller = province["ctl"] as string;
            if (!string.IsNullOrEmpty(controller) && FriendlyLand(state, tag, controller)) return snapshot.Hops[key] = current.Hops;
            if (coast is null && Js.Truthy(province.Get("sea")) && state.SeaAdj[current.Province].Count > 0 &&
                !HostileSupplyPosition(state, tag, snapshot.NavalAt, current.Province))
                coast = current.Hops;
            foreach (var next in World.Map.Adj[current.Province])
            {
                if (seen.Contains(next) || !ArmyLandLink(current.Province, next) ||
                    !CanEnterLand(state, tag, Helpers.P(state, next)!) ||
                    HostileSupplyPosition(state, tag, snapshot.LandAt, next)) continue;
                seen.Add(next);
                queue.Enqueue((next, current.Hops + 1));
            }
        }

        return snapshot.Hops[key] = coast is not null && CoastalSupplyOpen(state, tag, snapshot.NavalPower) ? coast + 3 : null;
    }

    internal static bool IsWarship(JsObject unit) => Js.Or0(BattleUnitDefinition(unit).Get("a")) > 0;

    private static bool HostileSupplyPosition(State state, string tag, Dictionary<string, List<string>> positions, string id) =>
        positions.TryGetValue(id, out var owners) && owners.Any(owner => War.Hostile(state, tag, owner));

    private static bool CoastalSupplyOpen(State state, string tag, JsObject navalPower)
    {
        var friendlyPower = 0.0;
        var hostilePower = 0.0;
        foreach (var (owner, value) in navalPower)
        {
            var power = Num(value);
            if (FriendlyLand(state, tag, owner)) friendlyPower += power;
            else if (War.Hostile(state, tag, owner)) hostilePower += power;
        }

        return hostilePower <= friendlyPower * 2.5 + 10;
    }

    public static void ApplyLandCasualties(State state, string tag, double casualties)
    {
        var country = Helpers.C(state, tag);
        if (tag == NationTags.Rebels || country is null || casualties <= 0) return;
        var population = ((JsObject)country["stat"]!).Get("pop");
        var divisor = Math.Max(100, (Js.Truthy(population) ? Num(population) : 1) * .004);
        country["we"] = Math.Min(100, Num(country.Get("we")) + casualties / divisor * 2);
        var soldiers = Helpers.ProvsOf(state, tag)
            .SelectMany(province => ((List<object?>)province["pops"]!).Cast<JsObject>())
            .Where(pop => Js.StrictEquals(pop.Get("t"), NationTags.SolPop)).ToArray();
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
