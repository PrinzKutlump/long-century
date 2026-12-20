#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Diplomacy
{
    static partial void TryDeclarationCrisis(State state, JsObject attacker, JsObject defender, JsObject goal,
        ref bool handled, ref JsObject? war)
    {
        var a = Js.Str(attacker.Get("tag"));
        var d = Js.Str(defender.Get("tag"));
        if (!IsGreatPower(state, a) || Js.Truthy(state.G.Get("card"))) return;
        var sphere = defender["sphere"] as string;
        var eligible = IsGreatPower(state, d) || Guarantors(state, d).Any(g => g != a) ||
            (!string.IsNullOrEmpty(sphere) && sphere != a && IsGreatPower(state, sphere));
        if (!eligible || Helpers.Rng(state) >= Js.Num(Tables.Get("CONG_P"))) return;
        var result = OpenCongress(state, attacker, defender, goal);
        if (result is null) return;
        handled = true;
        war = result["w"] as JsObject;
    }

    private static bool HumanDiplomat(State state, string tag) =>
        tag.Length > 0 && Js.StrictEquals(tag, state.G.Get("player")) &&
        Helpers.C(state, tag) is { } country && !Js.Truthy(country.Get("ai"));

    private static string NationName(State state, string tag) =>
        tag == War.Ids.Reb ? "the rebels" : Helpers.C(state, tag) is { } country ? Js.Str(country.Get("n")) : tag;

    public static JsObject CongressContext(State state, JsObject attacker, JsObject defender, JsObject goal)
    {
        var a = Js.Str(attacker.Get("tag"));
        var d = Js.Str(defender.Get("tag"));
        var backA = new List<object?>();
        var backD = new List<object?>();
        var coalition = (state.G["coal"] as JsObject)?[a] as JsObject;
        var supporters = Guarantors(state, d).ToHashSet(StringComparer.Ordinal);
        var strengthA = Backing(state, a, d);
        var strengthD = Backing(state, d, a) + 1;
        foreach (var tag in GreatPowers(state).Cast<string>())
        {
            if (tag == a || tag == d || Helpers.C(state, tag) is not { } power || !Js.Truthy(power.Get("alive"))) continue;
            var withA = List(attacker, "ally").Contains(tag) || Js.StrictEquals(attacker.Get("sphere"), tag);
            var inCoalition = coalition is not null && List(coalition, "mem").Contains(tag);
            var guarantee = supporters.Contains(tag);
            var sphere = Js.StrictEquals(defender.Get("sphere"), tag);
            var withD = List(defender, "ally").Contains(tag) || sphere || guarantee || inCoalition;
            var relationA = Relation(power, a);
            var relationD = Relation(power, d);
            var supportA = relationA + (withA ? 50 : 0) - (relationD > 30 ? 10 : 0);
            var supportD = relationD + (withD ? 50 : 0) + (guarantee ? 30 : 0) + (sphere ? 40 : 0) +
                (inCoalition ? 30 : 0) + (relationA < -30 ? 15 : 0) + (Number(attacker, "infamy") > Js.Num(Tables.Get("COAL_AT")) ? 20 : 0);
            if (supportA - supportD > 15)
            {
                backA.Add(tag);
                if (!withA) strengthA += Military.TotalLandStrength(state, tag) * .6;
            }
            else if (supportD - supportA > 15)
            {
                backD.Add(tag);
                if (!withD) strengthD += Military.TotalLandStrength(state, tag) * .6;
            }
        }
        var province = Js.Truthy(goal.Get("prov")) ? Helpers.P(state, Js.Str(goal.Get("prov"))) : null;
        var ratio = strengthA / strengthD * (province is not null && IsKinProvince(attacker, province) ? 1.4 : 1);
        var probability = ratio * ratio / (1 + ratio * ratio);
        var player = HumanDiplomat(state, a) ? 1 : HumanDiplomat(state, d) ? 2 : 0;
        return new JsObject
        {
            ["att"] = a, ["def"] = d,
            ["goal"] = new JsObject
            {
                ["k"] = goal.Get("k"), ["tag"] = goal.Get("tag"),
                ["prov"] = Js.Truthy(goal.Get("prov")) ? goal.Get("prov") : null,
                ["cul"] = Js.Truthy(goal.Get("cul")) ? goal.Get("cul") : null,
                ["fab"] = Js.Truthy(goal.Get("fab")),
            },
            ["backA"] = backA, ["backD"] = backD, ["p"] = probability, ["pl"] = (double)player,
            ["acc"] = Helpers.Clamp(player == 1 ? .25 + .6 * probability : .8 - .6 * probability, .1, .88),
        };
    }

    public static JsObject? OpenCongress(State state, JsObject attacker, JsObject defender, JsObject goal)
    {
        var context = CongressContext(state, attacker, defender, goal);
        var player = Number(context, "pl");
        var probability = Number(context, "p");
        if (player != 0)
        {
            if (Js.Truthy(state.G.Get("card"))) return null;
            var a = Js.Str(context.Get("att"));
            var d = Js.Str(context.Get("def"));
            var nameA = NationName(state, a);
            var nameD = NationName(state, d);
            var opposing = player == 1 ? nameD : nameA;
            var acceptance = Helpers.Round(Number(context, "acc") * 100);
            var estimate = Helpers.Round((player == 1 ? probability : 1 - probability) * 100);
            var options = new List<object?>();
            if (player == 1)
            {
                options.Add(Option("down", "Back down", "No war. We lose 4 prestige and cannot press this claim for two years."));
                options.Add(Option("comp", "Propose a compromise", FormattableString.Invariant(
                    $"We ask only for payment: {opposing} pays us a share of its income for two years and loses a little face. {acceptance}% chance they accept; if not, war.")));
            }
            else
            {
                var terms = Js.Truthy(goal.Get("prov"))
                    ? $"We hand over {Helpers.P(state, Js.Str(goal.Get("prov")))!.Get("n")}."
                    : "We pay a share of income for three years.";
                options.Add(Option("down", "Give way", "No war. " + terms + " We lose 6 prestige."));
                options.Add(Option("comp", "Offer a compromise", FormattableString.Invariant(
                    $"We pay a share of income for two years and lose 3 prestige. {acceptance}% chance {opposing} accepts; if not, war.")));
            }
            options.Add(Option("fight", "Fight", FormattableString.Invariant(
                $"War begins. Odds of winning about {estimate}%. Powers backing us join in most cases.")));

            var title = $"Crisis: {nameA} and {nameD}";
            var what = GoalName(state, new JsObject { ["goal"] = goal });
            var text = $"{nameA} is ready to go to war against {nameD} ({what}). The Great Powers call a congress first. " +
                $"Backing {nameA}: {Support("backA")}. Backing {nameD}: {Support("backD")}. " +
                FormattableString.Invariant($"Estimated odds that {nameA} wins a war: {Helpers.Round(probability * 100)}%.");
            state.G["card"] = new JsObject
            {
                ["t"] = state.G.Get("t"), ["kind"] = "cong", ["title"] = title, ["txt"] = text,
                ["opts"] = options, ["def"] = "fight", ["ctx"] = context,
            };
            Money.Msg(state, "politics", $"A decision awaits: {title}.");
            state.G["congN"] = Js.Or0(state.G.Get("congN")) + 1;
            return new JsObject { ["w"] = null };

            string Support(string key) => List(context, key).Count == 0 ? "no one" :
                string.Join(", ", List(context, key).Cast<string>().Select(tag => NationName(state, tag)));
        }

        state.G["congN"] = Js.Or0(state.G.Get("congN")) + 1;
        var weakAttacker = probability < .5;
        var weakest = weakAttacker ? probability : 1 - probability;
        var choice = "fight";
        if (Helpers.Rng(state) < .75 - weakest)
            choice = Helpers.Rng(state) < (weakAttacker ? .7 : .4) ? "down" : "comp";
        else if (weakest > .35 && Helpers.Rng(state) < .25) choice = "comp";
        return ResolveCongress(state, context, choice, weakAttacker ? 1 : 2);

        static JsObject Option(string key, string label, string text) => new() { ["k"] = key, ["label"] = label, ["txt"] = text };
    }

    public static JsObject ResolveCongress(State state, JsObject context, string choice, int who = 0)
    {
        var a = Js.Str(context.Get("att"));
        var d = Js.Str(context.Get("def"));
        var attacker = Helpers.C(state, a);
        var defender = Helpers.C(state, d);
        if (attacker is null || defender is null || !Js.Truthy(attacker.Get("alive")) || !Js.Truthy(defender.Get("alive")))
            return new JsObject { ["w"] = null };

        var player = Number(context, "pl");
        if (who == 0) who = Js.Truthy(player) ? (int)player : 1;
        var goal = Object(context, "goal");
        var nameA = NationName(state, a);
        var nameD = NationName(state, d);
        var month = Number(state.G, "t");
        if (choice == "comp")
        {
            var p = Number(context, "p");
            var acceptance = who == 1 ? Helpers.Clamp(.25 + .6 * p, .1, .88) : Helpers.Clamp(.8 - .6 * p, .1, .85);
            if (Helpers.Rng(state) >= (Js.Truthy(player) ? Number(context, "acc") : acceptance)) choice = "fight";
        }

        void Record(string result)
        {
            var log = state.G["congLog"] as List<object?> ?? [];
            state.G["congLog"] = log;
            log.Insert(0, new JsObject { ["t"] = state.G.Get("t"), ["att"] = a, ["def"] = d, ["out"] = result });
            if (log.Count > 12) log.RemoveRange(12, log.Count - 12);
        }

        void AddReparations(int duration)
        {
            var existing = defender["owes"] as List<object?> ?? [];
            defender["owes"] = existing.Append((object?)new JsObject
            {
                ["to"] = a, ["share"] = Js.Num(Tables.Get("REPS_SHARE")) * .6, ["until"] = month + duration,
            }).ToList();
        }

        if (choice == "down")
        {
            state.G["congDown"] = Js.Or0(state.G.Get("congDown")) + 1;
            string text;
            if (who == 1)
            {
                attacker["pres"] = Math.Max(0, Number(attacker, "pres") - 4);
                defender["pres"] = Number(defender, "pres") + 2;
                text = $"A congress meets. {nameA} backs down from its demands on {nameD}.";
            }
            else
            {
                defender["pres"] = Math.Max(0, Number(defender, "pres") - 6);
                attacker["pres"] = Number(attacker, "pres") + 4;
                var province = Js.Truthy(goal.Get("prov")) ? Helpers.P(state, Js.Str(goal.Get("prov"))) : null;
                if (province is not null && Js.StrictEquals(province.Get("o"), d))
                {
                    TakeProvince(state, province, a, null);
                    text = $"A congress meets. {nameD} gives up {province.Get("n")} to {nameA} without a war.";
                }
                else
                {
                    AddReparations(36);
                    text = $"A congress meets. {nameD} bows to {nameA} and agrees to pay reparations.";
                }
            }
            Object(attacker, "truce")[d] = month + 24;
            Object(attacker, "rel")[d] = Math.Min(Relation(attacker, d), -20);
            DiplomacyLog(state, "war", text);
            Record("down");
            return new JsObject { ["w"] = null };
        }
        if (choice == "comp")
        {
            AddReparations(24);
            defender["pres"] = Math.Max(0, Number(defender, "pres") - 3);
            attacker["pres"] = Number(attacker, "pres") + 2;
            Object(attacker, "truce")[d] = month + 24;
            Object(attacker, "rel")[d] = Math.Min(Relation(attacker, d), -30);
            DiplomacyLog(state, "war", $"A congress meets. {nameD} and {nameA} settle: {nameD} pays reparations for two years.");
            Record("comp");
            return new JsObject { ["w"] = null };
        }

        Money.Msg(state, "war", $"The congress breaks up without agreement; {nameA} and {nameD} go to war.");
        Record("fight");
        var declaredGoal = new JsObject();
        foreach (var (key, value) in goal) declaredGoal[key] = value;
        declaredGoal["cong"] = 1.0;
        var war = DeclareWar(state, a, d, declaredGoal);
        if (war is not null)
        {
            Invite("backA", d, 1);
            Invite("backD", a, 2);
        }
        return new JsObject { ["w"] = war };

        void Invite(string key, string enemy, int side)
        {
            foreach (var tag in List(context, key).Cast<string>())
            {
                var country = Helpers.C(state, tag)!;
                if (!Js.Truthy(country.Get("alive")) || List(war!, "def").Contains(tag) || List(war!, "att").Contains(tag) ||
                    Js.Or0(Object(country, "truce").Get(enemy)) > month || Helpers.Rng(state) >= .7) continue;
                CallIntoWar(state, war!, tag, side);
            }
        }
    }
}
