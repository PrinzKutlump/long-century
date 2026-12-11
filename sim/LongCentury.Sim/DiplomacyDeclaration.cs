#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Diplomacy
{
    public static JsObject? DeclareWar(State state, string attackerTag, string defenderTag, object? requested)
    {
        var attacker = Helpers.C(state, attackerTag);
        var defender = Helpers.C(state, defenderTag);
        var month = Number(state.G, "t");
        if (attacker is null || defender is null || SharesWar(attacker, defender) ||
            Js.Or0(Object(attacker, "truce").Get(defenderTag)) > month) return null;

        var goal = requested is string key ? new JsObject { ["k"] = key } : requested as JsObject;
        var original = goal?.Get("k");
        var kind = Js.StrictEquals(original, "conquest") ? "conquer" : Js.Str(original);
        var provinceId = goal?.Get("prov") is { } id && id is not JsUndefined ? id : goal?.Get("p") ?? JsUndefined.Value;
        var province = Helpers.P(state, Js.Str(provinceId));
        var rules = (JsObject)Tables.Get("WARGOALS");
        if (goal is null || !rules.ContainsKey(kind) ||
            ((Js.Truthy(provinceId) || kind is "conquer" or "colony") && province is null))
        {
            Money.Msg(state, "diplomacy", "War declaration refused: invalid war goal or target province.");
            return null;
        }

        if (!Js.StrictEquals(kind, original) || !Js.StrictEquals(provinceId, goal.Get("prov")) || !Js.Truthy(goal.Get("tag")))
        {
            var normalized = new JsObject();
            foreach (var (name, value) in goal) normalized[name] = value;
            normalized["k"] = kind;
            normalized["tag"] = Js.Truthy(goal.Get("tag")) ? goal.Get("tag") : defenderTag;
            normalized["prov"] = provinceId;
            goal = normalized;
        }

        var historic = Js.Truthy(goal.Get("hist"));
        if (!historic && !Js.Truthy(goal.Get("cong")) && kind != "contain")
        {
            var handled = false;
            JsObject? crisisWar = null;
            TryDeclarationCrisis(state, attacker, defender, goal, ref handled, ref crisisWar);
            if (handled) return crisisWar;
        }

        var war = new JsObject
        {
            ["id"] = NextWarId(state), ["att"] = new List<object?>(), ["def"] = new List<object?>(),
            ["goal"] = goal, ["ws"] = 0.0, ["start"] = state.G.Get("t"),
        };
        List(state.G, "wars").Add(war);
        JoinWar(state, war, attackerTag, 1);
        JoinWar(state, war, defenderTag, 2);
        var attacking = List(war, "att");
        var defending = List(war, "def");
        if (!Js.Truthy(goal.Get("managed")))
        {
            foreach (var member in List(defender, "ally").Cast<string>())
                if (Helpers.C(state, member) is { } ally && Js.Truthy(ally.Get("alive")) &&
                    !(Number(Object(ally, "truce"), attackerTag) > month) && Helpers.Rng(state) < .85 && member != attackerTag)
                    JoinWar(state, war, member, 2);

            if (defender["sphere"] is string patron && patron.Length > 0 && Helpers.C(state, patron) is not null && patron != attackerTag)
                JoinWar(state, war, patron, 2);

            foreach (var member in List(attacker, "ally").Cast<string>())
                if (Helpers.C(state, member) is { } ally && Js.Truthy(ally.Get("alive")) && !defending.Contains(member) &&
                    Number(Object(attacker, "rel"), member) > 40 && Helpers.Rng(state) < .6)
                    JoinWar(state, war, member, 1);
            CallCoalitions(state, war, attackerTag, defenderTag, goal);
        }
        if (!historic)
        {
            attacker["guar"] = (attacker["guar"] as List<object?> ?? []).Where(tag => !Js.StrictEquals(tag, defenderTag)).ToList();
            foreach (var guarantor in Guarantors(state, defenderTag))
            {
                if (guarantor == attackerTag || attacking.Contains(guarantor) || defending.Contains(guarantor)) continue;
                var country = Helpers.C(state, guarantor)!;
                if (Js.Or0(Object(country, "truce").Get(attackerTag)) > month) continue;
                if (Helpers.Rng(state) < .85) JoinWar(state, war, guarantor, 2);
                else
                {
                    Object(country, "rel")[defenderTag] = Relation(country, defenderTag) - 30;
                    country["pres"] = Math.Max(0, Number(country, "pres") - 2);
                }
            }
        }
        var infamy = historic ? 0 : Number((JsObject)rules[kind]!, "inf") * .4 *
            (Js.Truthy(goal.Get("fab")) ? 1.5 : 1) * (Js.Truthy(goal.Get("prov")) && IsKinProvince(attacker, province) ? .6 : 1);
        attacker["infamy"] = Number(attacker, "infamy") + infamy;
        var hostility = Math.Min(Number(Object(attacker, "rel"), defenderTag), -80);
        Object(attacker, "rel")[defenderTag] = hostility;
        Object(defender, "rel")[attackerTag] = hostility;
        foreach (var (tag, row) in state.Nations)
        {
            if (tag == attackerTag || row is not JsObject country || country["rel"] is not JsObject relations) continue;
            relations[attackerTag] = Js.Or0(relations.Get(attackerTag)) - infamy;
        }
        DiplomacyLog(state, "war", $"{attacker.Get("n")} declares war on {defender.Get("n")} ({GoalName(state, war)}).");
        return war;
    }

    // The congress rules supply this declaration branch in GD13d.
    static partial void TryDeclarationCrisis(State state, JsObject attacker, JsObject defender, JsObject goal,
        ref bool handled, ref JsObject? war);

    internal static IEnumerable<string> Guarantors(State state, string target)
    {
        foreach (var (tag, row) in state.Nations)
            if (row is JsObject country && Js.Truthy(country.Get("alive")) && country["guar"] is List<object?> guarantees &&
                guarantees.Contains(target)) yield return tag;
    }

    private static void CallCoalitions(State state, JsObject war, string attacker, string defender, JsObject goal)
    {
        if (Js.Truthy(goal.Get("hist")) || state.G["coal"] is not JsObject coalitions) return;
        if (coalitions[attacker] is JsObject againstAttacker) Call(againstAttacker, attacker, defender, 2, .8);
        if (Js.StrictEquals(goal.Get("k"), "contain") && coalitions[defender] is JsObject againstDefender)
            Call(againstDefender, defender, null, 1, .7);

        void Call(JsObject coalition, string rival, string? excluded, int side, double chance)
        {
            foreach (var member in List(coalition, "mem").Cast<string>())
            {
                var country = Helpers.C(state, member);
                if (country is null || !Js.Truthy(country.Get("alive")) || member == excluded ||
                    List(war, "att").Contains(member) || List(war, "def").Contains(member) || List(country, "war").Count >= 2 ||
                    Js.Or0(Object(country, "truce").Get(rival)) > Number(state.G, "t")) continue;
                if (Helpers.Rng(state) < chance) CallIntoWar(state, war, member, side);
            }
        }
    }

    private static void CallIntoWar(State state, JsObject war, string member, int side)
    {
        var country = Helpers.C(state, member)!;
        if (Js.StrictEquals(member, state.G.Get("player")) && !Js.Truthy(country.Get("ai")) && !Js.Truthy(state.G.Get("card")))
        {
            var first = Js.Str(List(war, "att")[0]);
            var second = Js.Str(List(war, "def")[0]);
            var attacker = Js.Str(Helpers.C(state, first)!.Get("n"));
            var defender = Js.Str(Helpers.C(state, second)!.Get("n"));
            var ally = side == 1 ? attacker : defender;
            const string title = "Called into a war";
            state.G["card"] = new JsObject
            {
                ["t"] = state.G.Get("t"), ["kind"] = "dec",
                ["ctx"] = new JsObject { ["a"] = "join", ["w"] = war.Get("id"), ["t"] = member, ["side"] = (double)side },
                ["title"] = title, ["txt"] = $"{attacker} and {defender} are at war, and {ally} calls on us.", ["def"] = "yes",
                ["opts"] = new List<object?>
                {
                    new JsObject { ["k"] = "yes", ["label"] = "Join the war", ["txt"] = $"We enter the war on {ally}'s side, as an allied nation would." },
                    new JsObject { ["k"] = "no", ["label"] = "Stay out", ["txt"] = "We stay neutral. No war, no gains." },
                },
            };
            Money.Msg(state, "politics", "A decision awaits: " + title + ".");
            return;
        }

        JoinWar(state, war, member, side);
    }

    public static void PurgeWars(State state)
    {
        var removed = false;
        foreach (var war in List(state.G, "wars").Cast<JsObject>().ToArray())
        {
            bool Active(object? tag) => Helpers.C(state, Js.Str(tag)) is { } country && Js.Truthy(country.Get("alive"));
            war["att"] = List(war, "att").Where(Active).ToList();
            war["def"] = List(war, "def").Where(Active).ToList();
            if (List(war, "att").Count > 0 && List(war, "def").Count > 0) continue;
            state.G["wars"] = List(state.G, "wars").Where(w => !ReferenceEquals(w, war)).ToList();
            removed = true;
        }
        if (!removed) return;
        foreach (var (_, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (List(country, "war").Count > 0)
                country["war"] = List(country, "war").Where(id => War.WarOf(state, id) is not null).ToList();
        }
    }
}
