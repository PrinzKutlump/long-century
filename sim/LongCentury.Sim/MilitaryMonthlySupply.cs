#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Military
{
    // The post-movement, post-battle _SL snapshot is shared by every army in the supply pass.
    private sealed class SupplySnapshot
    {
        public readonly Dictionary<string, double> LandLoad = new(StringComparer.Ordinal);
        public readonly Dictionary<string, List<string>> LandAt = new(StringComparer.Ordinal);
        public readonly Dictionary<string, List<string>> NavalAt = new(StringComparer.Ordinal);
        public readonly JsObject NavalPower = new();
        public readonly Dictionary<string, int?> Hops = new(StringComparer.Ordinal);
        public readonly Dictionary<string, HashSet<string>> Coal = new(StringComparer.Ordinal);

        public SupplySnapshot(State state)
        {
            var armies = BattleArray(state.G, "armies").Cast<JsObject>()
                .Where(a => BrigadeCount(a) > 0 && !Js.Truthy(a.Get("reb"))).ToArray();
            var fleets = armies.Where(a => Js.Truthy(a.Get("naval"))).ToLookup(a => Js.Str(a.Get("o")));
            foreach (var army in armies)
            {
                var owner = Js.Str(army.Get("o"));
                var location = Js.Str(army.Get("loc"));
                if (Js.Truthy(army.Get("naval")))
                {
                    if (BattleUnits(army).Any(IsWarship) && BattleArray(army, "path").Count == 0)
                        Add(NavalAt, location, owner);
                    if (!NavalPower.ContainsKey(owner))
                    {
                        var country = Helpers.C(state, owner);
                        NavalPower[owner] = Helpers.Sum(fleets[owner].SelectMany(BattleUnits).Where(IsWarship),
                            unit => MilitaryUnitStrength(country, unit));
                    }
                }
                else
                {
                    var key = owner + location;
                    LandLoad[key] = LandLoad.GetValueOrDefault(key) + BrigadeCount(army);
                    Add(LandAt, location, owner);
                }
            }
        }

        private static void Add(Dictionary<string, List<string>> locations, string location, string owner)
        {
            if (!locations.TryGetValue(location, out var owners)) locations[location] = owners = [];
            owners.Add(owner);
        }
    }

    private static readonly string[] LandSupplyGoods = ["arms", "ammo", "canned"];
    private static readonly string[] NavalSupplyGoods = ["timber"];

    private static void ApplyMonthlySupply(State state)
    {
        var snapshot = new SupplySnapshot(state);
        var steamships = Tables.List("STEAMW");
        var priorities = Tables.List("PRI_REC");
        var terrain = (JsObject)Tables.Get("TERRAIN");
        foreach (var army in BattleArray(state.G, "armies").Cast<JsObject>())
        {
            var units = BattleArray(army, "u");
            if (units.Count == 0) continue;
            var owner = Js.Str(army.Get("o"));
            var location = Js.Str(army.Get("loc"));
            var country = Helpers.C(state, owner);
            var province = Helpers.P(state, location)!;
            var naval = Js.Truthy(army.Get("naval"));
            var rebel = Js.Truthy(army.Get("reb"));
            var priority = army["pri"];

            var provision = .7;
            if (country?["fill"] is JsObject fill)
            {
                provision = 1;
                foreach (var good in naval ? NavalSupplyGoods : LandSupplyGoods)
                    if (naval || Investment.GoodOk(country, good))
                        provision = Math.Min(provision, Num(fill[good] ?? 1.0));
            }

            var supply = provision;
            if (!naval && !rebel && country is not null)
            {
                var hops = LandSupplyHops(state, army, snapshot);
                supply = 1 - (1 - provision) * Math.Min(1, (hops ?? 9) / 4.0);
                army["cut"] = hops is not null ? 0.0 : Js.Or0(army.Get("cut")) + 1;
            }
            if (!naval && !rebel && priority is not null && !Js.StrictEquals(priority, 1.0))
                supply = Helpers.Clamp(supply + (Num(priority) - 1) * .08, 0, 1);

            var number = naval ? 0 : snapshot.LandLoad.GetValueOrDefault(owner + location);
            var over = naval ? 0 : Math.Max(0, number - SupplyLimit(province, terrain)) / Math.Max(1, number);
            over *= Num(army.Get("dc")) > 3 ? .6 : 1;
            var farFromCoal = naval && !rebel && country is not null &&
                BattleUnits(army).Any(u => steamships.Contains(u.Get("k"))) && !CoalZones(state, snapshot, owner).Contains(location);
            var fought = Js.Truthy(army.Get("_fought"));
            var cut = Js.Truthy(army.Get("cut"));
            // Army-level terms are the same for every unit, so they are computed once, in the original operation order.
            var recovering = !fought && !cut;
            var funding = recovering ? (country is null ? .8 : .5 + .5 * Num(MoneyRules.Spending(state, country).Get("mil"))) : 0;
            var orgGain = .12 * (.4 + .6 * supply) * funding;
            var captured = country is not null && !rebel && !cut && !fought && Js.StrictEquals(province.Get("ctl"), owner);
            var dock = captured && naval ? .06 * Projects.Bxl(province, "dock") : 0;
            var factor = 1.0;
            if (captured && !naval && priority is not null)
                factor = JsObject.IsArrayIndex(Js.Str(priority), out var i) && i < priorities.Count ? Num(priorities[(int)i]) : double.NaN;
            var strGain = country is not null && MoneyRules.Broke(state, country) ? 0 : (.05 + dock) * supply * factor;
            var cutCap = cut ? Math.Max(0, 1 - Num(army.Get("cut")) / 3) : 0;
            foreach (var unit in units.Cast<JsObject>())
            {
                if (recovering)
                {
                    var coal = farFromCoal && steamships.Contains(unit.Get("k")) ? .5 : 1;
                    unit["org"] = Math.Min(1, Num(unit.Get("org")) + orgGain * coal);
                }
                if (captured)
                    unit["str"] = Math.Min(1, Num(unit.Get("str")) + strGain);
                if (over > 0) unit["str"] = Num(unit.Get("str")) - .1 * over;
                if (rebel) unit["str"] = Num(unit.Get("str")) - .01;
                if (cut) unit["org"] = Math.Min(Num(unit.Get("org")), cutCap);
            }

            if (Num(army.Get("cut")) > 3)
            {
                var foe = SurrenderFoe(state, country, owner);
                if (foe is not null) LandWarScore(state, foe, owner, Helpers.Clamp(units.Count * .6, 1, 8));
                var player = state.G.Get("player");
                var ourArmy = Js.StrictEquals(owner, player);
                if (ourArmy || Js.StrictEquals(foe, player))
                {
                    var name = Js.Str(province.Get("n"));
                    Money.Msg(state, "war", ourArmy ? $"Our army at {name} is cut off and surrenders." :
                        $"{BattleNationName(state, owner)} army at {name} is cut off and surrenders to us.");
                }
                units = [];
            }
            army["u"] = units.Where(u => Num(((JsObject)u!).Get("str")) > .08).ToList();
        }
    }

    private static double SupplyLimit(JsObject province, JsObject terrain)
    {
        var type = (JsObject)terrain[Js.Str(province.Get("t"))]!;
        var capacity = type.Get("sup");
        return (Js.Truthy(capacity) ? Num(capacity) : 6) +
            Num(province.Get("rail")) * 3 + Num(province.Get("fort")) * 2 + Projects.Bxl(province, "depot") * 2;
    }

    // coalZones: expansion shares the visited set of earlier ports, in province order.
    private static HashSet<string> CoalZones(State state, SupplySnapshot snapshot, string tag)
    {
        if (snapshot.Coal.TryGetValue(tag, out var cached)) return cached;
        var zones = new HashSet<string>(StringComparer.Ordinal);
        foreach (var province in state.PList)
        {
            if (!Js.Truthy(province.Get("sea")) || !Js.Truthy(province.Get("o"))) continue;
            var controller = province["ctl"] as string ?? "";
            if (!FriendlyLand(state, tag, controller)) continue;
            var level = Projects.Bxl(province, "coal");
            var radius = Js.Truthy(level) ? 1 + level : Js.Or0(province.Get("port")) >= 2 ? 1 : 0;
            var id = Js.Str(province.Get("id"));
            zones.Add(id);
            var front = new List<string> { id };
            for (var hops = 1; hops <= radius && front.Count > 0; hops++)
            {
                var next = new List<string>();
                foreach (var port in front)
                    foreach (var (neighbor, _) in World.Map.SeaAdj[port])
                        if (zones.Add(neighbor)) next.Add(neighbor);
                front = next;
            }
        }
        return snapshot.Coal[tag] = zones;
    }

    // foeOf: the first living opponent in the country's war list.
    private static string? SurrenderFoe(State state, JsObject? country, string tag)
    {
        if (country is null) return null;
        foreach (var id in BattleArray(country, "war"))
        {
            var war = War.WarOf(state, id);
            if (war is null) continue;
            foreach (var opponent in BattleArray(war, War.WarSide(state, id, tag) == 1 ? "def" : "att"))
            {
                var enemy = Js.Str(opponent);
                if (Helpers.C(state, enemy) is JsObject opposing && Js.Truthy(opposing.Get("alive"))) return enemy;
            }
        }
        return null;
    }
}
