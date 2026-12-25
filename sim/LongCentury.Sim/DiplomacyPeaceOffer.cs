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

    /// <summary>Follows PeaceMonth's computer rules step by step, and asks the player where a computer would be bound.</summary>
    /// <param name="mine">The player's side: 1 attacker, 2 defender.</param>
    private static void OfferToPlayer(State state, JsObject war, int mine)
    {
        var month = Number(state.G, "t");
        if (Js.Truthy(state.G.Get("card"))) return;
        var need = Number(WarGoal(war), "ws");
        var score = Number(war, "ws");
        var age = month - Number(war, "start");
        var losing = Math.Max(25, need * .6);
        var side = 3 - mine; // the computer side
        var waiting = Js.Or0(war.Get("offerAt")) > month;
        if (waiting && !(score * (side == 1 ? 1 : -1) >= EnforcedPeaceScore)) return;
        List<string>? keys;
        if (score >= need)
        {
            if (side != 1) return;
            keys = AiTerms(state, war, 1, score - need);
        }
        else if (score <= -losing || (age > 36 && score < -10))
        {
            if (side != 2) return;
            keys = AiTerms(state, war, 2, -score - losing);
        }
        else if (age > (Js.Truthy(war.Get("july")) ? 48 : 36))
        {
            if (Math.Abs(score) < 20) keys = null; // the old borders
            else if (score >= 20 && side == 1)
            {
                keys = LongWarTerms(state, war, 1);
                if (keys.Count == 0) keys = null;
            }
            else return;
        }
        else return;

        var enemy = Helpers.C(state, Js.Str(List(war, side == 1 ? "att" : "def")[0]))!;
        var name = Js.Str(enemy.Get("n"));
        var white = keys is null;
        var enforced = !white && score * (side == 1 ? 1 : -1) >= EnforcedPeaceScore;
        var text = white ? $"{name} offers to end the war on the old borders."
            : (enforced ? $"We are beaten. {name} dictates the peace: " : $"{name} offers peace on these terms: ") +
                string.Join("; ", PlayerLosses(state, war, side, keys!)) + ".";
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
                ["txt"] = white ? "The war goes on." : FormattableString.Invariant(
                    $"The war goes on. War weariness rises by {RefusalWeariness} and we lose {RefusalPrestige} prestige."),
            });
        if (!Events.CardOpen(state, new JsObject
            {
                ["kind"] = "dec",
                ["ctx"] = new JsObject
                {
                    ["a"] = "peace", ["w"] = war.Get("id"), ["side"] = (double)side,
                    ["keys"] = keys?.Cast<object?>().ToList(), ["white"] = white,
                },
                ["title"] = enforced ? $"{name} dictates peace" : $"{name} offers peace",
                ["txt"] = text, ["def"] = "yes", ["opts"] = options,
            })) return;
        war["offerAt"] = month + PeaceOfferGapMonths;
    }

    private static List<string> PlayerLosses(State state, JsObject war, int side, List<string> keys)
    {
        var goal = Object(war, "goal");
        var player = Js.Str(List(war, side == 1 ? "def" : "att")[0]);
        var losses = new List<string>();
        var given = new HashSet<string>();
        var annexed = false;
        string GiveUp(string id)
        {
            var province = Helpers.P(state, id)!;
            var owner = Js.Str(province.Get("o"));
            if (owner != player) return $"{Events.NameOf(state, owner)} gives up {province.Get("n")}";
            given.Add(id);
            return "we give up " + Js.Str(province.Get("n"));
        }
        foreach (var term in PeaceTerms(state, war, side).Where(term => keys.Contains(Js.Str(term.Get("key")))))
            switch (Js.Str(term.Get("k")))
            {
                case "goal":
                    var kind = Js.Str(goal.Get("k"));
                    annexed |= kind == "annex";
                    losses.Add(kind switch
                    {
                        "annex" => "our lands join theirs",
                        "conquer" or "colony" when Js.Truthy(goal.Get("prov")) => GiveUp(Js.Str(goal.Get("prov"))),
                        "puppet" => "we become their subject",
                        "humble" => "we pay them six months of income",
                        "contain" => "we give back our recent conquests",
                        "free" => "we free a people they champion",
                        _ => "they get what they went to war for (" + GoalName(state, war) + ")",
                    });
                    break;
                case "prov": losses.Add(GiveUp(Js.Str(term.Get("id")))); break;
                case "release":
                    var from = Js.Str(term.Get("from"));
                    var who = from == player ? "we let go of " : Events.NameOf(state, from) + " lets go of ";
                    losses.Add(Js.Str(term.Get("n")).Replace("Release ", who));
                    break;
                case "reps":
                    losses.Add(FormattableString.Invariant($"we pay a quarter of our income for {ReparationsYears} years"));
                    break;
                case "hum": losses.Add("we are humiliated"); break;
                case "sphere": losses.Add("the states in our sphere go free"); break;
            }
        // EndWar takes prestige from the loser whenever the war is not ended as a draw.
        if (side == 2 || keys.Contains("goal") || keys.Count == 0) losses.Add("we lose prestige");
        if (annexed || Helpers.ProvsOf(state, player).All(p => given.Contains(Js.Str(p.Get("id")))))
            losses.Add("with this our nation ends");
        return losses;
    }

    /// <summary>Applies the player's answer to a peace offer card.</summary>
    internal static void AnswerPeaceOffer(State state, JsObject context, bool accept)
    {
        var war = War.WarOf(state, context.Get("w"));
        if (war is null || !LeadersAlive(state, war)) return;
        var side = (int)Number(context, "side");
        var white = Js.Truthy(context.Get("white"));
        if (!accept)
        {
            if (white) return;
            var player = Helpers.C(state, Js.Str(List(war, side == 1 ? "def" : "att")[0]));
            if (player is null) return;
            player["we"] = Math.Min(100, Js.Or0(player.Get("we")) + RefusalWeariness);
            player["pres"] = Math.Max(0, Number(player, "pres") - RefusalPrestige);
            return;
        }

        if (white)
        {
            EndWar(state, war, "white");
            return;
        }

        var keys = List(context, "keys").Select(key => Js.Str(key)).ToList();
        if (keys.Count == 0) EndWar(state, war, side == 1 ? "att" : "def");
        else ApplyPeaceDeal(state, war, side, keys);
    }
}
