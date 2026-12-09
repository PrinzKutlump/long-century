#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Military
{
    public static void SiegeTick(State state)
    {
        var armies = BattleArray(state.G, "armies").Cast<JsObject>();
        foreach (var army in armies)
        {
            if (Js.Truthy(army.Get("naval")) || BrigadeCount(army) == 0 || BattleArray(army, "path").Count != 0) continue;
            var location = Js.Str(army.Get("loc"));
            var province = Helpers.P(state, location)!;
            if (!Js.Truthy(province.Get("o"))) continue;

            var tag = LandArmyTag(army);
            var owner = Js.Str(province.Get("o"));
            var holder = Js.Truthy(province.Get("ctl")) ? Js.Str(province.Get("ctl")) : owner;
            var rebel = Js.Truthy(army.Get("reb"));
            if (holder == tag) continue;
            var canBesiege = rebel ? Js.StrictEquals(((JsObject)army["reb"]!).Get("vs"), owner)
                : War.Hostile(state, tag, holder) || (holder != owner && owner == tag);
            if (!canBesiege || armies.Any(b => Js.StrictEquals(b.Get("loc"), location) &&
                BrigadeCount(b) > 0 && War.Hostile(state, tag, LandArmyTag(b)))) continue;

            var artillery = BattleUnits(army).Count(u => u.Get("k") is "art" or "eng");
            var progress = Num(army.Get("siege")) +
                (BrigadeCount(army) + artillery * 2) / (4 + Num(province.Get("fort")) * 5) * .5 * (.5 + Helpers.Rng(state));
            army["siege"] = progress;
            if (!(progress >= 1)) continue;

            army["siege"] = 0.0;
            var controller = owner == tag ? owner : rebel ? "REB" : tag;
            province["ctl"] = controller;
            province["un"] = Math.Min(100, Num(province.Get("un")) + 10);
            if (!rebel)
            {
                NoteSiegeCapture(state, army, province, tag, holder, artillery);
                if (owner != tag)
                    LandWarScore(state, tag, owner, Math.Min(25, Num(province.Get("pop")) / Math.Max(1, Helpers.PopOf(state, owner)) * 100 + 2));
            }
            var player = state.G.Get("player");
            if (Js.StrictEquals(tag, player) || Js.StrictEquals(owner, player))
                Money.Msg(state, "war", Js.Str(province.Get("n")) +
                    (controller == owner ? " is retaken." : " falls to " + BattleNationName(state, controller) + "."));
        }
    }

    private static void NoteSiegeCapture(State state, JsObject army, JsObject province, string tag, string previousHolder, int artillery)
    {
        if (Helpers.C(state, tag) is null) return;

        var region = BattleProvinceRegions.Value.GetValueOrDefault(Js.Str(province.Get("id")), "undefined");
        var theatre = Js.Str(army.Get("th"));
        if (!Js.Truthy(((JsObject)Tables.Get("REGION")).Get(theatre))) theatre = region;
        var name = province.Get("n");
        var front = BattleFront(state, tag, theatre, region);
        BattleArray(front, "taken").Add(name);
        if (artillery >= 2)
        {
            front["sg"] = Num(front.Get("sg")) + 1;
            if (!Js.Truthy(front.Get("why"))) front["why"] = "our guns shortened the siege of " + Js.Str(name);
        }

        if (previousHolder.Length > 0 && previousHolder != tag && Helpers.C(state, previousHolder) is not null)
            BattleArray(BattleFront(state, previousHolder, region, theatre), "lostP").Add(name);
    }
}
