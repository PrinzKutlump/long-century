#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Military
{
    private static readonly Lazy<Dictionary<string, string>> BattleProvinceRegions = new(() =>
    {
        var regions = new Dictionary<string, string>();
        foreach (var region in Tables.List("REGIONS").Cast<JsObject>())
        {
            var id = Js.Str(region.Get("id"));
            foreach (var province in (List<object?>)region["p"]!)
                regions[Js.Str(province)] = id;
        }
        return regions;
    });

    // warScore (mil.js): a battle counts in each war in which the leaders oppose each other.
    private static void LandWarScore(State state, string winner, string loser, double amount)
    {
        if (winner == "REB" || loser == "REB") return;
        foreach (var war in ((List<object?>)state.G["wars"]!).Cast<JsObject>())
        {
            var attackers = (List<object?>)war["att"]!;
            var defenders = (List<object?>)war["def"]!;
            var winningSide = attackers.Contains(winner) ? 1 : defenders.Contains(winner) ? 2 : 0;
            var losingSide = attackers.Contains(loser) ? 1 : defenders.Contains(loser) ? 2 : 0;
            if (winningSide == 0 || losingSide == 0 || winningSide == losingSide) continue;
            war["ws"] = Helpers.Clamp(Js.Num(war.Get("ws")) + (winningSide == 1 ? amount : -amount), -100, 100);
        }
    }

    // thNoteBattle (theatre.js): update the fronts of all participating countries.
    private static void NoteLandBattle(State state, JsObject province, JsObject[] attackers, JsObject[] defenders,
        bool attackerWon, JsObject battle, int attackerBrigades, int defenderBrigades)
    {
        var provinceRegion = BattleProvinceRegions.Value.GetValueOrDefault(Js.Str(province.Get("id")), "undefined");
        var regions = (JsObject)Tables.Get("REGION");
        int UnitCount(JsObject army) => ((List<object?>)army["u"]!).Count;
        string ArmyRegion(JsObject army)
        {
            var theatre = Js.Str(army.Get("th"));
            return Js.Truthy(regions.Get(theatre)) ? theatre : provinceRegion;
        }

        var attackersLost = (JsObject)battle["sA"]!;
        var defendersLost = (JsObject)battle["sD"]!;
        var attackerRecon = Js.Or0(battle.Get("rcA"));
        var defenderRecon = Js.Or0(battle.Get("rcD"));
        RecordSide(attackers, defenders, attackersLost, defendersLost, attackerBrigades, defenderBrigades, attackerWon, true, attackerRecon, defenderRecon);
        RecordSide(defenders, attackers, defendersLost, attackersLost, defenderBrigades, attackerBrigades, !attackerWon, false, defenderRecon, attackerRecon);

        void RecordSide(JsObject[] own, JsObject[] opposing, JsObject ownLoss, JsObject opposingLoss,
            int ownBrigades, int opposingBrigades, bool won, bool attacking, double ownRecon, double opposingRecon)
        {
            var opposingLeader = opposing.MaxBy(UnitCount)!;
            var opposingRegion = attacking ? provinceRegion : ArmyRegion(opposingLeader);
            var participatingTags = own.Where(army => !Js.Truthy(army.Get("reb"))).Select(LandArmyTag).Distinct(StringComparer.Ordinal);
            foreach (var tag in participatingTags)
            {
                if (!Js.Truthy(state.Nations.Get(tag))) continue;
                var contingent = own.Where(army => LandArmyTag(army) == tag).ToArray();
                var contingentLeader = contingent.MaxBy(UnitCount)!;
                var fraction = (double)contingent.Sum(UnitCount) / Math.Max(1, ownBrigades);
                var front = BattleFront(state, tag, ArmyRegion(contingentLeader), opposingRegion);
                front["b"] = Js.Num(front.Get("b")) + 1;
                var result = won ? "w" : "l";
                front[result] = Js.Num(front.Get(result)) + 1;
                var lost = (JsObject)front["lost"]!;
                var killed = (JsObject)front["kill"]!;
                foreach (var kind in lost.Keys)
                {
                    lost[kind] = Js.Num(lost.Get(kind)) + Js.Num(ownLoss.Get(kind)) * fraction;
                    killed[kind] = Js.Num(killed.Get(kind)) + Js.Num(opposingLoss.Get(kind)) * fraction;
                }
                var battleSize = ownBrigades + opposingBrigades;
                if (battleSize >= Js.Num(front.Get("wt")))
                {
                    front["wt"] = (double)battleSize;
                    front["why"] = BattleExplanation(province, attacking, won, ownBrigades, opposingBrigades, battle, ownRecon, opposingRecon);
                }
            }
        }
    }

    // thRec (theatre.js): keep the last nonempty month as the previous front.
    private static JsObject BattleFront(State state, string tag, string region, string opposingRegion)
    {
        var theatres = state.G["thr"] as JsObject ?? new JsObject();
        state.G["thr"] = theatres;
        var country = theatres[tag] as JsObject ?? new JsObject();
        theatres[tag] = country;
        var month = state.G.Get("t");
        if (country[region] is not JsObject theatre)
            country[region] = theatre = new JsObject { ["t"] = month, ["fr"] = new JsObject() };
        if (!Js.StrictEquals(theatre.Get("t"), month))
        {
            var oldFronts = (JsObject)theatre["fr"]!;
            if (oldFronts.Count > 0)
                theatre["pv"] = new JsObject { ["t"] = theatre.Get("t"), ["fr"] = oldFronts };
            theatre["t"] = month;
            theatre["fr"] = new JsObject();
        }

        var fronts = (JsObject)theatre["fr"]!;
        if (fronts[opposingRegion] is not JsObject front)
            fronts[opposingRegion] = front = new JsObject
            {
                ["b"] = 0.0, ["w"] = 0.0, ["l"] = 0.0,
                ["lost"] = new JsObject { ["inf"] = 0.0, ["cav"] = 0.0, ["art"] = 0.0 },
                ["kill"] = new JsObject { ["inf"] = 0.0, ["cav"] = 0.0, ["art"] = 0.0 },
                ["taken"] = new List<object?>(), ["lostP"] = new List<object?>(), ["why"] = "", ["wt"] = 0.0, ["sg"] = 0.0,
            };
        return front;
    }

    private static string BattleExplanation(JsObject province, bool attacking, bool won, int own, int opposing,
        JsObject battle, double ownRecon, double opposingRecon)
    {
        var terrain = (JsObject)Tables.Get("TERR_IN");
        var description = terrain[Js.Str(province.Get("t"))] as string ?? "";
        var dig = Js.Or0(battle.Get("tdg"));
        var breach = Js.Or0(battle.Get("br"));
        string explanation;
        if (!won && opposing >= own * 1.3)
            explanation = $"outnumbered {BattleRatio(opposing, own)} to 1 {description}";
        else if (!won && attacking && dig >= 2 && breach < .2)
            explanation = $"attacked dug-in men {description} with too few guns";
        else if (won && attacking && breach >= .2 && dig >= 1)
            explanation = $"our guns broke their trenches {description}";
        else if (won && !attacking && dig >= 2)
            explanation = $"our trenches held {description}";
        else if (won && own >= opposing * 1.3)
            explanation = $"outnumbered them {BattleRatio(own, opposing)} to 1 {description}";
        else
            explanation = FormattableString.Invariant($"{(won ? "won" : "lost")} a close fight {description}, {own} brigades against {opposing}");

        if (Js.Or0(battle.Get("pl")) > .05 && Js.Or0(battle.Get("pc")) > 0)
            explanation += won ? "; our cavalry ran down the beaten" : "; their cavalry hunted our retreat";
        if (won && ownRecon >= .05 && ownRecon > opposingRecon)
            explanation += "; our scouts found the weak point";
        return explanation;
    }

    // JS toFixed(1) rounds the binary value. Recover the sign of the product's rounding error at a midpoint.
    private static string BattleRatio(int count, int other)
    {
        var ratio = (double)count / Math.Max(1, other);
        var scaled = ratio * 10;
        var whole = Math.Floor(scaled);
        var fraction = scaled - whole;
        if (fraction > .5 || (fraction == .5 && Math.FusedMultiplyAdd(ratio, 10, -scaled) >= 0)) whole++;
        return (whole / 10).ToString("F1", CultureInfo.InvariantCulture);
    }
}
