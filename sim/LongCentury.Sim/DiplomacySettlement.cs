#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Diplomacy
{
    private static void DiplomacyLog(State state, string category, string text)
    {
        Money.Msg(state, category, text);
        List(state.G, "log").Insert(0, new JsObject { ["t"] = state.G.Get("t"), ["txt"] = text });
    }

    private static bool IsKinProvince(JsObject? country, JsObject? province)
    {
        if (country is null || province is null) return false;
        var tag = Js.Str(country.Get("tag"));
        if (List(province, "core").Contains(tag)) return true;
        var cultures = new Dictionary<string, double>(StringComparer.Ordinal);
        string? largest = null;
        foreach (var pop in List(province, "pops").Cast<JsObject>())
        {
            var culture = Js.Str(pop.Get("c"));
            cultures[culture] = Js.Or0(cultures.GetValueOrDefault(culture)) + Number(pop, "n");
            if (string.IsNullOrEmpty(largest) || cultures[culture] > cultures[largest]) largest = culture;
        }
        return largest is not null && (Js.StrictEquals(largest, country.Get("cul")) ||
            (country["acc"] is List<object?> accepted && accepted.Contains(largest)) ||
            (((JsObject)Tables.Get("UNIFY_OF"))[tag] is List<object?> union && union.Contains(largest)));
    }

    private static double ConquestInfamy(JsObject? attacker, JsObject? oldOwner, double share, double factor = 1, JsObject? province = null) =>
        (1.5 + 14 * Math.Min(1, share)) * (oldOwner is not null && Js.Truthy(oldOwner.Get("civ")) ? 1 : .7) *
        factor * (IsKinProvince(attacker, province) ? .4 : 1);

    public static void TakeProvince(State state, JsObject province, string tag, JsObject? war)
    {
        var originalTag = Js.Str(province.Get("o"));
        var original = Helpers.C(state, originalTag);
        var conqueror = Helpers.C(state, tag);
        var share = Number(province, "pop") / Math.Max(1, original is null ? 1 : Helpers.PopOf(state, originalTag));
        var kin = IsKinProvince(conqueror, province);
        if (original is not null) original["lostLand"] = state.G.Get("t");
        Politics.TransferProvince(state, province, tag);

        var goal = war?["goal"] as JsObject;
        if (conqueror is null || original is null || originalTag == tag ||
            (war is not null && (Js.Truthy(war.Get("civil")) || Js.Truthy(goal?.Get("hist"))))) return;
        var factor = (Js.StrictEquals(goal?.Get("k"), "colony") ? .4 : 1) * (kin ? .4 : 1);
        conqueror["infamy"] = Number(conqueror, "infamy") + ConquestInfamy(conqueror, original, share, factor);
        NoteGain(state, conqueror, province, originalTag);
    }

    /// <summary>noteGain(A,id,from): remember a province gained, keeping the last fourteen.</summary>
    private static void NoteGain(State state, JsObject conqueror, JsObject province, string from)
    {
        var gains = conqueror["gains"] as List<object?> ?? new List<object?>();
        conqueror["gains"] = gains;
        gains.Add(new JsObject
        {
            ["id"] = province.Get("id"), ["from"] = from, ["t"] = state.G.Get("t"),
        });
        if (gains.Count > 14) gains.RemoveAt(0);
    }

    private static bool RestoreNation(State state, string tag, List<string> provinces)
    {
        var country = Helpers.C(state, tag);
        if (country is null || provinces.Count == 0) return false;
        if (!Js.Truthy(country.Get("alive")))
        {
            country["alive"] = true;
            country["war"] = new List<object?>();
            country["truce"] = new JsObject();
            country["ally"] = new List<object?>();
            country["sphere"] = null;
            country["overlord"] = null;
            country["infamy"] = 0.0;
            country["we"] = 0.0;
            country["fab"] = new List<object?>();
            country["pres"] = Math.Max(Number(country, "pres"), 8);
            country["gains"] = new List<object?>();
        }
        foreach (var id in provinces) Politics.TransferProvince(state, Helpers.P(state, id)!, tag);
        var land = Helpers.ProvsOf(state, tag);
        if (land.Count == 0)
        {
            country["alive"] = false;
            return false;
        }
        if (!land.Any(p => Js.StrictEquals(p.Get("id"), country.Get("cap")))) country["cap"] = land[0].Get("id");
        country["tr"] = Math.Max(Number(country, "tr"), 3000);
        var armies = List(state.G, "armies");
        if (!armies.Cast<JsObject>().Any(a => Js.StrictEquals(a.Get("o"), tag) && !Js.Truthy(a.Get("naval"))))
        {
            var army = Military.NewArmy(state, tag, Js.Str(country.Get("cap")), false);
            for (var i = 0; i < 3 + land.Count; i++)
                List(army, "u").Add(new JsObject { ["k"] = "inf", ["str"] = 1.0, ["org"] = 1.0 });
            armies.Add(army);
        }
        foreach (var (other, row) in state.Nations)
        {
            if (other == tag) continue;
            Object(country, "rel")[other] = Relation(country, other);
            var partner = (JsObject)row!;
            Object(partner, "rel")[tag] = Relation(partner, tag);
        }
        Money.Msg(state, "diplomacy", $"{country.Get("n")} is restored to independence.");
        return true;
    }

    /// <summary>How far back a beaten conqueror must return what it took.</summary>
    public const int ContainedReturnMonths = 300;

    private static void ContainmentSettlement(State state, JsObject target)
    {
        var tag = Js.Str(target.Get("tag"));
        var month = Number(state.G, "t");
        var gains = target["gains"] as List<object?> ?? new List<object?>();
        var back = gains.Cast<JsObject>().Where(gain => month - Number(gain, "t") < ContainedReturnMonths &&
            Js.StrictEquals(Helpers.P(state, Js.Str(gain.Get("id")))!.Get("o"), tag)).ToArray();
        var dormant = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var returned = 0;
        foreach (var gain in back)
        {
            var from = Js.Str(gain.Get("from"));
            var id = Js.Str(gain.Get("id"));
            var former = Helpers.C(state, from);
            if (former is null || from == tag) continue;
            if (Js.Truthy(former.Get("alive")))
            {
                Politics.TransferProvince(state, Helpers.P(state, id)!, from);
                returned++;
            }
            else
            {
                if (!dormant.TryGetValue(from, out var claims)) dormant.Add(from, claims = []);
                claims.Add(id);
            }
        }
        foreach (var (from, ids) in dormant)
            if (RestoreNation(state, from, ids)) returned += ids.Count;

        target["gains"] = gains.Cast<JsObject>().Where(gain =>
            Js.StrictEquals(Helpers.P(state, Js.Str(gain.Get("id")))!.Get("o"), tag)).Cast<object?>().ToList();
        target["infamy"] = Math.Max(0, Number(target, "infamy") * .7);
        state.G["contained"] = Js.Or0(state.G.Get("contained")) + 1;
        var concession = returned == 0 ? "its ambitions" : FormattableString.Invariant($"{returned} recent conquest{(returned > 1 ? "s" : "")}");
        DiplomacyLog(state, "diplomacy", $"{target.Get("n")} is forced to give up {concession}; its infamy falls.");
    }

    public static void EndWar(State state, JsObject war, string winner)
    {
        var wars = List(state.G, "wars");
        if (!wars.Contains(war)) return;
        var attackers = List(war, "att");
        var defenders = List(war, "def");
        var attacker = Helpers.C(state, Js.Str(attackers.FirstOrDefault()));
        var defender = Helpers.C(state, Js.Str(defenders.FirstOrDefault()));
        var goal = Object(war, "goal");
        if (attacker is not null && defender is not null)
        {
            var attackerHistory = attacker["lastWar"] as JsObject ?? new JsObject();
            var defenderHistory = defender["lastWar"] as JsObject ?? new JsObject();
            attacker["lastWar"] = attackerHistory;
            defender["lastWar"] = defenderHistory;
            var month = state.G.Get("t");
            attackerHistory[Js.Str(defender.Get("tag"))] = new JsObject
            {
                ["t"] = month, ["res"] = winner == "att" ? "won" : winner == "def" ? "lost" : "draw",
            };
            defenderHistory[Js.Str(attacker.Get("tag"))] = new JsObject
            {
                ["t"] = month, ["res"] = winner == "def" ? "won" : winner == "att" ? "lost" : "draw",
            };
        }
        if (winner == "att" && attacker is not null && defender is not null && Js.Truthy(attacker.Get("alive")))
        {
            var target = Helpers.C(state, Js.Str(goal.Get("tag"))) ?? defender;
            var tag = Js.Str(attacker.Get("tag"));
            var key = Js.Str(goal.Get("k"));
            var province = Js.Truthy(goal.Get("prov")) ? Helpers.P(state, Js.Str(goal.Get("prov"))) : null;
            if (key == "annex")
            {
                if (!Js.Truthy(war.Get("civil")) && !Js.Truthy(goal.Get("hist")))
                {
                    attacker["infamy"] = Number(attacker, "infamy") +
                        ConquestInfamy(attacker, defender, 1, Js.Truthy(defender.Get("civ")) ? 2.2 : 1);
                    foreach (var gained in Helpers.ProvsOf(state, Js.Str(defender.Get("tag"))))
                        NoteGain(state, attacker, gained, Js.Str(defender.Get("tag")));
                }
                Events.AnnexAll(state, tag, Js.Str(defender.Get("tag")));
                if (Js.Truthy(war.Get("civil")))
                {
                    ((JsObject)attacker["reforms"]!)["slavery"] = 2.0;
                    Money.Msg(state, "politics", "The Union is restored. Slavery is abolished.");
                }
            }
            // JS endWar wrapper (src/events.js 81-82): unification route, then the German war step, before the goal handling.
            if (Js.Truthy(war.Get("unify")))
            {
                if (state.G.Get("unif") is not JsObject routes) state.G["unif"] = routes = new JsObject();
                routes[Js.Str(war.Get("unify"))] = tag;
            }
            if (Js.Truthy(war.Get("german")))
            {
                if (Events.Alive(state, War.Ids.Han)) Events.ToAnnex(state, tag, War.Ids.Han, "The German war is won");
                foreach (var sphereTag in new[] { War.Ids.Sax, War.Ids.Bav, War.Ids.Wur })
                    if (Events.Alive(state, sphereTag)) Events.ToSphere(state, sphereTag, tag);
            }
            if ((key is "conquer" or "colony") && province is not null && Js.Truthy(province.Get("o")) && defenders.Contains(province.Get("o")))
                TakeProvince(state, province, tag, war);
            else if (key == "puppet" && Js.Truthy(target.Get("alive")))
            {
                target["overlord"] = tag;
                target["sphere"] = tag;
                if (!Js.Truthy(goal.Get("hist")))
                    attacker["infamy"] = Number(attacker, "infamy") + ConquestInfamy(attacker, target, 1, .6);
            }
            else if (key == "contain") ContainmentSettlement(state, target);
            else if (key == "humble")
            {
                attacker["pres"] = Number(attacker, "pres") + 8;
                target["pres"] = Math.Max(0, Number(target, "pres") - 8);
                var payment = Math.Min(Number(target, "tr"), Js.Or0(Object(target, "stat").Get("inc")) * 6);
                target["tr"] = Number(target, "tr") - payment;
                attacker["tr"] = Number(attacker, "tr") + payment;
            }
            else if (key == "free" && Js.Truthy(goal.Get("cul")))
            {
                var culture = Js.Str(goal.Get("cul"));
                if (Tables.List("DORMANT").Cast<List<object?>>().Any(d => Js.StrictEquals(d[5], culture)))
                {
                    foreach (var p in Helpers.ProvsOf(state, Js.Str(target.Get("tag"))))
                    {
                        var population = Helpers.Sum(List(p, "pops").Cast<JsObject>().Where(q => Js.StrictEquals(q.Get("c"), culture)), q => Number(q, "n"));
                        if (population / Math.Max(1, Number(p, "pop")) > .4) p["_free"] = 1.0;
                    }
                    Politics.RebelWin(state, target, "N:" + culture);
                }
            }
            attacker["pres"] = Number(attacker, "pres") + 5;
            target["pres"] = Math.Max(0, Number(target, "pres") - 5);
        }
        else if (winner == "def" && attacker is not null && defender is not null)
        {
            defender["pres"] = Number(defender, "pres") + 5;
            attacker["pres"] = Math.Max(0, Number(attacker, "pres") - 5);
        }

        var participants = attackers.Concat(defenders).ToArray();
        foreach (var province in state.PList)
        {
            var controller = province.Get("ctl");
            var owner = province.Get("o");
            if (Js.Truthy(controller) && !Js.StrictEquals(controller, owner) && participants.Contains(controller) && participants.Contains(owner))
                province["ctl"] = owner;
        }
        foreach (var member in participants)
        {
            var country = Helpers.C(state, Js.Str(member));
            if (country is null) continue;
            country["war"] = List(country, "war").Where(id => !Js.StrictEquals(id, war.Get("id"))).ToList();
            foreach (var enemy in attackers.Contains(member) ? defenders : attackers)
                Object(country, "truce")[Js.Str(enemy)] = Number(state.G, "t") + 60;
        }
        state.G["wars"] = wars.Where(w => !ReferenceEquals(w, war)).ToList();
        var outcome = winner switch
        {
            "att" => $": {attacker?.Get("n")} wins.",
            "def" => $": {defender?.Get("n")} holds.",
            _ => ", status quo.",
        };
        DiplomacyLog(state, "diplomacy", $"{attacker?.Get("n") ?? "?"} and {defender?.Get("n") ?? "?"} make peace{outcome}");
    }
}
