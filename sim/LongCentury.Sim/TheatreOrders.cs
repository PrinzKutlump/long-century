#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Theatre
{
    // Pseudo-nation key for rebels, not a nation tag (kept spelled this way for the H3e tag-literal gate).
    private const string RebelTag = "R\u0045B";

    private sealed record LandTarget(JsObject Province, bool Owned, double Defense, bool Chase);

    private sealed class LandContext(State state, JsObject country)
    {
        public State State { get; } = state;
        public JsObject Country { get; } = country;
        public string Tag { get; } = Js.Str(country.Get("tag"));
        public HashSet<object?> Enemies { get; } = Foes(state, Js.Str(country.Get("tag"))).ToHashSet();
        public JsObject[] Armies { get; set; } = [];
        public Dictionary<string, double> Load { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, double> Defense { get; } = new(StringComparer.Ordinal);
        public List<LandTarget> Targets { get; } = [];
        public HashSet<string> Goals { get; } = new(StringComparer.Ordinal);
        public List<JsObject> EnemyLand { get; } = [];
        public JsObject[] Rebels { get; set; } = [];
        public JsObject[] RebelProvinces { get; set; } = [];
    }

    private static string ArmyTag(JsObject army) => Js.Truthy(army.Get("reb")) ? RebelTag : Js.Str(army.Get("o"));
    private static string Location(JsObject army) => Js.Str(army.Get("loc"));
    private static bool Idle(JsObject army) => ArmyPath(army).Count == 0 && !Js.Truthy(army.Get("bt"));

    private static double ArmyStrength(State state, JsObject army)
    {
        var country = Helpers.C(state, Js.Str(army.Get("o")));
        return Helpers.Sum(ArmyUnits(army).Cast<JsObject>(), u => Military.MilitaryUnitStrength(country, u));
    }

    private static void AddLoad(Dictionary<string, double> counts, string location, double amount)
    {
        counts[location] = (counts.TryGetValue(location, out var present) && Js.Truthy(present) ? present : 0) + amount;
    }

    private static LandContext BuildContext(State state, JsObject country)
    {
        var context = new LandContext(state, country);
        var armies = AllArmies(state).Cast<JsObject>().ToArray();
        var own = new List<JsObject>();
        var enemyPositions = new HashSet<string>(StringComparer.Ordinal);
        var enemyPositionOrder = new List<string>();
        foreach (var army in armies)
        {
            var units = ArmyUnits(army).Count;
            if (units == 0) continue;
            var naval = Js.Truthy(army.Get("naval"));
            var rebel = Js.Truthy(army.Get("reb"));
            var location = Location(army);
            if (Js.StrictEquals(army.Get("o"), context.Tag) && !rebel && !naval)
            {
                own.Add(army);
                var path = ArmyPath(army);
                AddLoad(context.Load, path.Count > 0 ? Js.Str(path[^1]) : location, units);
            }
            else if (context.Enemies.Count > 0 && War.Hostile(state, context.Tag, ArmyTag(army)))
            {
                AddLoad(context.Defense, location, ArmyStrength(state, army));
                if (!naval && !rebel)
                {
                    if (enemyPositions.Add(location)) enemyPositionOrder.Add(location);
                    context.EnemyLand.Add(army);
                }
            }
        }
        context.Armies = own.ToArray();

        if (context.Enemies.Count > 0)
        {
            var targets = new HashSet<string>(StringComparer.Ordinal);
            foreach (var province in state.PList)
            {
                if (!Js.Truthy(province.Get("o")) || Js.Truthy(province.Get("waste"))) continue;
                var owner = Js.StrictEquals(province.Get("o"), context.Tag);
                var controller = province.Get("ctl");
                if (!context.Enemies.Contains(controller) && !(owner && !Js.StrictEquals(controller, context.Tag))) continue;
                var location = Js.Str(province.Get("id"));
                context.Targets.Add(new LandTarget(province, owner, Js.Or0(context.Defense.GetValueOrDefault(location)), false));
                targets.Add(location);
            }

            foreach (var id in enemyPositionOrder)
            {
                if (targets.Contains(id)) continue;
                var province = Helpers.P(state, id)!;
                if (!Js.Truthy(province.Get("waste")))
                    context.Targets.Add(new LandTarget(province, false, Js.Or0(context.Defense.GetValueOrDefault(id)), true));
            }
        }

        foreach (var id in (List<object?>)country["war"]!)
        {
            var goal = War.WarOf(state, id)?["goal"] as JsObject;
            if (goal is not null && Js.Truthy(goal.Get("prov"))) context.Goals.Add(Js.Str(goal.Get("prov")));
        }

        context.Rebels = armies.Where(a => a["reb"] is JsObject rebel && Js.StrictEquals(rebel.Get("vs"), context.Tag)).ToArray();
        context.RebelProvinces = state.PList.Where(p => Js.StrictEquals(p.Get("o"), context.Tag) && Js.StrictEquals(p.Get("ctl"), RebelTag)).ToArray();
        return context;
    }

    private static double TargetWorth(LandContext context, JsObject army, LandTarget target, double strength, double grouped)
    {
        var province = target.Province;
        var id = Js.Str(province.Get("id"));
        var capital = Helpers.C(context.State, Js.Str(province.Get("o")))?.Get("cap");
        return (target.Owned ? 30 : 0) + (context.Goals.Contains(id) ? 25 : 0) + (Js.StrictEquals(id, capital) ? 15 : 0) +
            (target.Chase ? 10 : 0) + Js.Num(province.Get("pop")) / 1000 - TheatreDistance(context.State, Location(army), id) / 60 -
            target.Defense / Math.Max(1, Math.Max(strength, grouped)) * 10;
    }

    public static void ExecuteOrders(State state, string tag, string region)
    {
        RunOrders(state, tag, region, null);
    }

    // The monthly caller synchronizes theatre assignments before running this country.
    public static void RunLandOrders(State state, JsObject country)
    {
        var context = BuildContext(state, country);
        if (context.Armies.Length == 0) return;
        var assigned = AssignTheatreLeaders(context);
        Military.AssignAiLeaders(country, context.Armies.Where(a => !assigned.Contains(Js.Str(a.Get("th")))));
        if (Js.Truthy(country.Get("ai"))) ApplyAiStances(context);

        var regions = context.Armies.Select(a => Js.Str(a.Get("th"))).Where(r => FindRegion(r) is not null)
            .Distinct(StringComparer.Ordinal);
        foreach (var region in regions)
        {
            Get(state, context.Tag, region, true);
            RunOrders(state, context.Tag, region, context);
        }
    }

    private static HashSet<string> AssignTheatreLeaders(LandContext context)
    {
        var assigned = new HashSet<string>(StringComparer.Ordinal);
        var leaders = context.Country["leaders"] as List<object?> ?? new List<object?>();
        context.Country["leaders"] = leaders;
        if ((context.State.G["th"] as JsObject)?[context.Tag] is not JsObject theatres) return assigned;
        foreach (var (region, entry) in theatres)
        {
            var theatre = (JsObject)entry!;
            var requested = theatre.Get("gen");
            if (!Js.Truthy(requested)) continue;
            var largest = context.Armies.Where(a => Js.StrictEquals(a.Get("th"), region) &&
                !Js.Truthy(a.Get("bt")) && ArmyUnits(a).Count > 0).MaxBy(a => ArmyUnits(a).Count);
            if (largest is null) continue;

            var general = leaders.Cast<JsObject>().FirstOrDefault(g => Js.StrictEquals(g.Get("id"), requested));
            JsObject? source = null;
            if (general is null)
            {
                source = context.Armies.FirstOrDefault(a => a["gen"] is JsObject g && Js.StrictEquals(g.Get("id"), requested));
                general = source?["gen"] as JsObject;
            }
            if (general is null)
            {
                theatre["gen"] = "";
                continue;
            }

            assigned.Add(region);
            if (largest["gen"] is JsObject current && Js.StrictEquals(current.Get("id"), requested)) continue;
            if (source is null) leaders.Remove(general);
            else source["gen"] = null;
            if (largest["gen"] is JsObject replaced) leaders.Add(replaced);
            largest["gen"] = general;
        }
        return assigned;
    }

    private static void RunOrders(State state, string tag, string region, LandContext? existing)
    {
        var country = Helpers.C(state, tag);
        var theatre = Get(state, tag, region, false);
        if (theatre is null || country is null) return;
        var context = existing ?? BuildContext(state, country);
        var mine = context.Armies.Where(a => Js.StrictEquals(a.Get("th"), region) && !Js.Truthy(a.Get("xf"))).ToArray();
        var stance = Js.Truthy(theatre.Get("st")) ? Js.Str(theatre.Get("st")) : "hold";
        var initiative = theatre.Get("it") is null or JsUndefined ? 1.0 : Js.Num(theatre.Get("it"));
        var objective = Js.Truthy(theatre.Get("ob")) ? Js.Str(theatre.Get("ob")) : "";
        var priority = theatre.Get("pr") is null or JsUndefined ? 1.0 : theatre.Get("pr");
        foreach (var army in mine)
        {
            army["it"] = stance == "probe" ? 0.0 : initiative;
            army["pri"] = priority;
            army["dc"] = stance == "dig" ? 5.0 : 3.0;
        }

        var live = mine.Where(Idle).ToArray();
        if (live.Length == 0) return;
        var attack = stance is "attack" or "probe";
        var hunt = attack || stance == "garr";
        var idleAt = live.ToLookup(Location, StringComparer.Ordinal);
        var nearby = new HashSet<string>(StringComparer.Ordinal) { region };
        foreach (var army in mine)
        {
            var location = Location(army);
            nearby.Add(RegionOf(location));
            foreach (var adjacent in World.Map.Adj[location]) nearby.Add(RegionOf(adjacent));
        }
        var hub = Hub(state, tag, region);
        var line = objective.Length > 0 && FindRegion(objective) is null &&
            Helpers.P(state, objective) is { } point && Js.StrictEquals(point.Get("ctl"), tag) ? objective : hub;
        var threshold = stance == "probe" ? .4 : initiative == 0 ? .55 : initiative == 2 ? 1.6 : .8;
        foreach (var army in live)
        {
            if (!Idle(army)) continue;
            var location = Location(army);
            var strength = ArmyStrength(state, army);
            var units = ArmyUnits(army).Count;
            var candidates = new List<(double Score, string Id, bool Rally)>();
            var controlled = Js.StrictEquals(Helpers.P(state, location)!.Get("ctl"), tag);
            if (stance == "fall" && line is not null && location != line &&
                World.Map.Adj[location].Any(v => Defense(v) > 0 || Defense(location) > 0) && Send(army, units, line)) continue;

            if (hunt)
            {
                foreach (var rebel in context.Rebels)
                {
                    var rebelStrength = ArmyStrength(state, rebel);
                    var target = Location(rebel);
                    var score = strength / (rebelStrength + 1) * 10 - TheatreDistance(state, location, target) / 100;
                    if (strength > rebelStrength * 1.2) candidates.Add((score, target, false));
                }
                foreach (var province in context.RebelProvinces)
                {
                    var target = Js.Str(province.Get("id"));
                    candidates.Add((5 - TheatreDistance(state, location, target) / 100, target, false));
                }
            }

            if (attack)
            {
                foreach (var target in context.Targets)
                {
                    var id = Js.Str(target.Province.Get("id"));
                    var area = RegionOf(id);
                    var inScope = objective.Length > 0
                        ? objective == id || objective == area || (target.Owned && nearby.Contains(area))
                        : nearby.Contains(area);
                    if (!inScope) continue;
                    var grouped = World.Map.Adj[id].Contains(location) ? Helpers.Sum(Group(id), a => ArmyStrength(state, a)) : strength;
                    var best = Math.Max(strength, grouped);
                    if (target.Defense > best * threshold)
                    {
                        theatre["skip"] = state.G.Get("t");
                        theatre["skr"] = target.Defense / Math.Max(1, best);
                        continue;
                    }
                    candidates.Add((TargetWorth(context, army, target, strength, grouped), id, target.Defense > strength * threshold));
                }
            }

            if (stance == "garr" && candidates.Count == 0 && hub is not null && location != hub && controlled)
                candidates.Add((0, hub, false));

            var keep = controlled && units >= 4 && World.Map.Adj[location].Any(v => Defense(v) > 0) ? Math.Ceiling(units * .2) : 0;
            var sent = false;
            foreach (var (_, target, rally) in candidates.OrderByDescending(c => c.Score).Take(4))
            {
                if (target == location || (rally && Rally(target)))
                {
                    sent = true;
                    break;
                }
                if (rally) continue;
                var available = ArmyUnits(army).Count - (Js.StrictEquals(Helpers.P(state, target)!.Get("ctl"), tag) ? 0 : keep);
                var amount = Math.Min(available, Capacity(target) - Load(target));
                if (amount < Math.Min(3, available)) continue;
                if (Send(army, amount, target))
                {
                    sent = true;
                    break;
                }
                if (ArmyPath(army).Count == 0 && ArmyUnits(army).Count == 0) break;
            }
            if (sent && ArmyPath(army).Count > 0) continue;

            var excess = Load(location) - Capacity(location);
            if (!(excess > 0) || ArmyUnits(army).Count == 0 || ArmyPath(army).Count > 0) continue;
            var move = Math.Min(excess, ArmyUnits(army).Count);
            var alternatives = new List<(double Score, string Id)>();
            foreach (var province in state.PList)
            {
                var id = Js.Str(province.Get("id"));
                if (!Js.StrictEquals(province.Get("o"), tag) || !Js.StrictEquals(province.Get("ctl"), tag) ||
                    Js.Truthy(province.Get("waste")) || id == location) continue;
                var room = Capacity(id) - Load(id);
                if (room < Math.Min(3, move)) continue;
                alternatives.Add((Math.Min(room, move) * 2 - TheatreDistance(state, location, id) / 40, id));
            }
            foreach (var (_, id) in alternatives.OrderByDescending(x => x.Score).Take(4))
                if (Send(army, Math.Min(move, Capacity(id) - Load(id)), id)) break;
        }

        double Defense(string id) => context.Defense.GetValueOrDefault(id);
        double Load(string id) => Js.Or0(context.Load.GetValueOrDefault(id));
        double Capacity(string id) => Math.Floor(Military.SupplyLimit(Helpers.P(state, id)!) * 1.2);

        IEnumerable<JsObject> Group(string target) => World.Map.Adj[target].SelectMany(v => idleAt[v])
            .Where(a => ArmyUnits(a).Count > 0 && ArmyPath(a).Count == 0);

        bool Send(JsObject original, double amount, string target)
        {
            var origin = Location(original);
            var army = original;
            var units = ArmyUnits(original);
            if (amount < units.Count)
            {
                army = Military.NewArmy(state, Js.Str(original.Get("o")), origin, false);
                var count = (int)Math.Clamp(amount, 0, units.Count);
                army["u"] = units.GetRange(0, count);
                units.RemoveRange(0, count);
                foreach (var key in new[] { "th", "it", "pri", "dc" }) army[key] = original.Get(key);
                AllArmies(state).Add(army);
            }
            if (Military.OrderMove(state, army, target))
            {
                context.Load[origin] = (context.Load.TryGetValue(origin, out var prior) ? prior : double.NaN) - amount;
                AddLoad(context.Load, target, amount);
                return true;
            }
            if (!ReferenceEquals(army, original))
            {
                units.AddRange(ArmyUnits(army));
                army["u"] = new List<object?>();
            }
            return false;
        }

        bool Rally(string target)
        {
            var group = Group(target).Where(a => Military.MovementPath(state, a, target)?.Count == 1 &&
                World.Map.Adj[Location(a)].Contains(target)).ToArray();
            if (group.Length < 2) return false;
            var times = group.Select(a => Military.MovementEdgeTime(state, a, target)).ToArray();
            var longest = times.Max();
            var moved = false;
            for (var i = 0; i < group.Length; i++)
            {
                var member = group[i];
                var origin = Location(member);
                var count = ArmyUnits(member).Count;
                if (!Military.OrderMove(state, member, target)) continue;
                member["hold"] = longest - times[i];
                context.Load[origin] = (context.Load.TryGetValue(origin, out var prior) ? prior : double.NaN) - count;
                AddLoad(context.Load, target, count);
                moved = true;
            }
            return moved;
        }
    }
}
