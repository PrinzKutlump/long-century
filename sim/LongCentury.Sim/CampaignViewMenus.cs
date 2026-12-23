#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>B606: what the old Military, Diplomacy and Trade pages showed (src/ui3.js pgMil,
/// src/ui4.js pgDip). Read only: nothing here may write to the state.</summary>
internal static class CampaignViewMenus
{
    internal static void Populate(State state, JsObject view)
    {
        if (state.Player is not string tag || Helpers.C(state, tag) is not { } country) return;
        if (country.Get("tech") is not JsObject || country.Get("rel") is not JsObject || state.G.Get("armies") is not List<object?>) return;
        view["menus"] = new JsObject
        {
            ["names"] = Names(state),
            ["military"] = CampaignViewForces.Build(state, country, tag),
            ["nations"] = Nations(state, country, tag),
            ["powers"] = Ranked(state).Take(10).Cast<object?>().ToList(),
            ["claims"] = Claims(state, country),
            ["wars"] = Wars(state, tag),
            ["trade"] = Trade(state, country, tag),
        };
    }

    private static JsObject Names(State state)
    {
        var names = new JsObject();
        foreach (var (tag, row) in state.Nations)
            if (row is JsObject nation) names[tag] = Js.Str(nation.Get("n"));
        return names;
    }

    private static IEnumerable<string> Ranked(State state) =>
        state.G.Get("rank") is List<object?> rank ? rank.Select(t => Js.Str(t)) : [];

    private static JsObject Nations(State state, JsObject country, string player)
    {
        var rank = Ranked(state).ToList();
        var brigades = new Dictionary<string, double>(StringComparer.Ordinal);
        var ships = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var army in ((List<object?>)state.G["armies"]!).Cast<JsObject>())
        {
            if (Js.Truthy(army.Get("reb"))) continue;
            var into = Js.Truthy(army.Get("naval")) ? ships : brigades;
            var owner = Js.Str(army.Get("o"));
            into[owner] = into.GetValueOrDefault(owner) + ((List<object?>)army["u"]!).Count;
        }

        var governments = (JsObject)Tables.Get("GOVS");
        var result = new JsObject();
        foreach (var (tag, row) in state.Nations)
        {
            if (row is not JsObject nation || !Js.Truthy(nation.Get("alive"))) continue;
            var score = nation.Get("score") as JsObject;
            var government = governments.Get(Js.Str(nation.Get("gov"))) as JsObject;
            var entry = new JsObject
            {
                ["n"] = Js.Str(nation.Get("n")),
                ["gov"] = government is null ? "" : Js.Str(government.Get("n")),
                ["great"] = Diplomacy.IsGreatPower(state, tag),
                ["pop"] = Helpers.PopOf(state, tag),
                ["provinces"] = (double)Helpers.ProvsOf(state, tag).Count,
                ["rank"] = (double)(rank.IndexOf(tag) + 1),
                ["pres"] = Js.Or0(nation.Get("pres")),
                ["industry"] = Js.Or0(score?.Get("ind")),
                ["military"] = Js.Or0(score?.Get("mil")),
                ["brigades"] = brigades.GetValueOrDefault(tag),
                ["ships"] = ships.GetValueOrDefault(tag),
            };
            if (tag != player && nation.Get("rel") is JsObject && nation.Get("ally") is List<object?>)
                entry["asks"] = new JsObject
                {
                    ["improve"] = Diplomacy.ImproveAsk(state, country, tag),
                    ["ally"] = Diplomacy.AllianceAsk(state, country, tag),
                    ["guarantee"] = Diplomacy.GuaranteeAsk(state, country, tag),
                    ["influence"] = Diplomacy.InfluenceAsk(state, country, tag),
                };
            result[tag] = entry;
        }

        return result;
    }

    private static List<object?> Claims(State state, JsObject country)
    {
        var goals = (JsObject)Tables.Get("WARGOALS");
        var result = new List<object?>();
        foreach (var claim in Diplomacy.ClaimsForScreen(state, country))
        {
            if (Js.Truthy(claim.Get("prov")))
                claim["provName"] = Helpers.P(state, Js.Str(claim.Get("prov")))?.Get("n");
            claim["goal"] = (goals.Get(Js.Str(claim.Get("k"))) as JsObject)?.Get("n");
            claim["chance"] = Diplomacy.WinChance(state, country, claim);
            result.Add(claim);
        }

        return result;
    }

    private static List<object?> Wars(State state, string tag)
    {
        var goals = (JsObject)Tables.Get("WARGOALS");
        var result = new List<object?>();
        if (state.G.Get("wars") is not List<object?> wars) return result;
        foreach (var war in wars.OfType<JsObject>())
        {
            var attackers = ((List<object?>)war["att"]!).Select(t => Js.Str(t)).ToList();
            var defenders = ((List<object?>)war["def"]!).Select(t => Js.Str(t)).ToList();
            var attacks = attackers.Contains(tag);
            if (!attacks && !defenders.Contains(tag)) continue;
            var goal = war.Get("goal") as JsObject;
            var kind = goal is null ? null : goals.Get(Js.Str(goal.Get("k"))) as JsObject;
            var province = goal is not null && Js.Truthy(goal.Get("prov")) ? Helpers.P(state, Js.Str(goal.Get("prov"))) : null;
            result.Add(new JsObject
            {
                ["id"] = war.Get("id"),
                ["foes"] = (attacks ? defenders : attackers).Cast<object?>().ToList(),
                ["score"] = Js.Or0(war.Get("ws")) * (attacks ? 1 : -1),
                ["need"] = Js.Or0(kind?.Get("ws")),
                ["goal"] = kind is null ? "" : Js.Str(kind.Get("n")),
                ["province"] = province is null ? "" : Js.Str(province.Get("n")),
                ["months"] = Js.Num(state.G.Get("t")) - Js.Num(war.Get("start")),
                ["lead"] = attackers[0] == tag || defenders[0] == tag,
            });
        }

        return result;
    }

    private static JsObject Trade(State state, JsObject country, string tag)
    {
        var goods = (JsObject)Tables.Get("GOODS");
        var prices = state.G.Get("price") as JsObject;
        var market = new List<object?>();
        foreach (var good in Tables.List("GK").Select(g => Js.Str(g)))
        {
            if (!Investment.GoodOk(country, good)) continue;
            var row = (JsObject)goods[good]!;
            market.Add(new JsObject
            {
                ["id"] = good, ["n"] = row.Get("n"), ["base"] = row.Get("p"), ["price"] = prices?.Get(good),
                ["imported"] = Js.Or0((country.Get("impSh") as JsObject)?.Get(good)),
                ["short"] = (country.Get("fill") as JsObject)?.Get(good) is double fill && fill < .95,
            });
        }

        var lead = Js.Truthy(country.Get("sphere")) ? Helpers.C(state, Js.Str(country.Get("sphere"))) : null;
        var followers = state.Nations.Count(pair => pair.Value is JsObject nation &&
            Js.Truthy(nation.Get("alive")) && Js.StrictEquals(nation.Get("sphere"), tag));
        return new JsObject
        {
            ["market"] = market,
            ["leader"] = lead is null ? "" : Js.Str(lead.Get("n")),
            ["followers"] = (double)followers,
        };
    }
}
