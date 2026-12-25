#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Diplomacy
{
    public static void Month(State state)
    {
        var month = Number(state.G, "t");
        if (month % 6 == 0) RankPowers(state);

        foreach (var (tag, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (!Js.Truthy(country.Get("alive"))) continue;
            var relations = Object(country, "rel");
            foreach (var other in relations.Keys.ToArray()) relations[other] = Number(relations, other) * .995;

            var pending = country["fab"] as List<object?> ?? [];
            foreach (var claim in pending.Cast<JsObject>())
            {
                var left = Number(claim, "left") - 1;
                claim["left"] = left;
                if (left != 5 || Helpers.Rng(state) >= .15) continue;
                country["infamy"] = Number(country, "infamy") + 2;
                if (Helpers.C(state, Js.Str(claim.Get("t"))) is { } target)
                {
                    var response = Object(target, "rel");
                    response[tag] = Number(response, tag) - 30;
                }
            }
            country["fab"] = pending.Cast<JsObject>().Where(claim => Number(claim, "left") > -60 &&
                Helpers.C(state, Js.Str(claim.Get("t"))) is not null &&
                Js.StrictEquals(Helpers.P(state, Js.Str(claim.Get("prov")))!.Get("o"), claim.Get("t"))).Cast<object?>().ToList();
            var infamy = Math.Max(0, Number(country, "infamy") - .025);
            country["infamy"] = infamy;
            if (infamy > 25)
                foreach (var power in GreatPowers(state).Cast<string>())
                    if (power != tag && Helpers.C(state, power) is { } foreign)
                        Object(foreign, "rel")[tag] = Relation(foreign, tag) - .4;

            var prestige = Number(country, "pres");
            if (IsGreatPower(state, tag)) prestige += .02;
            country["pres"] = prestige * .999 + .01;
            if (Js.Truthy(country.Get("overlord")))
            {
                var ruler = Helpers.C(state, Js.Str(country.Get("overlord")));
                if (ruler is null || !Js.Truthy(ruler.Get("alive"))) country["overlord"] = null;
            }
        }

        AbandonTheHated(state);
        SpreadInfluence(state);
        foreach (var (_, value) in state.Nations)
            if (((JsObject)value!)["inf"] is JsObject influence)
                foreach (var tag in influence.Keys.ToArray()) influence[tag] = Math.Max(0, Number(influence, tag) - .15);
        if (month % 12 == 0) RenewAiAlliances(state);

        ColonizeMonth(state);
        PaymentsMonth(state);
        CoalitionMonth(state);
        if (month % 6 == 3) AiGuarantees(state);
        PeaceMonth(state);
        if (month % 3 == 0) AiWarMonth(state);
    }

    /// <summary>Great Powers give up their alliance with a nation whose infamy is high enough to draw a coalition.</summary>
    private static void AbandonTheHated(State state)
    {
        var hated = Js.Num(Tables.Get("COAL_AT"));
        foreach (var (tag, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (!Js.Truthy(country.Get("alive")) || !(Number(country, "infamy") > hated)) continue;
            foreach (var ally in List(country, "ally").Cast<string>().ToArray())
                if (IsGreatPower(state, ally) && Helpers.C(state, ally) is { } power && Js.Truthy(power.Get("alive")))
                    EndAlliance(state, power, tag);
        }
    }

    private static void SpreadInfluence(State state)
    {
        foreach (var tag in GreatPowers(state).Cast<string>())
        {
            var power = Helpers.C(state, tag)!;
            var points = 1.5 + Number(power, "pres") / 40;
            if (!Js.Truthy(power.Get("ai")))
            {
                power["infPts"] = Js.Or0(power.Get("infPts")) + points;
                continue;
            }

            var union = ((JsObject)Tables.Get("UNIFY_OF"))[tag] as List<object?> ?? [];
            var candidates = new List<(JsObject Country, double Score)>();
            foreach (var (target, value) in state.Nations)
            {
                var country = (JsObject)value!;
                if (!Js.Truthy(country.Get("alive")) || IsGreatPower(state, target) || target == tag ||
                    Js.Truthy(country.Get("overlord"))) continue;
                var sphere = country.Get("sphere");
                if (Js.Truthy(sphere) && !Js.StrictEquals(sphere, tag) &&
                    !(InfluenceScore(country, Js.Str(sphere)) < InfluenceScore(country, tag) + 30)) continue;
                var kin = Js.StrictEquals(country.Get("cul"), power.Get("cul")) || union.Contains(country.Get("cul"));
                var score = (Helpers.PopOf(state, target) / 2000 + 10) / (1 + CapitalDistance(state, power, country) / 300) *
                    (kin ? 4 : 1) + (Js.StrictEquals(sphere, tag) ? 5 : 0);
                candidates.Add((country, score));
            }
            World.JsSort(candidates, (a, b) => b.Score - a.Score);
            var selected = candidates.Take(3).ToArray();
            foreach (var (country, _) in selected)
            {
                var influence = country["inf"] as JsObject ?? new JsObject();
                country["inf"] = influence;
                var score = Js.Or0(influence.Get(tag)) + points / selected.Length;
                influence[tag] = score;
                if (!Js.Truthy(country.Get("sphere")) && score >= 60 && Relation(country, tag) >= 10)
                {
                    country["sphere"] = tag;
                    Money.Msg(state, "diplomacy", $"{country.Get("n")} enters the sphere of {power.Get("n")}.");
                }
                if (country["sphere"] is string old && old.Length > 0 && old != tag && score > Js.Or0(influence.Get(old)) + 40)
                {
                    country["sphere"] = tag;
                    Money.Msg(state, "diplomacy", $"{country.Get("n")} leaves the sphere of {Helpers.C(state, old)!.Get("n")} for that of {power.Get("n")}.");
                }
                var target = Js.Str(country.Get("tag"));
                Object(country, "rel")[tag] = Math.Min(150, Relation(country, tag) + .3);
                Object(power, "rel")[target] = Math.Min(150, Relation(power, target) + .3);
            }
        }

        static double InfluenceScore(JsObject country, string tag) => Js.Or0((country["inf"] as JsObject)?.Get(tag));
    }

    private static void RenewAiAlliances(State state)
    {
        foreach (var (tag, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (!Js.Truthy(country.Get("alive")) || !Js.Truthy(country.Get("ai"))) continue;
            var retained = List(country, "ally").Cast<string>().Where(other =>
                Helpers.C(state, other) is { } partner && Js.Truthy(partner.Get("alive")) &&
                Number(Object(country, "rel"), other) > 0).Cast<object?>().ToList();
            country["ally"] = retained;
            foreach (var other in retained.Cast<string>())
            {
                var reverse = List(Helpers.C(state, other)!, "ally");
                if (!reverse.Contains(tag)) reverse.Add(tag);
            }
            if (retained.Count >= 3) continue;

            foreach (var (other, row) in state.Nations)
            {
                var partner = (JsObject)row!;
                if (other == tag || !Js.Truthy(partner.Get("alive")) || retained.Contains(other) || List(partner, "ally").Count >= 3 ||
                    Number(Object(country, "rel"), other) < 70 || Number(Object(partner, "rel"), tag) < 60 ||
                    AllianceBar(state, country, partner) is not null || AllianceBar(state, partner, country) is not null) continue;
                retained.Add(other);
                List(partner, "ally").Add(tag);
                Money.Msg(state, "diplomacy", $"{country.Get("n")} and {partner.Get("n")} sign an alliance.");
                break;
            }
        }
    }
}
