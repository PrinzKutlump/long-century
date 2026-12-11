#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Diplomacy
{
    internal static double Backing(State state, string tag, string rival)
    {
        var country = Helpers.C(state, tag)!;
        var strength = SideStrength(state, tag, rival);
        var seen = List(country, "ally").ToHashSet();
        seen.Add(tag);
        seen.Add(rival);
        if (Js.Truthy(country.Get("sphere"))) seen.Add(country.Get("sphere"));
        foreach (var guarantor in Guarantors(state, tag))
            if (seen.Add(guarantor)) strength += Military.TotalLandStrength(state, guarantor) * .6;

        if ((state.G["coal"] as JsObject)?[rival] is JsObject coalition)
            foreach (var member in List(coalition, "mem").Cast<string>())
                if (!seen.Contains(member) && Helpers.C(state, member) is { } ally && Js.Truthy(ally.Get("alive")))
                {
                    seen.Add(member);
                    strength += Military.TotalLandStrength(state, member) * .5;
                }
        return strength;
    }

    private static double CapitalDistance(State state, JsObject a, JsObject b)
    {
        var origin = Helpers.P(state, Js.Str(a.Get("cap")))!;
        var destination = Helpers.P(state, Js.Str(b.Get("cap")))!;
        return World.Hypot(Number(origin, "x") - Number(destination, "x"), Number(origin, "y") - Number(destination, "y"));
    }

    private static bool Neighbors(State state, string origin, string target) => Helpers.ProvsOf(state, origin)
        .Any(p => World.Map.Adj[Js.Str(p.Get("id"))].Any(id => Js.StrictEquals(Helpers.P(state, id)!.Get("o"), target)));

    private static double RankedScore(JsObject country) => country["score"] is JsObject score
        ? Number(score, "pres") + Number(score, "ind") * .2 + Number(score, "mil") * .2 : 15;

    private static double GuaranteeValue(State state, string protector, JsObject target, JsObject rival)
    {
        var targetTag = Js.Str(target.Get("tag"));
        var rivalTag = Js.Str(rival.Get("tag"));
        var near = Neighbors(state, rivalTag, targetTag);
        var score = RankedScore(target) + Helpers.PopOf(state, targetTag) / 1500;
        var gain = score * (near ? 1 : .5);
        var probability = (near ? .12 : .04) + (Relation(rival, targetTag) < -20 ? .12 : 0);
        var cost = 5 + Backing(state, rivalTag, protector) / 12;
        return gain - cost * probability;
    }

    private static double GuaranteeWorth(State state, JsObject protector, string tag)
    {
        if (Helpers.C(state, tag) is not { } target || !Js.Truthy(target.Get("alive"))) return -1;
        var self = Js.Str(protector.Get("tag"));
        var near = Neighbors(state, self, tag);
        return RankedScore(target) + Helpers.PopOf(state, tag) / 1500 + (near ? 20 : 0) +
            Math.Min(20, Math.Max(0, Relation(target, self)) / 5) - 15 * Guarantors(state, tag).Count(g => g != self);
    }

    public static void AiGuarantees(State state)
    {
        var annualReview = Number(state.G, "t") % 12 == 3;
        if (annualReview)
        {
            foreach (var (tag, row) in state.Nations)
            {
                var country = (JsObject)row!;
                if (!Js.Truthy(country.Get("alive")) || !Js.Truthy(country.Get("ai")) || IsGreatPower(state, tag)) continue;
                foreach (var target in Guarantees(country).Cast<string>().ToArray()) RevokeGuarantee(state, country, target, quiet: true);
            }
        }

        var powers = GreatPowers(state).Cast<string>().ToArray();
        foreach (var tag in powers)
        {
            var country = Helpers.C(state, tag);
            if (country is null || !Js.Truthy(country.Get("alive")) || !Js.Truthy(country.Get("ai")) ||
                List(country, "war").Count > 0) continue;

            if (annualReview)
            {
                foreach (var target in Guarantees(country).Cast<string>().ToArray())
                {
                    if (Helpers.C(state, target) is not { } partner || !Js.Truthy(partner.Get("alive")) ||
                        Relation(partner, tag) < -60 || (Js.Truthy(partner.Get("sphere")) &&
                        !Js.StrictEquals(partner.Get("sphere"), tag)) || IsGreatPower(state, target))
                        RevokeGuarantee(state, country, target, quiet: true);

                    var ordered = Guarantees(country).Cast<string>().ToList();
                    World.JsSort(ordered, (a, b) => GuaranteeWorth(state, country, b) - GuaranteeWorth(state, country, a));
                    foreach (var excess in ordered.Skip(GuaranteeLimit(state, country)))
                        RevokeGuarantee(state, country, excess, quiet: true);

                    foreach (var guaranteed in Guarantees(country).Cast<string>().ToArray())
                    {
                        var guarantees = Guarantors(state, guaranteed).ToArray();
                        if (guarantees.Length <= 2) continue;
                        var other = Helpers.C(state, guarantees.First(g => g != tag))!;
                        if (GuaranteeWorth(state, country, guaranteed) < GuaranteeWorth(state, other, guaranteed))
                            RevokeGuarantee(state, country, guaranteed, quiet: true);
                    }
                }
            }

            if (Guarantees(country).Count >= GuaranteeLimit(state, country) || Helpers.Rng(state) > .5) continue;
            var rivals = powers.Where(x => x != tag && Js.Truthy(Helpers.C(state, x)!.Get("alive")) &&
                Relation(country, x) < 25 && !List(country, "ally").Contains(x)).ToArray();
            if (rivals.Length == 0) continue;
            string? best = null;
            var threshold = 3.0;
            foreach (var (target, row) in state.Nations)
            {
                var partner = (JsObject)row!;
                if (!Js.Truthy(partner.Get("alive")) || IsGreatPower(state, target) || !Js.Truthy(partner.Get("civ")) ||
                    !Js.Truthy(CanGuarantee(state, country, target).Get("ok")) || CapitalDistance(state, country, partner) > 700 ||
                    Guarantors(state, target).Count() >= 2) continue;
                foreach (var rivalTag in rivals)
                {
                    var rival = Helpers.C(state, rivalTag)!;
                    if (Js.StrictEquals(rival.Get("sphere"), tag) || Js.StrictEquals(partner.Get("overlord"), rivalTag) ||
                        SideStrength(state, tag, rivalTag) < SideStrength(state, rivalTag, tag) * .6) continue;
                    var value = GuaranteeValue(state, tag, partner, rival);
                    if (!(value > threshold)) continue;
                    best = target;
                    threshold = value;
                }
            }
            if (best is not null) Guarantee(state, country, best);
        }
    }
}
