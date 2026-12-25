#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>Nobody signs away the player's land without asking: the card a junior ally gets, and fighting on alone.</summary>
public static partial class Diplomacy
{
    /// <summary>The terms in this deal that would take land from <paramref name="player"/>.</summary>
    private static List<JsObject> TakenFrom(State state, JsObject war, int side, List<string> keys, string player)
    {
        var goal = Object(war, "goal");
        bool Mine(object? id) => Js.StrictEquals(Helpers.P(state, Js.Str(id))?.Get("o"), player);
        return PeaceTerms(state, war, side).Where(term => keys.Contains(Js.Str(term.Get("key"))) && Js.Str(term.Get("k")) switch
        {
            "prov" => Mine(term.Get("id")),
            "release" => Js.StrictEquals(term.Get("from"), player),
            "goal" => goal.Get("k") is "conquer" or "colony" && Js.Truthy(goal.Get("prov")) && Mine(goal.Get("prov")),
            _ => false,
        }).ToList();
    }

    /// <summary>True when the peace must wait: the player is a junior ally on the losing side and would lose land by it.</summary>
    private static bool AskJuniorAlly(State state, JsObject war, int side, List<string> keys)
    {
        var player = state.Player;
        if (player is null || Helpers.C(state, player) is not { } country || !Js.Truthy(country.Get("alive")) ||
            Js.Truthy(country.Get("ai"))) return false;
        var losers = List(war, side == 1 ? "def" : "att");
        if (!losers.Contains(player) || Js.StrictEquals(losers[0], player)) return false;
        var taken = TakenFrom(state, war, side, keys, player);
        if (taken.Count == 0) return false;
        if (Js.Truthy(state.G.Get("card"))) return true;

        var leader = Events.NameOf(state, Js.Str(losers[0]));
        var winner = Events.NameOf(state, Js.Str(List(war, side == 1 ? "att" : "def")[0]));
        var enforced = Number(war, "ws") * (side == 1 ? 1 : -1) >= EnforcedPeaceScore;
        var losses = taken.Select(term => Js.Str(term.Get("k")) switch
        {
            "prov" => "we give up " + Js.Str(Helpers.P(state, Js.Str(term.Get("id")))!.Get("n")),
            "release" => Js.Str(term.Get("n")).Replace("Release ", "we let go of "),
            _ => "we give up " + Js.Str(Helpers.P(state, Js.Str(Object(war, "goal").Get("prov")))!.Get("n")),
        });
        var options = new List<object?>
        {
            new JsObject { ["k"] = "yes", ["label"] = "Sign the treaty", ["txt"] = "The war ends for all of us on these terms." },
        };
        if (!enforced)
            options.Add(new JsObject
            {
                ["k"] = "no", ["label"] = "Fight on alone",
                ["txt"] = FormattableString.Invariant(
                    $"{leader} makes its peace and we stay in the war. War weariness rises by {RefusalWeariness} and we lose {RefusalPrestige} prestige."),
            });
        Events.CardOpen(state, new JsObject
        {
            ["kind"] = "dec",
            ["ctx"] = new JsObject
            {
                ["a"] = "ally", ["w"] = war.Get("id"), ["side"] = (double)side, ["keys"] = keys.Cast<object?>().ToList(),
            },
            ["title"] = $"{leader} would sign away our land",
            ["txt"] = $"{leader} is making peace with {winner}. It would cost us: {string.Join("; ", losses)}." +
                (enforced ? " We are beaten and must sign." : ""),
            ["def"] = "yes", ["opts"] = options,
        });
        return true;
    }

    /// <summary>Applies the player's answer to the leader's peace.</summary>
    internal static void AnswerAllyPeace(State state, JsObject context, bool sign)
    {
        var war = War.WarOf(state, context.Get("w"));
        if (war is null) return;
        var side = (int)Number(context, "side");
        var keys = List(context, "keys").Select(key => Js.Str(key)).ToList();
        if (sign)
        {
            if (keys.Count == 0) EndWar(state, war, side == 1 ? "att" : "def");
            else ApplyPeaceDeal(state, war, side, keys);
            return;
        }
        FightOnAlone(state, war, side, keys);
    }

    /// <summary>The leader signs everything but the player's land; the player stays at war over it, at the same score.</summary>
    private static void FightOnAlone(State state, JsObject war, int side, List<string> keys)
    {
        var player = state.Player!;
        var country = Helpers.C(state, player)!;
        country["we"] = Math.Min(100, Js.Or0(country.Get("we")) + RefusalWeariness);
        country["pres"] = Math.Max(0, Number(country, "pres") - RefusalPrestige);
        var taken = TakenFrom(state, war, side, keys, player);
        if (taken.Count == 0) return; // the land changed hands meanwhile; the leader will come back with new terms

        var goal = Object(war, "goal");
        var lead = Number(war, "ws") * (side == 1 ? 1 : -1);
        var start = war.Get("start");
        var foes = List(war, side == 1 ? "att" : "def").Select(tag => Js.Str(tag)).ToList();
        var occupations = state.PList.Where(p =>
                (Js.StrictEquals(p.Get("o"), player) && foes.Contains(Js.Str(p.Get("ctl")))) ||
                (Js.StrictEquals(p.Get("ctl"), player) && foes.Contains(Js.Str(p.Get("o")))))
            .Select(p => (Province: p, Holder: p.Get("ctl"))).ToList();

        var prize = taken.FirstOrDefault(term => Js.StrictEquals(term.Get("k"), "goal"))
            ?? taken.FirstOrDefault(term => Js.StrictEquals(term.Get("k"), "prov"));
        var aim = new JsObject { ["k"] = "free", ["tag"] = player, ["hist"] = goal.Get("hist") };
        if (prize is null) aim["cul"] = taken[0].Get("cul");
        else
        {
            aim["k"] = "conquer";
            aim["prov"] = Js.StrictEquals(prize.Get("k"), "goal") ? goal.Get("prov") : prize.Get("id");
        }

        var spared = taken.Select(term => Js.Str(term.Get("key"))).ToHashSet();
        ApplyPeaceDeal(state, war, side, keys.Where(key => !spared.Contains(key)).ToList());

        foes = foes.Where(tag => Helpers.C(state, tag) is { } foe && Js.Truthy(foe.Get("alive"))).ToList();
        if (foes.Count == 0 || !Js.Truthy(country.Get("alive"))) return;
        var next = new JsObject
        {
            ["id"] = NextWarId(state), ["att"] = new List<object?>(), ["def"] = new List<object?>(),
            ["goal"] = aim, ["ws"] = lead, ["start"] = start,
            ["offerAt"] = Number(state.G, "t") + PeaceOfferGapMonths,
        };
        List(state.G, "wars").Add(next);
        foreach (var foe in foes)
        {
            JoinWar(state, next, foe, 1);
            Object(country, "truce").Remove(foe);
            Object(Helpers.C(state, foe)!, "truce").Remove(player);
        }
        JoinWar(state, next, player, 2);
        foreach (var (province, holder) in occupations)
            if (Js.StrictEquals(province.Get("o"), player) || foes.Contains(Js.Str(province.Get("o")))) province["ctl"] = holder;
        DiplomacyLog(state, "war", $"{country.Get("n")} fights on alone against {Events.NameOf(state, foes[0])}.");
    }
}
