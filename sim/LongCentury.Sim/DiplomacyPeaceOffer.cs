#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>The computer makes peace on the player by the rule it uses on other computer nations.</summary>
public static partial class Diplomacy
{
    /// <summary>War score against the player at which the terms can no longer be refused.</summary>
    public const double EnforcedPeaceScore = 90;
    /// <summary>Months before an enemy asks again after an offer.</summary>
    public const int PeaceOfferGapMonths = 6;
    public const double RefusalWeariness = 10;
    public const double RefusalPrestige = 3;

    /// <param name="side">The winning computer side: 1 attacker, 2 defender.</param>
    private static void OfferToPlayer(State state, JsObject war, int side)
    {
        var month = Number(state.G, "t");
        if (Js.Truthy(state.G.Get("card")) || Js.Or0(war.Get("offerAt")) > month) return;
        var need = Number(WarGoal(war), "ws");
        var lead = Number(war, "ws") * (side == 1 ? 1 : -1);
        var age = month - Number(war, "start");
        List<string> keys;
        if (side == 1 && lead >= need) keys = AiTerms(state, war, 1, lead - need);
        else if (side == 1 && age > 36 && lead >= 20)
        {
            keys = LongWarTerms(state, war, 1);
            if (keys.Count == 0) return;
        }
        else if (side == 2 && (lead >= Math.Max(25, need * .6) || (age > 36 && lead > 10)))
            keys = AiTerms(state, war, 2, lead - Math.Max(25, need * .6));
        else return;

        var enemy = Helpers.C(state, Js.Str(List(war, side == 1 ? "att" : "def")[0]))!;
        var name = Js.Str(enemy.Get("n"));
        var enforced = lead >= EnforcedPeaceScore;
        var losses = PlayerLosses(state, war, side, keys);
        var text = (enforced ? $"We are beaten. {name} dictates the peace: " : $"{name} offers peace on these terms: ") +
            string.Join("; ", losses) + ".";
        var options = new List<object?>
        {
            new JsObject
            {
                ["k"] = "yes", ["label"] = enforced ? "Sign the treaty" : "Accept the terms",
                ["txt"] = "The war ends on these terms.",
            },
        };
        if (!enforced)
            options.Add(new JsObject
            {
                ["k"] = "no", ["label"] = "Fight on",
                ["txt"] = FormattableString.Invariant(
                    $"The war goes on. War weariness rises by {RefusalWeariness} and we lose {RefusalPrestige} prestige."),
            });
        if (!Events.CardOpen(state, new JsObject
            {
                ["kind"] = "dec",
                ["ctx"] = new JsObject
                {
                    ["a"] = "peace", ["w"] = war.Get("id"), ["side"] = (double)side,
                    ["keys"] = keys.Cast<object?>().ToList(),
                },
                ["title"] = enforced ? $"{name} dictates peace" : $"{name} offers peace",
                ["txt"] = text, ["def"] = "yes", ["opts"] = options,
            })) return;
        war["offerAt"] = month + PeaceOfferGapMonths;
    }

    private static List<string> PlayerLosses(State state, JsObject war, int side, List<string> keys)
    {
        var goal = Object(war, "goal");
        var losses = new List<string>();
        foreach (var term in PeaceTerms(state, war, side).Where(term => keys.Contains(Js.Str(term.Get("key")))))
            losses.Add(Js.Str(term.Get("k")) switch
            {
                "goal" => Js.Str(goal.Get("k")) switch
                {
                    "annex" => "our nation ends and our lands join theirs",
                    "conquer" or "colony" when Helpers.P(state, Js.Str(goal.Get("prov"))) is { } province =>
                        "we give up " + Js.Str(province.Get("n")),
                    "puppet" => "we become their subject",
                    "humble" => "we pay them six months of income and lose prestige",
                    "contain" => "we give back our recent conquests",
                    "free" => "we free a people they champion",
                    _ => "they get what they went to war for (" + GoalName(state, war) + ")",
                },
                "prov" => "we give up " + Js.Str(Helpers.P(state, Js.Str(term.Get("id")))!.Get("n")),
                "release" => Js.Str(term.Get("n")).Replace("Release ", "we let go of "),
                "reps" => FormattableString.Invariant($"we pay a quarter of our income for {ReparationsYears} years"),
                "hum" => "we are humiliated and lose prestige",
                "sphere" => "the states in our sphere go free",
                _ => Js.Str(term.Get("n")),
            });
        if (losses.Count == 0) losses.Add("the old borders, and we lose a little prestige");
        return losses;
    }

    /// <summary>Applies the player's answer to a peace offer card.</summary>
    internal static void AnswerPeaceOffer(State state, JsObject context, bool accept)
    {
        var war = War.WarOf(state, context.Get("w"));
        if (war is null) return;
        var side = (int)Number(context, "side");
        if (!accept)
        {
            var player = Helpers.C(state, Js.Str(List(war, side == 1 ? "def" : "att")[0]));
            if (player is null) return;
            player["we"] = Math.Min(100, Js.Or0(player.Get("we")) + RefusalWeariness);
            player["pres"] = Math.Max(0, Number(player, "pres") - RefusalPrestige);
            return;
        }

        var keys = List(context, "keys").Select(key => Js.Str(key)).ToList();
        if (keys.Count == 0) EndWar(state, war, side == 1 ? "att" : "def");
        else ApplyPeaceDeal(state, war, side, keys);
    }
}
