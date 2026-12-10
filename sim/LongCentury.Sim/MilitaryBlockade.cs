#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Military
{
    private sealed class CoastalPopulation
    {
        public double Total;
        public double Blockaded;
        public readonly Dictionary<string, double> FleetStrength = new(StringComparer.Ordinal);
    }

    internal static double MilitaryUnitStrength(JsObject? country, JsObject unit) =>
        (BattleUnitStat(country, unit, true) + BattleUnitStat(country, unit, false)) *
        Num(unit.Get("str")) * (.4 + .6 * Num(unit.Get("org")));

    public static void BlockadeMonth(State state)
    {
        var stationed = BattleArray(state.G, "armies").Cast<JsObject>()
            .Where(fleet => Js.Truthy(fleet.Get("naval")) && !Js.Truthy(fleet.Get("reb")) &&
                BrigadeCount(fleet) > 0 && BattleArray(fleet, "path").Count == 0 && BattleUnits(fleet).Any(IsWarship))
            .ToLookup(fleet => Js.Str(fleet.Get("loc")), StringComparer.Ordinal);
        var coastal = new Dictionary<string, CoastalPopulation>(StringComparer.Ordinal);
        foreach (var province in state.PList)
        {
            var owner = province.Get("o");
            if (!Js.Truthy(province.Get("sea")) || !Js.Truthy(owner) || Js.Truthy(province.Get("waste"))) continue;
            var tag = Js.Str(owner);
            if (!coastal.TryGetValue(tag, out var totals)) coastal.Add(tag, totals = new CoastalPopulation());
            var population = Num(province.Get("pop"));
            totals.Total += population;
            if (!Js.StrictEquals(province.Get("ctl"), owner)) continue;

            var fleets = stationed[Js.Str(province.Get("id"))];
            if (fleets.Any(fleet => FriendlyLand(state, tag, Js.Str(fleet.Get("o"))))) continue;
            var hostiles = fleets.Where(fleet => War.Hostile(state, tag, Js.Str(fleet.Get("o")))).ToArray();
            if (hostiles.Length == 0) continue;
            totals.Blockaded += population;
            foreach (var fleet in hostiles)
            {
                var enemy = Js.Str(fleet.Get("o"));
                var country = Helpers.C(state, enemy);
                var strength = Helpers.Sum(BattleUnits(fleet), unit => MilitaryUnitStrength(country, unit));
                var accumulated = totals.FleetStrength.GetValueOrDefault(enemy);
                totals.FleetStrength[enemy] = (Js.Truthy(accumulated) ? accumulated : 0) + strength;
            }
        }

        var player = state.G.Get("player");
        foreach (var (tag, item) in state.Nations)
        {
            var country = (JsObject)item!;
            if (!Js.Truthy(country.Get("alive"))) continue;
            coastal.TryGetValue(tag, out var totals);
            var share = totals is { Total: > 0 } ? totals.Blockaded / totals.Total : 0;
            string? strongest = null;
            var bestStrength = 0.0;
            if (totals is not null)
            {
                foreach (var (enemy, strength) in totals.FleetStrength)
                {
                    if (!(strength > bestStrength)) continue;
                    strongest = enemy;
                    bestStrength = strength;
                }
            }

            var previous = country["blk"] is JsObject blockade ? Num(blockade.Get("share")) : 0;
            country["blk"] = new JsObject { ["share"] = share, ["by"] = strongest };
            country["access"] = share > 0 ? Math.Max(.15, 1 - share * .85) : 1;
            if (share > 0 && strongest is not null)
            {
                LandWarScore(state, strongest, tag, share);
                var blockader = Helpers.C(state, strongest)!;
                blockader["blkIn"] = Js.Or0(blockader.Get("blkIn")) + share;
            }

            if (Js.StrictEquals(tag, player))
            {
                if (share >= .2 && previous < .2)
                    Money.Msg(state, "war", "Our ports are blockaded by " + (strongest is null ? "null" : BattleNationName(state, strongest)) + ": trade is strangled.");
                else if (share < .05 && previous >= .2)
                    Money.Msg(state, "war", "The blockade of our ports is lifted.");
            }
            else if (Js.StrictEquals(strongest, player) && share >= .2 && previous < .2)
                Money.Msg(state, "war", "Our fleet now blockades " + Js.Str(country.Get("n")) + ".");
        }
    }
}
