#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Diplomacy
{
    private static List<object?> List(JsObject value, string key) => (List<object?>)value[key]!;
    private static JsObject Object(JsObject value, string key) => (JsObject)value[key]!;
    private static double Number(JsObject value, string key) => Js.Num(value.Get(key));

    public static double PowerScore(State state, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        var goods = (JsObject)Tables.Get("GOODS");
        var industrial = Helpers.Sum(Helpers.ProvsOf(state, tag), province =>
            Helpers.Sum(List(province, "factories").Cast<JsObject>(), factory =>
                factory.Get("_out") is null or JsUndefined
                    ? Number(factory, "lv") * 550
                    : Number(factory, "_out") * Number((JsObject)goods[Js.Str(factory.Get("g"))]!, "p"))) / Js.Num(Tables.Get("IND_K"));
        var military = Helpers.Sum(List(state.G, "armies").Cast<JsObject>().Where(a =>
            Js.StrictEquals(a.Get("o"), tag) && !Js.Truthy(a.Get("reb"))),
            army => Helpers.Sum(List(army, "u").Cast<JsObject>(), unit => Military.MilitaryUnitStrength(country, unit))) / 6;
        var prestige = Number(country, "pres");
        country["score"] = new JsObject
        {
            ["pres"] = Helpers.Round(prestige), ["ind"] = Helpers.Round(industrial), ["mil"] = Helpers.Round(military),
        };
        return prestige + industrial + military;
    }

    public static void RankPowers(State state)
    {
        var powers = new List<(string Tag, double Rank)>();
        foreach (var (_, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (!Js.Truthy(country.Get("alive"))) continue;
            PowerScore(state, country);
            var score = Object(country, "score");
            powers.Add((Js.Str(country.Get("tag")), Number(score, "pres") + Number(score, "ind") * .2 + Number(score, "mil") * .2));
        }

        World.JsSort(powers, (a, b) => b.Rank - a.Rank);
        var ranked = powers.Select(p => p.Tag).ToArray();
        var recognized = ranked.Where(tag => Js.Truthy(Helpers.C(state, tag)!.Get("civ"))).ToArray();
        var great = recognized.Take(8).Cast<object?>().ToList();
        state.G["rank"] = ranked.Cast<object?>().ToList();
        state.G["gp"] = great;
        state.G["sec"] = recognized.Where(tag => !great.Contains(tag)).Take(8).Cast<object?>().ToList();
    }

    public static bool IsGreatPower(State state, string tag) =>
        state.G["gp"] is List<object?> great && great.Contains(tag);

    private static bool SharesWar(JsObject a, JsObject b) => List(a, "war").Any(id => List(b, "war").Contains(id));
    private static double Relation(JsObject from, string to) => Js.Or0(Object(from, "rel").Get(to));
    private static JsObject Verdict(bool ok, string why) => new() { ["ok"] = ok, ["why"] = why };
    private static JsObject Success(string text) => new() { ["ok"] = true, ["txt"] = text };

    /// <summary>Months before the same nation accepts another gift.</summary>
    public const int GiftGapMonths = 3;

    /// <summary>A Great Power costs three times as much to court, a secondary power twice.</summary>
    public static double GiftCost(State state, string target) => Js.Num(Tables.Get("IMPROVE_COST")) *
        (IsGreatPower(state, target) ? 3 : state.G["sec"] is List<object?> second && second.Contains(target) ? 2 : 1);

    /// <summary>Why these two cannot sign an alliance now, seen from the nation that is asked; null when nothing bars it.</summary>
    private static string? AllianceBar(State state, JsObject country, JsObject partner)
    {
        var tag = Js.Str(country.Get("tag"));
        var target = Js.Str(partner.Get("tag"));
        var hated = Js.Num(Tables.Get("COAL_AT"));
        if (IsGreatPower(state, target) && Js.Or0(country.Get("infamy")) > hated)
            return FormattableString.Invariant($"our conquests are too hated (infamy above {hated}).");
        if (IsGreatPower(state, tag) && Js.Or0(partner.Get("infamy")) > hated)
            return "their conquests are too hated for a Great Power to stand with them.";
        foreach (var other in List(country, "ally").Cast<string>())
            if (other != target && Helpers.C(state, other) is { } friend && Js.Truthy(friend.Get("alive")) &&
                Relation(partner, other) < -30)
                return $"we are allied to their rival, {friend.Get("n")}.";
        return null;
    }

    public static JsObject ImproveAsk(State state, JsObject country, string target)
    {
        var partner = Helpers.C(state, target)!;
        var relation = Helpers.Round(Relation(country, target));
        var cost = GiftCost(state, target);
        if (Number(country, "tr") < cost) return Verdict(false, FormattableString.Invariant($"We cannot spare {cost} for gifts and embassies."));
        if (SharesWar(country, partner)) return Verdict(false, "We are at war with them.");
        if (relation >= 190) return Verdict(false, "Relations are as good as they get.");
        var wait = Js.Or0((country["gifts"] as JsObject)?.Get(target)) + GiftGapMonths - Number(state.G, "t");
        if ((country["gifts"] as JsObject)?.Get(target) is not (null or JsUndefined) && wait > 0)
            return Verdict(false, FormattableString.Invariant($"Our last gift is still fresh. They will take another in {wait} month{(wait > 1 ? "s" : "")}."));
        return Verdict(true, FormattableString.Invariant($"Would accept: relations {relation} to {Math.Min(200, relation + 15)} (costs {cost})."));
    }

    public static JsObject Improve(State state, JsObject country, string target)
    {
        var preview = ImproveAsk(state, country, target);
        if (!Js.Truthy(preview.Get("ok"))) return preview;
        var partner = Helpers.C(state, target)!;
        var tag = Js.Str(country.Get("tag"));
        country["tr"] = Number(country, "tr") - GiftCost(state, target);
        var gifts = country["gifts"] as JsObject ?? new JsObject();
        country["gifts"] = gifts;
        gifts[target] = Number(state.G, "t");
        Object(country, "rel")[target] = Math.Min(200, Relation(country, target) + 15);
        Object(partner, "rel")[tag] = Math.Min(200, Relation(partner, tag) + 15);
        return Success($"Relations with {partner.Get("n")} improve.");
    }

    public static JsObject AllianceAsk(State state, JsObject country, string target)
    {
        var partner = Helpers.C(state, target)!;
        var tag = Js.Str(country.Get("tag"));
        var standing = Helpers.Round(Relation(partner, tag));
        if (List(country, "ally").Contains(target)) return Verdict(false, "Already allied.");
        if (SharesWar(country, partner)) return Verdict(false, "We are at war with them.");
        if (standing < 60) return Verdict(false, FormattableString.Invariant($"Would refuse: they rate us at {standing} and want 60 for an alliance."));
        if (AllianceBar(state, country, partner) is { } bar) return Verdict(false, "Would refuse: " + bar);
        if (List(partner, "ally").Count >= 3) return Verdict(false, "Would refuse: they already have 3 allies.");
        if (List(country, "ally").Count >= 3) return Verdict(false, "We already have 3 allies.");

        var rivals = Object(country, "rel").Keys.Where(other => other != target &&
            Helpers.C(state, other) is { } candidate && Js.Truthy(candidate.Get("alive")) &&
            Relation(country, other) < -30 && Relation(partner, other) < -30)
            .Take(3).Select(other => other == War.Ids.Reb ? "the rebels" : Js.Str(Helpers.C(state, other)!.Get("n"))).ToArray();
        var shared = rivals.Length > 0 ? " Shared rivals: " + string.Join(", ", rivals) + "." : "";
        return Verdict(true, FormattableString.Invariant($"Would accept: they rate us at {standing}.{shared} Allies join each other's wars most of the time."));
    }

    public static JsObject Ally(State state, JsObject country, string target)
    {
        var preview = AllianceAsk(state, country, target);
        if (!Js.Truthy(preview.Get("ok"))) return preview;
        var partner = Helpers.C(state, target)!;
        List(country, "ally").Add(target);
        List(partner, "ally").Add(country.Get("tag"));
        Money.Msg(state, "diplomacy", $"{country.Get("n")} and {partner.Get("n")} sign an alliance.");
        return Success($"An alliance with {partner.Get("n")}.");
    }

    public static JsObject EndAlliance(State state, JsObject country, string target)
    {
        var partner = Helpers.C(state, target)!;
        var tag = Js.Str(country.Get("tag"));
        country["ally"] = List(country, "ally").Where(a => !Js.StrictEquals(a, target)).ToList();
        partner["ally"] = List(partner, "ally").Where(a => !Js.StrictEquals(a, tag)).ToList();
        Object(country, "rel")[target] = Relation(country, target) - 25;
        Object(partner, "rel")[tag] = Relation(partner, tag) - 25;
        Money.Msg(state, "diplomacy", $"{country.Get("n")} ends its alliance with {partner.Get("n")}.");
        return Success("The alliance is over.");
    }
}
