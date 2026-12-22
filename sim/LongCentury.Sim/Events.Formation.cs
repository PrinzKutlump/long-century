#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Events
{
    private static void FamineMonth(State state)
    {
        if (state.G.Get("famine") is not JsObject famine) return;
        var province = Helpers.P(state, Js.Str(famine.Get("p")))!;
        if (state.T > Js.Num(famine.Get("until")))
        {
            state.G["famine"] = null;
            return;
        }
        var silo = .35 + .1 * Projects.Bxl(province, "silo");
        foreach (var item in (List<object?>)province["pops"]!)
        {
            var group = (JsObject)item!;
            var kind = Js.Str(group.Get("t"));
            if (kind != Ids.Far && kind != Ids.Lab) continue;
            group["ld"] = Math.Min(Js.Num(group.Get("ld")), silo);
            if (state.T % 3 != 0) continue;
            var moved = Js.Num(group.Get("n")) * .006;
            group["n"] = Js.Num(group.Get("n")) - moved;
            var destination = Helpers.P(state, Ids.Nyc)!;
            if (!Js.StrictEquals(destination.Get("o"), Ids.Usa)) continue;
            var pops = (List<object?>)destination["pops"]!;
            var target = pops.Cast<JsObject>().FirstOrDefault(candidate =>
                    Js.StrictEquals(candidate.Get("t"), Ids.Cra) &&
                    Js.StrictEquals(candidate.Get("c"), group.Get("c"))) ??
                pops.Cast<JsObject>().FirstOrDefault(candidate =>
                    Js.StrictEquals(candidate.Get("t"), Ids.Far) &&
                    Js.StrictEquals(candidate.Get("c"), group.Get("c")));
            target ??= Society.FindOrCreatePop(destination, group, Ids.Far);
            target["n"] = Js.Num(target.Get("n")) + moved * .6;
        }
    }

    private static void UnifyMonth(State state)
    {
        var union = (JsObject)Tables.Get("UNIFY");
        foreach (var tag in new[] { Ids.Sar, Ids.Pru })
        {
            var country = Helpers.C(state, tag);
            if (country is null || !Js.Truthy(country.Get("alive")) || Js.Truthy(country.Get("formed"))) continue;
            var target = tag == Ids.Sar ? Ids.Ita : Ids.Ger;
            if (FormedAlive(state, target) || !UnifyOpen(state, target, country)) continue;
            var rule = (JsObject)union[target]!;
            var have = ((List<object?>)rule["need"]!).Count(id =>
            {
                var owner = Helpers.P(state, Js.Str(id))!.Get("o");
                return Js.StrictEquals(owner, tag) || (Js.Truthy(owner) &&
                    Js.StrictEquals(Helpers.C(state, Js.Str(owner))?.Get("sphere"), tag));
            });
            var needed = Js.Num(rule.Get("min"));
            if (tag == Ids.Pru && state.G.Get("ev") is JsObject seen &&
                Js.Truthy(seen.Get("germany3"))) needed -= 1;
            if (have < needed) continue;
            country["formed"] = null;
            FormNation(state, country, target);
        }
    }

    internal static void FormNation(State state, JsObject country, string target)
    {
        if (FormedAlive(state, target)) return;
        var dormant = Tables.List("DORMANT").Cast<List<object?>>()
            .First(row => Js.StrictEquals(row[0], target));
        var rule = (JsObject)((JsObject)Tables.Get("UNIFY"))[target]!;
        var asked = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in (List<object?>)rule["need"]!)
        {
            var province = Helpers.P(state, Js.Str(id))!;
            var owner = province.Get("o");
            if (!Js.Truthy(owner) || Js.StrictEquals(owner, country.Get("tag"))) continue;
            var ownerTag = Js.Str(owner);
            if (!Js.StrictEquals(Helpers.C(state, ownerTag)?.Get("sphere"), country.Get("tag")) ||
                asked.Contains(ownerTag)) continue;
            asked.Add(ownerTag);
            ToAnnex(state, Js.Str(country.Get("tag")), ownerTag,
                "The " + (target == Ids.Ita ? "Kingdom of Italy" : "German Empire") + " is proclaimed");
        }
        country["n"] = dormant[1];
        country["adj"] = dormant[2];
        country["col"] = dormant[3];
        country["formed"] = target;
        var accepted = (List<object?>)country["acc"]!;
        if (!Js.StrictEquals(country.Get("cul"), dormant[5]) && !accepted.Contains(dormant[5]))
            accepted.Add(dormant[5]);
        country["pres"] = Js.Num(country.Get("pres")) + 25;
        var text = target == Ids.Ita
            ? "Unification! The Kingdom of Italy is proclaimed."
            : "Unification! The German Empire is proclaimed.";
        Money.Msg(state, "politics", text);
        ((List<object?>)state.G["log"]!).Insert(0, new JsObject { ["t"] = state.G["t"], ["txt"] = text });
    }

}
