#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Diplomacy
{
    private static int GuaranteeLimit(State state, JsObject country) =>
        IsGreatPower(state, Js.Str(country.Get("tag"))) ? Number(country, "pres") >= 75 ? 3 : 2 : 1;

    private static List<object?> Guarantees(JsObject country) => country["guar"] as List<object?> ?? [];

    public static JsObject CanGuarantee(State state, JsObject country, string target)
    {
        var tag = Js.Str(country.Get("tag"));
        var partner = Helpers.C(state, target);
        if (partner is null || !Js.Truthy(partner.Get("alive")) || target == tag) return Verdict(false, "No such state.");
        if (Guarantees(country).Contains(target)) return Verdict(false, "Already guaranteed.");
        if (IsGreatPower(state, target)) return Verdict(false, "A Great Power needs no guarantee.");
        var sphere = partner.Get("sphere");
        if (Js.Truthy(sphere) && !Js.StrictEquals(sphere, tag)) return Verdict(false, "It is in another sphere.");
        if (Js.StrictEquals(partner.Get("overlord"), tag)) return Verdict(false, "It is already ours.");
        if (Relation(partner, tag) < -20) return Verdict(false, $"{partner.Get("n")} does not trust us.");
        if (List(country, "war").Count > 0) return Verdict(false, "Not while we are at war.");
        var limit = GuaranteeLimit(state, country);
        if (Guarantees(country).Count >= limit)
            return Verdict(false, FormattableString.Invariant($"We can stand behind only {limit} state{(limit > 1 ? "s" : "")}."));
        return new JsObject { ["ok"] = true };
    }

    private static List<object?> GreatPowers(State state) => state.G["gp"] as List<object?> ?? [];

    public static JsObject GuaranteeAsk(State state, JsObject country, string target)
    {
        var verdict = CanGuarantee(state, country, target);
        if (!Js.Truthy(verdict.Get("ok"))) return verdict;
        var tag = Js.Str(country.Get("tag"));
        var rivals = GreatPowers(state).Cast<string>().Where(x => x != tag && x != target &&
            Helpers.C(state, x) is { } rival && rival["rel"] is JsObject && Relation(rival, target) < -10)
            .Take(3).Select(x => Js.Str(Helpers.C(state, x)!.Get("n"))).ToArray();
        var consequence = rivals.Length == 0 ? "" : $"Rivals who eye them ({string.Join(", ", rivals)}) think less of us. ";
        return Verdict(true, "Would accept gladly: relations with them +15. " + consequence + "If it is attacked we go to war.");
    }

    public static JsObject Guarantee(State state, JsObject country, string target)
    {
        var verdict = CanGuarantee(state, country, target);
        if (!Js.Truthy(verdict.Get("ok"))) return new JsObject { ["ok"] = false, ["txt"] = verdict.Get("why") };
        var tag = Js.Str(country.Get("tag"));
        var partner = Helpers.C(state, target)!;
        var guarantees = Guarantees(country);
        country["guar"] = guarantees;
        guarantees.Add(target);
        Object(partner, "rel")[tag] = Math.Min(150, Relation(partner, tag) + 15);
        foreach (var value in GreatPowers(state))
        {
            var id = Js.Str(value);
            if (id == tag || id == target || Helpers.C(state, id) is not { } rival || rival["rel"] is not JsObject rel ||
                !(Number(rel, target) < -10)) continue;
            rel[tag] = Relation(rival, tag) - 5;
        }
        var text = $"{country.Get("n")} guarantees the independence of {partner.Get("n")}.";
        DiplomacyLog(state, "diplomacy", text);
        return Success(text);
    }

    public static void RevokeGuarantee(State state, JsObject country, string target, bool quiet = false)
    {
        var tag = Js.Str(country.Get("tag"));
        country["guar"] = Guarantees(country).Where(x => !Js.StrictEquals(x, target)).ToList();
        var partner = Helpers.C(state, target);
        if (partner is null) return;
        if (partner["rel"] is JsObject relations) relations[tag] = Relation(partner, tag) - (quiet ? 5 : 20);
        if (!quiet) Money.Msg(state, "diplomacy", $"{country.Get("n")} withdraws its guarantee of {partner.Get("n")}.");
    }

    public static JsObject InfluenceAsk(State state, JsObject country, string target)
    {
        var tag = Js.Str(country.Get("tag"));
        if (!IsGreatPower(state, tag)) return Verdict(false, "Only Great Powers build influence.");
        var points = Js.Or0(country.Get("infPts"));
        if (points < 10) return Verdict(false, FormattableString.Invariant($"It costs 10 influence points; we have {Helpers.Round(points)}."));
        var partner = Helpers.C(state, target)!;
        if (partner["sphere"] is string sphere && sphere.Length > 0 && sphere != tag)
            return Verdict(false, $"It is in the {Helpers.C(state, sphere)!.Get("adj")} sphere.");
        var influence = Helpers.Round(Js.Or0((partner["inf"] as JsObject)?.Get(tag)));
        var relation = Helpers.Round(Relation(partner, tag));
        var qualifier = influence + 10 >= 60 && relation < 10
            ? FormattableString.Invariant($"; they must also rate us at 10 or more (now {relation})") : "";
        return Verdict(true, FormattableString.Invariant($"Influence {influence} to {influence + 10} of 60 for a sphere{qualifier}."));
    }

    public static JsObject Influence(State state, JsObject country, string target)
    {
        var preview = InfluenceAsk(state, country, target);
        if (!Js.Truthy(preview.Get("ok"))) return preview;
        var partner = Helpers.C(state, target)!;
        var tag = Js.Str(country.Get("tag"));
        country["infPts"] = Number(country, "infPts") - 10;
        var influence = partner["inf"] as JsObject ?? new JsObject();
        partner["inf"] = influence;
        var score = Js.Or0(influence.Get(tag)) + 10;
        influence[tag] = score;
        if (!Js.Truthy(partner.Get("sphere")) && score >= 60 && Relation(partner, tag) >= 10)
        {
            partner["sphere"] = tag;
            return Success($"{partner.Get("n")} joins our sphere.");
        }
        return Success($"Our influence in {partner.Get("n")} grows.");
    }

    public static JsObject Facts(State state, JsObject country, string target)
    {
        var partner = Helpers.C(state, target)!;
        var tag = Js.Str(country.Get("tag"));
        var truce = Js.Or0(Object(country, "truce").Get(target));
        var last = (country["lastWar"] as JsObject)?.Get(target);
        var coalition = (state.G["coal"] as JsObject)?[target] as JsObject;
        return new JsObject
        {
            ["rel"] = Helpers.Round(Relation(country, target)), ["relBack"] = Helpers.Round(Relation(partner, tag)),
            ["ally"] = List(country, "ally").Contains(target), ["weGuar"] = Guarantees(country).Contains(target),
            ["guarBy"] = Guarantors(state, target).Where(x => x != tag).Cast<object?>().ToList(),
            ["theyGuarUs"] = Guarantees(partner).Contains(tag),
            ["sphere"] = Js.Truthy(partner.Get("sphere")) ? partner.Get("sphere") : null,
            ["overlord"] = Js.Truthy(partner.Get("overlord")) ? partner.Get("overlord") : null,
            ["truce"] = truce > Number(state.G, "t") ? truce : 0.0, ["last"] = Js.Truthy(last) ? last : null,
            ["infamy"] = Js.Or0(partner.Get("infamy")), ["coal"] = coalition is null ? [] : List(coalition, "mem").ToList(),
            ["atWar"] = SharesWar(country, partner),
            ["allies"] = List(partner, "ally").Where(a => Helpers.C(state, Js.Str(a)) is { } ally && Js.Truthy(ally.Get("alive"))).ToList(),
            ["wars"] = List(state.G, "wars").Cast<JsObject>().Where(w => List(w, "att").Contains(target) ||
                List(w, "def").Contains(target)).Cast<object?>().ToList(),
        };
    }

    public static string ProposeSubjectAgreement(State state, JsObject proposer, JsObject partner, string term)
    {
        var subject = Js.StrictEquals(proposer.Get("overlord"), partner.Get("tag")) ? proposer
            : Js.StrictEquals(partner.Get("overlord"), proposer.Get("tag")) ? partner : null;
        if (subject is null || !Js.Truthy(subject.Get("alive")) || !Js.Truthy(partner.Get("alive")) || !Js.Truthy(proposer.Get("alive")))
            return "There is no active subject relationship.";

        var ruler = Helpers.C(state, Js.Str(subject.Get("overlord")))!;
        var month = Number(state.G, "t");
        if (subject["subjectAgreement"] is JsObject existing && Number(existing, "until") > month)
            return "A fiscal agreement is already in effect.";
        if (List(subject, "war").Count > 0 || List(ruler, "war").Count > 0) return "Both governments must be at peace.";
        var subjectTag = Js.Str(subject.Get("tag"));
        var rulerTag = Js.Str(ruler.Get("tag"));
        var receiver = ReferenceEquals(proposer, subject) ? ruler : subject;
        var income = (ruler["stat"] as JsObject)?.Get("inc");
        var release = term == "release";
        var accepts = ReferenceEquals(receiver, ruler)
            ? Relation(ruler, subjectTag) >= (release ? 65 : 10) && Number(ruler, "tr") >= (Js.Truthy(income) ? Js.Num(income) : 1000) * 2
            : Relation(subject, rulerTag) >= -10 && Number(subject, "tr") >= 0;
        if (!accepts) return $"{receiver.Get("n")} refuses the proposal.";

        if (release)
        {
            subject["overlord"] = null;
            if (Js.StrictEquals(subject.Get("sphere"), rulerTag)) subject["sphere"] = null;
            ruler["guar"] = Guarantees(ruler).Where(other => !Js.StrictEquals(other, subjectTag)).ToList();
            var treaties = Object(ruler, "truce");
            treaties[subjectTag] = Math.Max(Js.Or0(treaties.Get(subjectTag)), month + 24);
            treaties = Object(subject, "truce");
            treaties[rulerTag] = Math.Max(Js.Or0(treaties.Get(rulerTag)), month + 24);
        }
        else subject["subjectAgreement"] = new JsObject { ["ruler"] = rulerTag, ["until"] = month + 24, ["share"] = .02 };

        var text = release
            ? $"{subject.Get("n")} and {ruler.Get("n")} agree to independence with a two-year truce."
            : $"{subject.Get("n")} and {ruler.Get("n")} agree to a two-year fiscal compact. The ruler contributes up to 2% of monthly income.";
        foreach (var party in new[] { subject, ruler })
        {
            if (!Js.StrictEquals(party.Get("tag"), state.G.Get("player"))) continue;
            var history = party["cabinetTreaties"] as List<object?> ?? [];
            party["cabinetTreaties"] = history;
            history.Add(new JsObject { ["t"] = state.G.Get("t"), ["txt"] = text });
        }
        DiplomacyLog(state, "diplomacy", text);
        return text;
    }

    public static string ProposeCommercialTransit(State state, JsObject? buyer, JsObject? seller, string good, bool renew = false)
    {
        if (buyer is null || seller is null || !Js.Truthy(buyer.Get("alive")) || !Js.Truthy(seller.Get("alive")) ||
            ReferenceEquals(buyer, seller) || !Tables.List("GK").Contains(good)) return "Invalid commercial offer.";
        var buyerTag = Js.Str(buyer.Get("tag"));
        var sellerTag = seller.Get("tag");
        if (SharesWar(buyer, seller) || Relation(seller, buyerTag) < 0) return "The partner refuses commercial transit.";
        var month = Number(state.G, "t");
        if (buyer["commercialRoute"] is JsObject route)
        {
            var until = Number(route, "until");
            if (until > month && (!renew || !Js.StrictEquals(route.Get("seller"), sellerTag) || !Js.StrictEquals(route.Get("good"), good)))
                return "An active route already exists.";
            if (renew && until > month + 12) return "Renewal opens in the last year of the agreement.";
        }
        buyer["commercialRoute"] = new JsObject
        {
            ["seller"] = sellerTag, ["good"] = good, ["until"] = month + 24, ["rights"] = new List<object?> { "trade" },
        };
        return "Commercial transit agreed for 24 months.";
    }
}
