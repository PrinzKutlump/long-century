#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Military
{
    private const double BattleBreak = .3;

    private static List<object?> BattleArray(JsObject obj, string key) => (List<object?>)obj[key]!;
    private static IEnumerable<JsObject> BattleUnits(JsObject army) => BattleArray(army, "u").Cast<JsObject>();
    private static int BrigadeCount(JsObject army) => BattleArray(army, "u").Count;
    private static JsObject LargestBattleArmy(JsObject[] armies) => armies.MaxBy(BrigadeCount)!;
    private static bool BattleEligible(JsObject unit) => Num(unit.Get("org")) >= .1;

    public static void LandBattleTick(State state) => BattleTick(state, landOnly: true);

    public static void BattleTick(State state) => BattleTick(state, landOnly: false);

    private static void BattleTick(State state, bool landOnly)
    {
        if (!Js.Truthy(state.G.Get("bt"))) state.G["bt"] = new List<object?>();
        var records = BattleArray(state.G, "bt");
        var month = state.G.Get("t");
        var armies = BattleArray(state.G, "armies").Cast<JsObject>();
        foreach (var province in state.PList)
        {
            var id = Js.Str(province.Get("id"));
            bool LiveHere(JsObject army) => Js.StrictEquals(army.Get("loc"), id) && BrigadeCount(army) > 0;

            var here = armies.Where(LiveHere).ToArray();
            if (here.Length < 2) continue;
            for (var pass = 0; pass < (landOnly ? 1 : 2); pass++)
            {
                var naval = pass == 1;
                var byTag = here.Where(a => Js.Truthy(a.Get("naval")) == naval).ToLookup(LandArmyTag);
                var navalRecord = naval ? 1.0 : 0.0;
                var coalitions = new List<List<string>>();
                foreach (var group in byTag)
                {
                    var tag = group.Key;
                    var coalition = coalitions.Find(c => c.All(t => FriendlyLand(state, tag, t) && !War.Hostile(state, tag, t)));
                    if (coalition is null) coalitions.Add([tag]);
                    else coalition.Add(tag);
                }

                for (var i = 0; i < coalitions.Count; i++)
                for (var j = i + 1; j < coalitions.Count; j++)
                {
                    var x = coalitions[i];
                    var y = coalitions[j];
                    if (!x.Any(a => y.Any(b => War.Hostile(state, a, b)))) continue;

                    JsObject[] Engaged(List<string> side, List<string> enemy) => side.SelectMany(t => byTag[t])
                        .Where(a => LiveHere(a) && enemy.Any(t => War.Hostile(state, LandArmyTag(a), t))).ToArray();
                    var attackers = Engaged(x, y);
                    var defenders = Engaged(y, x);
                    if (attackers.Length == 0 || defenders.Length == 0) continue;

                    static bool Overlaps(JsObject r, string key, List<string> side) =>
                        BattleArray(r, key).Any(t => side.Contains(Js.Str(t)));
                    var record = records.Cast<JsObject>().FirstOrDefault(r =>
                        Js.StrictEquals(r.Get("p"), id) && Js.StrictEquals(r.Get("nv"), navalRecord) &&
                        ((Overlaps(r, "a", x) && Overlaps(r, "d", y)) || (Overlaps(r, "a", y) && Overlaps(r, "d", x))));
                    if (record is not null)
                    {
                        if (Overlaps(record, "a", y)) (attackers, defenders) = (defenders, attackers);
                    }
                    else
                    {
                        var owner = province.Get("o");
                        var controller = Js.Truthy(province.Get("ctl")) ? province.Get("ctl") : owner;
                        var xHolds = x.Any(t => Js.StrictEquals(t, controller) || Js.StrictEquals(t, owner) ||
                            (Js.Truthy(controller) && FriendlyLand(state, t, Js.Str(controller))));
                        if (xHolds) (attackers, defenders) = (defenders, attackers);
                        record = new JsObject
                        {
                            ["p"] = id, ["nv"] = navalRecord, ["a"] = (xHolds ? y : x).Cast<object?>().ToList(),
                            ["d"] = (xHolds ? x : y).Cast<object?>().ToList(), ["m"] = 0.0,
                            ["la"] = 0.0, ["ld"] = 0.0, ["t0"] = month,
                        };
                        records.Add(record);
                    }

                    record["tm"] = month;
                    if (naval)
                    {
                        ResolveSeaBattle(state, province, attackers, defenders);
                        record["end"] = 1.0;
                    }
                    else if (ResolveLandBattle(state, province, attackers, defenders, record))
                        record["end"] = 1.0;
                }
            }
        }

        state.G["bt"] = records.Cast<JsObject>().Where(r => (landOnly && !Js.StrictEquals(r.Get("nv"), 0.0)) ||
            (Js.StrictEquals(r.Get("tm"), month) && !Js.Truthy(r.Get("end")))).Cast<object?>().ToList();
    }

    private static (double Attack, double Defense) BattleGeneral(JsObject[] armies)
    {
        var general = LargestBattleArmy(armies).Get("gen") as JsObject;
        return general is null ? (1, 1) : (1 + .08 * Js.Or0(general.Get("atk")), 1 + .08 * Js.Or0(general.Get("def")));
    }

    private static double AverageDig(JsObject[] armies) =>
        Helpers.Sum(armies, a => Js.Or0(a.Get("dig")) * BrigadeCount(a)) / armies.Sum(BrigadeCount);

    private static double AverageIntegration(JsObject[] armies) =>
        Helpers.Sum(armies, a => (a.Get("it") is null or JsUndefined ? 1 : Num(a.Get("it"))) * BrigadeCount(a)) / armies.Sum(BrigadeCount);

    private static double EligibleShare(JsObject[] armies) =>
        (double)armies.SelectMany(BattleUnits).Count(BattleEligible) / armies.Sum(BrigadeCount);

    private static double AverageBattleOrg(JsObject[] armies)
    {
        var units = armies.SelectMany(BattleUnits);
        var weighted = Helpers.Sum(units, u => Num(u.Get("org")) * Num(u.Get("str")));
        var strength = Helpers.Sum(units, u => Num(u.Get("str")));
        return strength != 0 ? weighted / strength : 0;
    }

    private static JsObject BattleUnitDefinition(JsObject unit) =>
        (JsObject)((JsObject)Tables.Get("UNITS"))[Js.Str(unit.Get("k"))]!;

    private static bool BattleArtillery(JsObject unit) => Js.StrictEquals(BattleUnitDefinition(unit).Get("sup2"), 1.0);
    private static bool BattleCavalry(JsObject unit) => Js.StrictEquals(unit.Get("k"), "cav");
    private static string BattleLossKind(JsObject unit) => BattleCavalry(unit) ? "cav" : BattleArtillery(unit) ? "art" : "inf";

    private static double BattleUnitStat(JsObject? country, JsObject unit, bool attack)
    {
        var type = BattleUnitDefinition(unit);
        var basis = Num(type.Get(attack ? "a" : "d"));
        if (country is null) return basis;
        if (!Js.Truthy(type.Get("land"))) return basis * (1 + Techs.TechFx(country, "nav"));

        var modifier = unit.Get("k") switch
        {
            "inf" when Bonuses.ModHas(country, "a1") => 1 + .1,
            "art" when !Js.Truthy(country.Get("civ")) && !Bonuses.ModHas(country, "a2") => .75,
            _ => 1,
        };
        return basis * (1 + Techs.TechFx(country, attack ? "atk" : "def")) * modifier;
    }

    private static double LandFire(State state, JsObject[] from, JsObject[] target, bool targetDefends,
        int width, double terrain, double targetDig, double attack, double defense, JsObject record, JsObject losses)
    {
        var units = from.SelectMany(a => BattleUnits(a).Select(u => (Army: a, Unit: u))).ToArray();
        var regular = units.Where(x => !BattleArtillery(x.Unit)).ToArray();
        var eligible = regular.Where(x => BattleEligible(x.Unit)).ToArray();
        var front = (eligible.Length > 0 ? eligible : regular).Take(width).ToArray();
        var guns = units.Where(x => BattleArtillery(x.Unit) && BattleEligible(x.Unit)).Take(width).ToArray();
        var foot = front.Count(x => x.Unit.Get("k") is "inf" or "mg" or "eng");
        var cover = guns.Length > 0 ? Math.Min(1, (double)foot / (2 * guns.Length)) : 1;

        double UnitDamage(JsObject a, JsObject u) =>
            (Js.Truthy(a.Get("lnd")) ? .75 : 1) * BattleUnitStat(Helpers.C(state, Js.Str(a.Get("o"))), u, true)
            * Num(u.Get("str")) * (.5 + .5 * Num(u.Get("org")));
        var damage = Helpers.Sum(front, x => UnitDamage(x.Army, x.Unit) * .8);
        foreach (var x in guns) damage += UnitDamage(x.Army, x.Unit) * (.3 + .7 * cover) * .6;

        var targetUnits = target.SelectMany(BattleUnits).ToArray();
        var targetLine = targetUnits.Where(u => !BattleArtillery(u) && BattleEligible(u));
        var exposed = targetLine.Concat(targetUnits.Where(u => BattleArtillery(u) && BattleEligible(u))).Take(width).ToArray();
        var targetCountry = Helpers.C(state, Js.Str(target[0].Get("o")));
        var avgDefense = Helpers.Sum(targetUnits, u => BattleUnitStat(targetCountry, u, false)) / targetUnits.Length;
        var breach = targetDefends ? Math.Min(.7, (double)guns.Length / Math.Max(1, front.Length + guns.Length) * 2.2) : 0;
        var cavalry = Math.Min(.12, (double)front.Count(x => BattleCavalry(x.Unit)) / Math.Max(1, front.Length) * .6);
        if (targetDefends)
        {
            record["br"] = Math.Max(Js.Or0(record.Get("br")), breach);
            record["tdg"] = targetDig;
            record["ter"] = terrain;
        }
        record[targetDefends ? "rcA" : "rcD"] = cavalry;

        damage *= (1 + Math.Floor(Helpers.Rng(state) * 6)) / 3.5 * .06 /
            (2 + avgDefense * .25 + (targetDefends ? terrain * 1.2 * (1 - breach * .5) : 0)) /
            ((1 + .1 * targetDig * (1 - breach)) * defense) * attack *
            (1 + (AverageIntegration(from) - 1) * .1) * (1 + cavalry);
        var perUnit = damage / Math.Max(1, exposed.Length);
        var lossFactor = 1 + (AverageIntegration(target) - 1) * .18;
        var lost = 0.0;
        foreach (var unit in exposed)
        {
            var strength = Num(unit.Get("str"));
            var loss = Math.Min(strength, perUnit * .11 * 3 * lossFactor);
            unit["str"] = strength - loss;
            lost += loss;
            var kind = BattleLossKind(unit);
            losses[kind] = Num(losses.Get(kind)) + loss;
            unit["org"] = Math.Max(0, Num(unit.Get("org")) - perUnit * 10);
        }
        return lost;
    }

    private static bool ResolveLandBattle(State state, JsObject province, JsObject[] attackers, JsObject[] defenders, JsObject record)
    {
        var terrainType = (JsObject)((JsObject)Tables.Get("TERRAIN"))[Js.Str(province.Get("t"))]!;
        var width = (int)Math.Max(2, Helpers.Round(10 * Num(terrainType.Get("width"))));
        var terrain = Num(terrainType.Get("def")) + Num(province.Get("fort")) * .5;
        static JsObject Losses() => new() { ["inf"] = 0.0, ["cav"] = 0.0, ["art"] = 0.0 };
        if (!Js.Truthy(record.Get("sA"))) record["sA"] = Losses();
        if (!Js.Truthy(record.Get("sD"))) record["sD"] = Losses();
        var lossesA = (JsObject)record["sA"]!;
        var lossesD = (JsObject)record["sD"]!;
        var digA = AverageDig(attackers);
        var digD = AverageDig(defenders);
        var generalA = BattleGeneral(attackers);
        var generalD = BattleGeneral(defenders);
        var lossA = 0.0;
        var lossD = 0.0;
        var broken = false;
        double Attack() => LandFire(state, attackers, defenders, true, width, terrain, digD, generalA.Attack, generalD.Defense, record, lossesD);
        double Defend() => LandFire(state, defenders, attackers, false, width, terrain, digA, generalD.Attack, generalA.Defense, record, lossesA);
        for (var round = 0; round < 3 && !broken; round++)
        {
            if (Helpers.Rng(state) < .5)
            {
                lossD += Attack();
                lossA += Defend();
            }
            else
            {
                lossA += Defend();
                lossD += Attack();
            }
            broken = EligibleShare(attackers) <= BattleBreak || EligibleShare(defenders) <= BattleBreak;
        }

        var months = Num(record.Get("m")) + 1;
        record["m"] = months;
        record["la"] = Num(record.Get("la")) + lossA;
        record["ld"] = Num(record.Get("ld")) + lossD;
        var men = Num(Tables.Get(NationTags.MenTable));
        if (!broken && months < 4)
        {
            MarkBattleArmies(attackers.Concat(defenders), true);
            ApplyBattleCasualties(state, attackers, lossA * men);
            ApplyBattleCasualties(state, defenders, lossD * men);
            var playerAttacks = attackers.Any(a => IsPlayerBattleArmy(state, a));
            if (playerAttacks || defenders.Any(a => IsPlayerBattleArmy(state, a)))
            {
                var own = playerAttacks ? attackers : defenders;
                var other = playerAttacks ? defenders : attackers;
                var ownTag = LandArmyTag(LargestBattleArmy(own));
                var holding = Js.StrictEquals(province.Get("ctl"), ownTag) || Js.StrictEquals(province.Get("o"), ownTag);
                var ownLost = Helpers.Round(Num(record.Get(playerAttacks ? "la" : "ld")) * men);
                var otherLost = Helpers.Round(Num(record.Get(playerAttacks ? "ld" : "la")) * men);
                Money.Msg(state, "war", $"Battle of {province.Get("n")}, month {months}: {own.Sum(BrigadeCount)} of our brigades against " +
                    $"{other.Sum(BrigadeCount)} of {BattleNationName(state, LandArmyTag(LargestBattleArmy(other)))}" +
                    $"{(holding ? ", holding the ground" : ", attacking")}. Losses so far: {ownLost}k ours, {otherLost}k theirs.");
            }
            return false;
        }

        var shareA = EligibleShare(attackers);
        var shareD = EligibleShare(defenders);
        var attackWins = broken ? shareD <= BattleBreak && (shareA > BattleBreak || shareA > shareD)
            : AverageBattleOrg(defenders) < AverageBattleOrg(attackers);
        var winners = attackWins ? attackers : defenders;
        var losers = attackWins ? defenders : attackers;
        var cavalry = winners.SelectMany(BattleUnits).Count(BattleCavalry);
        var losingCavalry = losers.SelectMany(BattleUnits).Count(BattleCavalry);
        var losingSize = Math.Max(1, losers.Sum(BrigadeCount));
        var pursuit = Math.Min(.25, (double)cavalry / losingSize * .12) * (1 - Math.Min(.5, (double)losingCavalry / losingSize * 1.5));
        var pursuitLoss = 0.0;
        var pursuitLosses = attackWins ? lossesD : lossesA;
        if (pursuit > 0)
        {
            foreach (var unit in losers.SelectMany(BattleUnits))
            {
                var strength = Num(unit.Get("str"));
                var loss = strength * pursuit * (.5 + Helpers.Rng(state) * .5);
                unit["str"] = strength - loss;
                pursuitLoss += loss;
                var kind = BattleLossKind(unit);
                pursuitLosses[kind] = Num(pursuitLosses.Get(kind)) + loss;
            }
        }
        record["pl"] = pursuitLoss;
        record["pc"] = (double)cavalry;
        var losingKey = attackWins ? "ld" : "la";
        record[losingKey] = Num(record.Get(losingKey)) + pursuitLoss;
        ApplyBattleCasualties(state, attackers, (lossA + (attackWins ? 0 : pursuitLoss)) * men);
        ApplyBattleCasualties(state, defenders, (lossD + (attackWins ? pursuitLoss : 0)) * men);

        if (!Js.Truthy(state.G.Get("bs"))) state.G["bs"] = new JsObject { ["n"] = 0.0, ["m"] = 0.0 };
        var stats = (JsObject)state.G["bs"]!;
        stats["n"] = Num(stats.Get("n")) + 1;
        stats["m"] = Num(stats.Get("m")) + months;
        SettleBattle(state, province, attackers, defenders, attackWins, record, Num(record.Get("la")), Num(record.Get("ld")));
        return true;
    }

    private static void MarkBattleArmies(IEnumerable<JsObject> armies, bool ongoing)
    {
        foreach (var army in armies)
        {
            army["_fought"] = 1.0;
            if (ongoing) army["bt"] = 1.0;
            army["lnd"] = 0.0;
            if (!ongoing) army["bt"] = 0.0;
        }
    }

    private static bool IsPlayerBattleArmy(State state, JsObject army) => Js.StrictEquals(army.Get("o"), state.G.Get("player"));

    private static string BattleNationName(State state, string tag) =>
        tag == NationTags.Rebels ? "the rebels" : Helpers.C(state, tag) is { } country ? Js.Str(country.Get("n")) : tag;

    private static void ApplyBattleCasualties(State state, JsObject[] armies, double men)
    {
        var total = Math.Max(1, armies.Sum(BrigadeCount));
        foreach (var army in armies) ApplyLandCasualties(state, LandArmyTag(army), men * BrigadeCount(army) / total);
    }

    private static void SettleBattle(State state, JsObject province, JsObject[] attackers, JsObject[] defenders,
        bool attackWins, JsObject? record, double lossA, double lossD)
    {
        var losers = attackWins ? defenders : attackers;
        var winner = LandArmyTag(LargestBattleArmy(attackWins ? attackers : defenders));
        var loser = LandArmyTag(LargestBattleArmy(losers));
        var sizeA = attackers.Sum(BrigadeCount);
        var sizeD = defenders.Sum(BrigadeCount);
        var id = Js.Str(province.Get("id"));
        var naval = record is null;
        foreach (var army in losers)
        {
            if (naval) RetreatFleet(state, army, id);
            else RetreatLandArmy(state, army, id);
        }
        var all = attackers.Concat(defenders);
        MarkBattleArmies(all, false);
        foreach (var army in all)
        {
            if (army.Get("gen") is not JsObject general || Helpers.Rng(state) >= (losers.Contains(army) ? .1 : .03)) continue;
            if (IsPlayerBattleArmy(state, army)) Money.Msg(state, "war", $"General {general.Get("n")} is killed at the battle of {province.Get("n")}.");
            army["gen"] = null;
        }

        if (record is not null) NoteLandBattle(state, province, attackers, defenders, attackWins, record, sizeA, sizeD);
        var men = Num(Tables.Get(NationTags.MenTable));
        var menA = lossA * men;
        var menD = lossD * men;
        var big = menA + menD >= 20;
        if (naval)
        {
            ApplyBattleCasualties(state, attackers, menA);
            ApplyBattleCasualties(state, defenders, menD);
        }
        var score = Helpers.Clamp((attackWins ? menD : menA) / Math.Max(10, (attackWins ? sizeD : sizeA) * men) * 30 +
            (big ? 3 : 1), 1, 15);
        LandWarScore(state, winner, loser, score);

        var name = (naval ? "Naval battle of " : "Battle of ") + Js.Str(province.Get("n"));
        if (!Js.Truthy(state.G.Get("battles"))) state.G["battles"] = new List<object?>();
        var battles = BattleArray(state.G, "battles");
        var months = record is null ? 0 : Num(record.Get("m"));
        var roundedA = Helpers.Round(menA);
        var roundedD = Helpers.Round(menD);
        battles.Insert(0, new JsObject
        {
            ["t"] = state.G.Get("t"), ["p"] = id, ["n"] = name, ["w"] = winner, ["l"] = loser,
            ["la"] = roundedA, ["ld"] = roundedD, ["m"] = months != 0 ? months : 1.0,
        });
        if (battles.Count > 60) battles.RemoveRange(60, battles.Count - 60);
        if ((all.Any(a => IsPlayerBattleArmy(state, a)) && (!naval || big)) || menA + menD > 60)
        {
            var duration = months > 1 ? $" after {months} months" : "";
            Money.Msg(state, "war", $"{name}: {BattleNationName(state, winner)} defeats {BattleNationName(state, loser)}" +
                $"{duration} ({roundedA}k against {roundedD}k lost).");
        }
    }
}
