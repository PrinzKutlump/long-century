#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Theatre
{
    private sealed record FrontForce(double Strength, double Brigades, double Cavalry, double Artillery, double Dig, JsObject? General)
    {
        public double Fog => (Brigades == 0 ? 0 : Cavalry / Brigades) switch { >= .12 => .08, >= .06 => .14, _ => .2 };
        public double CavalryFactor => 1 + Math.Min(.12, Cavalry / Math.Max(1, Brigades) * .6);
    }

    private sealed class FrontEvaluation(LandContext context, string region)
    {
        private readonly Dictionary<string, FrontForce> opponents = new(StringComparer.Ordinal);
        private readonly JsObject[] own = context.Armies.Where(a => Js.StrictEquals(a.Get("th"), region)).ToArray();
        private FrontForce? ownForce;
        private double? ownTerrain;
        public FrontForce Own => ownForce ??= SummarizeForce(context.State, own);

        public FrontForce Enemy(string area)
        {
            if (!opponents.TryGetValue(area, out var force))
                opponents[area] = force = SummarizeForce(context.State, context.EnemyLand.Where(a => RegionOf(Location(a)) == area));
            return force;
        }

        public JsObject Calculate(string enemyRegion, bool attacking, JsObject? stance, double share, double bonusDig)
        {
            var ours = Own;
            var enemy = Enemy(enemyRegion);
            var intensity = stance?["it"] is { } value ? Js.Num(value) : 1;
            var fog = ours.Fog;
            var estimate = 1 + (FrontHash(context.Tag + region + enemyRegion + Js.Str(context.State.G.Get("t"))) * 2 - 1) * fog;
            var enemyStrength = enemy.Strength * estimate;
            var enemyBrigades = enemy.Brigades * estimate;
            double GeneralFactor(FrontForce force, string key) => 1 + .08 * (force.General is null ? 0 : Js.Num(force.General.Get(key)));
            double ratio;
            double terrain;
            if (attacking)
            {
                var positions = context.EnemyLand.Select(Location).Where(id => RegionOf(id) == enemyRegion).Distinct().ToArray();
                if (positions.Length == 0)
                    positions = RegionProvinces(enemyRegion).Where(id => IsFrontTarget(context, Helpers.P(context.State, id)!)).ToArray();
                terrain = FrontTerrain(context.State, positions);
                var breach = Math.Min(.7, ours.Artillery / Math.Max(1, ours.Brigades) * 2.2);
                ratio = ours.Strength * share * GeneralFactor(ours, "atk") * ours.CavalryFactor * (1 + (intensity - 1) * .1) /
                    Math.Max(.01, enemyStrength * 1.08 * (1 + .22 * terrain * (1 - breach * .5)) *
                        (1 + .1 * enemy.Dig * (1 - breach)) * GeneralFactor(enemy, "def"));
            }
            else
            {
                terrain = ownTerrain ??= FrontTerrain(context.State, own.Select(Location).Distinct().ToArray());
                var breach = Math.Min(.7, enemy.Artillery / Math.Max(1, enemy.Brigades) * 2.2);
                ratio = ours.Strength * share * 1.08 * (1 + .22 * terrain * (1 - breach * .5)) *
                    (1 + .1 * Math.Max(ours.Dig, bonusDig) * (1 - breach)) * GeneralFactor(ours, "def") * (1 + (intensity - 1) * .1) /
                    Math.Max(.01, enemyStrength * GeneralFactor(enemy, "atk") * enemy.CavalryFactor);
            }

            ratio = Helpers.Clamp(ratio, .05, 40);
            var odds = Helpers.Clamp(1 / (1 + Js.Pow(ratio, -6)), .03, .97);
            var engaged = Math.Min(ours.Brigades * share, enemyBrigades);
            var baseLoss = 2 + engaged / 8;
            var scale = Math.Sqrt(Math.Max(.2, engaged / 8));
            return new JsObject
            {
                ["E"] = enemyRegion, ["mode"] = attacking ? "att" : "def", ["odds"] = odds, ["ratio"] = ratio,
                ["lo"] = baseLoss * (.12 + .2 * (1 - odds)) * scale * (1 + (intensity - 1) * .18) * (attacking ? 1 : .85),
                ["lt"] = baseLoss * (.12 + .2 * odds) * scale, ["terr"] = terrain, ["fog"] = fog,
                ["ours"] = ours.Brigades, ["theirs"] = enemyBrigades, ["seen"] = enemy.Brigades > .05,
            };
        }
    }

    private static FrontForce SummarizeForce(State state, IEnumerable<JsObject> armies)
    {
        var strength = 0.0;
        var brigades = 0.0;
        var cavalry = 0.0;
        var artillery = 0.0;
        var dig = 0.0;
        var unitCount = 0;
        var largest = -1;
        JsObject? general = null;
        foreach (var army in armies)
        {
            strength += ArmyStrength(state, army);
            var units = ArmyUnits(army);
            foreach (var unit in units.Cast<JsObject>())
            {
                var size = Js.Num(unit.Get("str"));
                brigades += size;
                if (BrigadeKind(unit) == "cav") cavalry += size;
                else if (BrigadeKind(unit) == "art") artillery += size;
            }
            dig += Js.Or0(army.Get("dig")) * units.Count;
            unitCount += units.Count;
            if (units.Count > largest)
            {
                largest = units.Count;
                general = army["gen"] as JsObject;
            }
        }
        return new FrontForce(strength, brigades, cavalry, artillery, unitCount > 0 ? dig / unitCount : 0, general);
    }

    private static double FrontHash(string text)
    {
        var value = 2166136261u;
        foreach (var character in text) value = unchecked((value ^ character) * 16777619);
        value ^= value >> 13;
        value = unchecked(value * 1274126177);
        value ^= value >> 16;
        return value / 4294967296.0;
    }

    private static double FrontTerrain(State state, string[] positions)
    {
        if (positions.Length == 0) return 0;
        var terrain = (JsObject)Tables.Get("TERRAIN");
        return Helpers.Sum(positions, id =>
        {
            var province = Helpers.P(state, id)!;
            var type = (JsObject)terrain[Js.Str(province.Get("t"))]!;
            return Js.Num(type.Get("def")) + Js.Num(province.Get("fort")) * .5;
        }) / positions.Length;
    }

    private static bool IsFrontTarget(LandContext context, JsObject province) =>
        context.Enemies.Contains(province.Get("ctl")) ||
        (Js.StrictEquals(province.Get("o"), context.Tag) && !Js.StrictEquals(province.Get("ctl"), context.Tag));

    private static double FrontProvinceValue(LandContext context, JsObject province)
    {
        var id = Js.Str(province.Get("id"));
        var owner = Helpers.C(context.State, Js.Str(province.Get("o")));
        return Js.Num(province.Get("pop")) / 1000 + 3 +
            (Js.StrictEquals(province.Get("o"), context.Tag) && !Js.StrictEquals(province.Get("ctl"), context.Tag) ? 30 : 0) +
            (context.Goals.Contains(id) ? 25 : 0) + (Js.StrictEquals(id, owner?.Get("cap")) ? 15 : 0);
    }

    /// <summary>thEval: estimate the theatre's attacks and ways to defend threatened ground.</summary>
    public static JsObject Evaluate(State state, string tag, string region) =>
        Evaluate(BuildContext(state, Helpers.C(state, tag)!), region, out _);

    private static JsObject Evaluate(LandContext context, string region, out FrontEvaluation calculation)
    {
        var state = context.State;
        var tag = context.Tag;
        var front = new FrontEvaluation(context, region);
        calculation = front;
        var stance = Get(state, tag, region, false);
        var provinces = RegionProvinces(region);
        var defended = provinces.Where(id =>
        {
            var p = Helpers.P(state, id)!;
            return Js.StrictEquals(p.Get("ctl"), tag) && !Js.Truthy(p.Get("waste"));
        }).ToArray();
        var nearby = defended.ToHashSet();
        foreach (var a in context.Armies)
            if (Js.StrictEquals(a.Get("th"), region)) nearby.Add(Location(a));
        var enemyPositions = context.EnemyLand.Select(Location).ToHashSet();
        var values = new JsObject();
        foreach (var id in defended)
        {
            string? threat = enemyPositions.Contains(id) ? region : null;
            foreach (var neighbor in World.Map.Adj[id])
            {
                var p = Helpers.P(state, neighbor)!;
                if (!Js.Truthy(p.Get("waste")) && (enemyPositions.Contains(neighbor) || context.Enemies.Contains(p.Get("ctl"))))
                    threat ??= RegionOf(neighbor);
            }
            if (threat is not null) values[threat] = Js.Or0(values.Get(threat)) + FrontProvinceValue(context, Helpers.P(state, id)!);
        }

        var threats = values.Keys.ToArray();
        var weightTotal = Helpers.Sum(threats, area => front.Enemy(area).Strength + .5);
        if (!Js.Truthy(weightTotal)) weightTotal = 1;
        var totalGround = Helpers.Sum(threats, area => Js.Num(values.Get(area)));
        double Share(string enemy) => (front.Enemy(enemy).Strength + .5) / weightTotal;
        JsObject Defend(double bonusDig)
        {
            var value = 0.0;
            var lost = 0.0;
            var inflicted = 0.0;
            var weightedOdds = 0.0;
            foreach (var enemy in threats)
            {
                var option = front.Calculate(enemy, false, stance, Share(enemy), bonusDig);
                var odds = Js.Num(option.Get("odds"));
                var ground = Js.Num(values.Get(enemy));
                value -= (1 - odds) * ground;
                lost += Js.Num(option.Get("lo"));
                inflicted += Js.Num(option.Get("lt"));
                weightedOdds += odds * ground;
            }
            return new JsObject
            {
                ["ev"] = value - lost * 2 + inflicted, ["lo"] = lost, ["lt"] = inflicted,
                ["odds"] = Js.Truthy(totalGround) ? weightedOdds / totalGround : 1.0,
            };
        }

        var dig = Defend(3);
        var hold = Defend(0);
        var digLost = Js.Num(dig.Get("lo"));
        var digInflicted = Js.Num(dig.Get("lt"));
        var fall = new JsObject
        {
            ["ev"] = -.55 * totalGround - digLost * .8 + digInflicted * .5,
            ["lo"] = digLost * .4, ["lt"] = digInflicted * .5, ["odds"] = 0.0,
        };

        var candidates = threats.ToList();
        foreach (var objective in Objectives(state, tag, region, "attack").Cast<List<object?>>())
        {
            var target = Js.Str(objective[0]);
            var enemy = FindRegion(target) is not null ? target : RegionOf(target);
            if (enemy != "undefined" && !candidates.Contains(enemy)) candidates.Add(enemy);
            if (candidates.Count >= 5) break;
        }
        var hub = Hub(state, tag, region) ?? provinces.First();
        var attacks = new List<JsObject>();
        foreach (var enemy in candidates)
        {
            var targets = RegionProvinces(enemy).Select(id => Helpers.P(state, id)!)
                .Where(p => !Js.Truthy(p.Get("waste")) && IsFrontTarget(context, p)).ToList();
            if (targets.Count == 0) continue;
            var adjacent = targets.Where(p => World.Map.Adj[Js.Str(p.Get("id"))].Any(nearby.Contains)).ToList();
            if (adjacent.Count == 0)
            {
                World.JsSort(targets, (a, b) => TheatreDistance(state, hub, Js.Str(a.Get("id"))) - TheatreDistance(state, hub, Js.Str(b.Get("id"))));
                adjacent = targets.Take(2).ToList();
            }
            var groundValues = adjacent.Select(p => FrontProvinceValue(context, p)).ToList();
            World.JsSort(groundValues, (a, b) => b - a);
            var ground = Helpers.Sum(groundValues.Take(3), v => v);
            var option = front.Calculate(enemy, true, stance, threats.Length > 0 ? .8 : 1, 0);
            var rest = 0.0;
            var lossRest = 0.0;
            foreach (var other in threats)
            {
                if (other == enemy) continue;
                var defense = front.Calculate(other, false, stance, .2 * Share(other), 0);
                rest -= (1 - Js.Num(defense.Get("odds"))) * Js.Num(values.Get(other));
                lossRest += Js.Num(defense.Get("lo"));
            }
            var odds = Js.Num(option.Get("odds"));
            option["st"] = "attack";
            option["ob"] = enemy;
            option["Va"] = ground;
            option["ev"] = odds * ground - (1 - odds) * .6 * ground - Js.Num(option.Get("lo")) * 2 + Js.Num(option.Get("lt")) + rest - lossRest * 2;
            attacks.Add(option);
        }

        World.JsSort(attacks, (a, b) => Js.Num(b.Get("ev")) - Js.Num(a.Get("ev")));
        dig["st"] = "dig";
        dig["ob"] = "";
        fall["st"] = "fall";
        fall["ob"] = "";
        JsObject? best = null;
        if (attacks.Count > 0 || threats.Length > 0)
            foreach (var option in attacks.Take(3).Append(dig).Append(fall))
                if (best is null || Js.Num(option.Get("ev")) > Js.Num(best.Get("ev")) + (Js.StrictEquals(option.Get("st"), "attack") ? -.01 : .01))
                    best = option;
        return new JsObject
        {
            ["att"] = attacks.Cast<object?>().ToList(), ["dig"] = dig, ["hold"] = hold, ["fall"] = fall,
            ["best"] = best, ["Ds"] = threats.Cast<object?>().ToList(), ["Vh"] = values, ["totH"] = totalGround,
        };
    }

    /// <summary>thAdvice: report the best stance and its alternatives.</summary>
    public static JsObject? Advice(State state, string tag, string region)
    {
        var evaluation = Evaluate(BuildContext(state, Helpers.C(state, tag)!), region, out var calculation);
        if (evaluation["best"] is not JsObject best) return null;
        var attacks = ((List<object?>)evaluation["att"]!).Cast<JsObject>().ToArray();
        var threats = (List<object?>)evaluation["Ds"]!;
        var rows = new List<object?>();
        static string Percent(object? v) => Js.Str(Helpers.Round(Js.Num(v) * 100)) + "%";
        static string Number(object? v)
        {
            var rounded = Helpers.Round(Js.Num(v) * 10) / 10;
            return Js.Str(rounded >= 10 ? Helpers.Round(rounded) : rounded);
        }
        static string Brigades(object? v)
        {
            var count = Number(v);
            return count + (count == "1" ? " brigade" : " brigades");
        }

        foreach (var attack in attacks.Take(2))
        {
            var target = Js.Str(FindRegion(attack.Get("ob"))!.Get("n"));
            if (target.StartsWith("The ", StringComparison.Ordinal)) target = "the " + target[4..];
            rows.Add(new JsObject
            {
                ["st"] = "attack", ["ob"] = attack.Get("ob"), ["odds"] = attack.Get("odds"), ["lo"] = attack.Get("lo"), ["lt"] = attack.Get("lt"),
                ["txt"] = $"Attack in {target}: odds of taking ground {Percent(attack.Get("odds"))}, expected losses {Brigades(attack.Get("lo"))} over three months (theirs {Number(attack.Get("lt"))})",
                ["ev"] = attack.Get("ev"),
            });
        }
        if (threats.Count > 0)
        {
            var dig = (JsObject)evaluation["dig"]!;
            var fall = (JsObject)evaluation["fall"]!;
            rows.Add(new JsObject
            {
                ["st"] = "dig", ["odds"] = dig.Get("odds"), ["lo"] = dig.Get("lo"), ["lt"] = dig.Get("lt"),
                ["txt"] = $"Dig in: odds of holding {Percent(dig.Get("odds"))}, expected losses {Brigades(dig.Get("lo"))} over three months (theirs {Number(dig.Get("lt"))})",
                ["ev"] = dig.Get("ev"),
            });
            rows.Add(new JsObject
            {
                ["st"] = "fall", ["odds"] = null, ["lo"] = fall.Get("lo"), ["lt"] = fall.Get("lt"),
                ["txt"] = $"Fall back: gives up ground, but losses fall to about {Brigades(fall.Get("lo"))}", ["ev"] = fall.Get("ev"),
            });
        }
        return new JsObject { ["best"] = best, ["rows"] = rows, ["fog"] = calculation.Own.Fog, ["E"] = evaluation };
    }

    /// <summary>aiStances: update the country's land stances and transfer spare brigades when needed.</summary>
    public static void ApplyAiStances(State state, JsObject country) => ApplyAiStances(BuildContext(state, country));

    private static void ApplyAiStances(LandContext context)
    {
        var state = context.State;
        var tag = context.Tag;
        var capital = Js.Str(context.Country.Get("cap"));
        var home = RegionOf(capital);
        var regions = context.Armies.Select(a => a.Get("th")).Where(a => FindRegion(a) is not null).Select(Js.Str).Distinct().ToArray();
        if (context.Enemies.Count == 0)
        {
            var rebellion = context.Rebels.Length > 0 || context.RebelProvinces.Length > 0;
            foreach (var region in regions)
            {
                var order = Get(state, tag, region, true)!;
                order["st"] = rebellion ? "garr" : "hold";
                order["ob"] = "";
                order["it"] = 1.0;
            }
            var province = Helpers.P(state, capital)!;
            if (!rebellion && Js.StrictEquals(province.Get("o"), tag) && Js.StrictEquals(province.Get("ctl"), tag))
                foreach (var region in regions)
                    if (region != home && context.Armies.Any(a => Js.StrictEquals(a.Get("th"), region) &&
                            !Js.Truthy(a.Get("xf")) && !Js.StrictEquals(a.Get("loc"), capital) && !Js.Truthy(a.Get("bt"))))
                        Transfer(state, tag, region, home, new JsObject { ["inf"] = 99.0, ["cav"] = 99.0, ["art"] = 99.0 }, false, capital);
            return;
        }

        var fronts = new JsObject();
        foreach (var region in regions)
        {
            var order = Get(state, tag, region, true)!;
            if (!context.Armies.Any(a => Js.StrictEquals(a.Get("th"), region) && !Js.Truthy(a.Get("xf")))) continue;
            var evaluation = Evaluate(context, region, out _);
            fronts[region] = evaluation;
            var best = evaluation["best"] as JsObject;
            order["st"] = best?.Get("st") ?? "hold";
            var objective = best?.Get("ob");
            order["ob"] = Js.Truthy(objective) ? objective : "";
            order["it"] = 1.0;
            order["pr"] = Js.Num(evaluation.Get("totH")) > 0 ? 2.0 : 1.0;
        }
        if (Js.Num(state.G.Get("t")) % 3 != 0) return;
        var needs = fronts.Select(pair =>
        {
            var evaluation = (JsObject)pair.Value!;
            var dig = (JsObject)evaluation["dig"]!;
            return (Region: pair.Key, Risk: Js.Num(evaluation.Get("totH")) * (1 - Js.Num(dig.Get("odds"))));
        }).ToList();
        World.JsSort(needs, (a, b) => b.Risk - a.Risk);
        foreach (var (region, item) in fronts)
        {
            var evaluation = (JsObject)item!;
            if (((List<object?>)evaluation["Ds"]!).Count > 0 ||
                (((List<object?>)evaluation["att"]!).Count > 0 && evaluation["best"] is JsObject best && Js.StrictEquals(best.Get("st"), "attack"))) continue;
            var target = needs.FirstOrDefault(need => need.Region != region && need.Risk > 2 && Hub(state, tag, need.Region) is not null).Region;
            if (target is null) break;
            var brigades = BrigadeCounts(state, tag, region);
            var moving = Js.Num(brigades.Get("mv"));
            if (Js.Num(brigades.Get("n")) - moving < 3) continue;
            Transfer(state, tag, region, target, new JsObject
            {
                ["inf"] = Math.Floor((Js.Num(brigades.Get("inf")) - moving) * .75), ["cav"] = Math.Floor(Js.Num(brigades.Get("cav")) * .75),
                ["art"] = Math.Floor(Js.Num(brigades.Get("art")) * .75),
            });
        }
    }
}
