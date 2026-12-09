#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Military
{
    private static void ResolveSeaBattle(State state, JsObject province, JsObject[] attackers, JsObject[] defenders)
    {
        var terrain = (JsObject)((JsObject)Tables.Get("TERRAIN"))[Js.Str(province.Get("t"))]!;
        var width = (int)Math.Max(2, Helpers.Round(10 * Num(terrain.Get("width"))));
        var lossA = 0.0;
        var lossD = 0.0;
        for (var round = 0; round < 6; round++)
        {
            lossD += NavalFire(state, attackers, defenders, width);
            lossA += NavalFire(state, defenders, attackers, width);
            if (AverageBattleOrg(attackers) < .25 || AverageBattleOrg(defenders) < .25) break;
        }
        SettleBattle(state, province, attackers, defenders, AverageBattleOrg(defenders) < AverageBattleOrg(attackers), null, lossA, lossD);
    }

    private static double NavalFire(State state, JsObject[] firing, JsObject[] target, int width)
    {
        var units = firing.SelectMany(a => BattleUnits(a).Select(u => (Army: a, Unit: u))).ToArray();
        var front = units.Where(entry => !BattleArtillery(entry.Unit)).Take(width).ToArray();
        var back = units.Where(entry => BattleArtillery(entry.Unit)).Take(width);
        var damage = 0.0;
        foreach (var (army, unit) in front.Concat(back))
        {
            var country = Helpers.C(state, Js.Str(army.Get("o")));
            var landingPenalty = Js.Truthy(army.Get("lnd")) ? .75 : 1;
            var support = BattleArtillery(unit) && front.Length > 0 ? 1 : .8;
            damage += landingPenalty * BattleUnitStat(country, unit, true) * Num(unit.Get("str")) *
                (.5 + .5 * Num(unit.Get("org"))) * support;
        }

        var targetUnits = target.SelectMany(BattleUnits).ToArray();
        var targetCountry = Helpers.C(state, Js.Str(target[0].Get("o")));
        var defense = targetUnits.Length > 0
            ? Helpers.Sum(targetUnits, u => BattleUnitStat(targetCountry, u, false)) / targetUnits.Length
            : 1;
        damage *= (1 + Math.Floor(Helpers.Rng(state) * 6)) / 3.5 * .03 * 2 / (2 + defense * .25);

        var exposed = Math.Min(width, targetUnits.Length);
        var loss = 0.0;
        for (var i = 0; i < exposed; i++)
        {
            var unit = targetUnits[i];
            var perUnit = damage / exposed;
            var strength = Num(unit.Get("str"));
            var killed = Math.Min(strength, perUnit * .11);
            unit["str"] = strength - killed;
            loss += killed;
            unit["org"] = Math.Max(0, Num(unit.Get("org")) - perUnit * .32);
        }
        return loss;
    }

    private static void RetreatFleet(State state, JsObject fleet, string battlefield)
    {
        ResetLosingArmy(fleet);
        var tag = LandArmyTag(fleet);
        var armies = BattleArray(state.G, "armies").Cast<JsObject>();
        string? best = null;
        var bestScore = -1e9;
        foreach (var (port, _) in World.Map.SeaAdj[battlefield])
        {
            var province = Helpers.P(state, port)!;
            if (!Js.Truthy(province.Get("sea")) || Js.Truthy(province.Get("waste"))) continue;
            var controller = province["ctl"] as string ?? "";
            var friendly = FriendlyLand(state, tag, controller);
            var enemy = armies.Any(a => Js.StrictEquals(a.Get("loc"), port) && Js.Truthy(a.Get("naval")) &&
                BrigadeCount(a) > 0 && War.Hostile(state, tag, LandArmyTag(a)));
            var score = (friendly ? 20 : 0) + (enemy ? -60 : 0) + Js.Or0(province.Get("port")) * 3 + Helpers.Rng(state);
            if (score <= bestScore) continue;
            best = port;
            bestScore = score;
        }
        if (best is not null) fleet["loc"] = best;
        else
            foreach (var unit in BattleUnits(fleet)) unit["str"] = Num(unit.Get("str")) * .3;
    }

    private static bool InterceptLane(State state, JsObject fleet, string from, string to)
    {
        var tag = LandArmyTag(fleet);
        var armies = BattleArray(state.G, "armies").Cast<JsObject>();
        bool IsOtherWarFleet(JsObject a) => !ReferenceEquals(a, fleet) && Js.Truthy(a.Get("naval")) &&
            !Js.Truthy(a.Get("reb")) && BrigadeCount(a) > 0 && BattleUnits(a).Any(IsSupplyWarship);

        foreach (var port in new[] { to, from })
        {
            var stationed = armies.Where(a => IsOtherWarFleet(a) && Js.StrictEquals(a.Get("loc"), port) &&
                BattleArray(a, "path").Count == 0).ToArray();
            var hostile = stationed.Where(a => War.Hostile(state, tag, LandArmyTag(a))).ToArray();
            if (hostile.Length == 0 || Helpers.Rng(state) > (hostile.Any(a => a.Get("ms") is "patrol" or "seek") ? .75 : .6)) continue;
            var support = stationed.Where(a => (a.Get("ms") is "patrol" or "landing") && Js.StrictEquals(a.Get("o"), fleet.Get("o")));
            ResolveSeaBattle(state, Helpers.P(state, port)!, new[] { fleet }.Concat(support).ToArray(), hostile);
            if (Js.Truthy(fleet.Get("_lost")))
            {
                fleet["_lost"] = 0.0;
                if (BrigadeCount(fleet) > 0)
                {
                    fleet["loc"] = from;
                    CancelInterceptedMove(fleet);
                }
            }
            return true;
        }

        foreach (var enemy in armies)
        {
            if (!IsOtherWarFleet(enemy) || BattleArray(enemy, "path").Count == 0 || !War.Hostile(state, tag, LandArmyTag(enemy))) continue;
            if (!Js.StrictEquals(enemy.Get("loc"), to) || !Js.StrictEquals(BattleArray(enemy, "path")[0], from) || Helpers.Rng(state) >= .7) continue;
            ResolveSeaBattle(state, Helpers.P(state, from)!, [fleet], [enemy]);
            foreach (var army in new[] { fleet, enemy })
            {
                if (!Js.Truthy(army.Get("_lost"))) continue;
                army["_lost"] = 0.0;
                CancelInterceptedMove(army);
            }
            return true;
        }
        return false;
    }

    private static void CancelInterceptedMove(JsObject fleet)
    {
        fleet["path"] = new List<object?>();
        fleet["dest"] = null;
        fleet["_ic"] = null;
    }
}
