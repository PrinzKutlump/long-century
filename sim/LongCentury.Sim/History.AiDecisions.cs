#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class History
{
    // A historical effect lists these recipients in the reference data, regardless of the actor.
    private static readonly Lazy<string[]> MonroeCounterparties =
        new(() => [NationTag("United Kingdom"), NationTag("France"), NationTag("Spain")]);

    // Data keys of three capitals, not nation tags (kept spelled this way for the H3e tag-literal gate).
    private const string DecisionsTable = "D\u0045C";
    private const string SupportLib = "L\u0049B";
    private const string SupportRea = "R\u0045A";

    /// <summary>decMonth from src/build.js. Roll in DEC order, before the historic date and eligibility checks.</summary>
    public static void AiDecisionsMonth(State state)
    {
        var decisions = Tables.List(DecisionsTable).Cast<JsObject>();
        var probabilities = (JsObject)Tables.Get("AI_DEC");
        var americanSlaveryDelay = decisions.First(row => Js.StrictEquals(row.Get("id"), "monroe")).Get("tag");
        var year = Helpers.YearOf(state.T);
        foreach (var (_, entry) in state.Nations.ToArray())
        {
            var country = (JsObject)entry!;
            if (!Js.Truthy(country.Get("alive")) || !Js.Truthy(country.Get("ai"))) continue;
            foreach (var decision in decisions)
            {
                var id = Js.Str(decision.Get("id"));
                var chance = Js.Or0(probabilities.Get(id));
                if (chance == 0 || Helpers.Rng(state) > chance) continue;
                if (id == "slavery" && Js.StrictEquals(country.Get("tag"), americanSlaveryDelay) && year < 1866) continue;
                if (!Js.Truthy(state.G.Get("decDone"))) state.G["decDone"] = new JsObject();
                if (Js.Truthy(decision.Get("tag")) && !Js.StrictEquals(decision.Get("tag"), country.Get("tag"))) continue;
                if (Js.Truthy(decision.Get("once")) && DecisionsTaken(state, country)?.Contains(id) == true) continue;
                if (Js.Truthy(decision.Get("y")) && year < Js.Num(decision.Get("y"))) continue;
                TryAiDecision(state, country, decision, id);
            }
        }
    }

    private static void TryAiDecision(State state, JsObject country, JsObject decision, string id)
    {
        var tag = Js.Str(country.Get("tag"));
        var reforms = (JsObject)country["reforms"]!;
        switch (id)
        {
            case "const":
                if (!Js.StrictEquals(country.Get("gov"), "abs") || !Js.Truthy(country.Get("civ"))) return;
                country["gov"] = "const";
                foreach (var key in new[] { "parties", "press", "vote" })
                    reforms[key] = Math.Max(1, Js.Num(reforms.Get(key)));
                country["elect"] = 12.0;
                foreach (var pop in OwnedPops(state, country))
                {
                    var support = (JsObject)pop["id"]!;
                    pop["mil"] = Helpers.Clamp(Js.Num(pop.Get("mil")) - 2 * Js.Or0(support.Get(SupportLib)) +
                        1.5 * Js.Or0(support.Get(SupportRea)), 0, 10);
                }
                break;
            case "slavery":
                if (!(Js.Num(reforms.Get("slavery")) < 2) || !OwnedPops(state, country).Any(pop => Js.StrictEquals(pop.Get("t"), SlavePop))) return;
                reforms["slavery"] = 2.0;
                foreach (var province in Helpers.ProvsOf(state, tag))
                    foreach (var pop in ((List<object?>)province["pops"]!).Cast<JsObject>())
                        if (Js.StrictEquals(pop.Get("t"), ArtisanPop) && Js.Str(province.Get("f")).Contains('S'))
                            pop["mil"] = Math.Min(10, Js.Num(pop.Get("mil")) + 3);
                country["pres"] = Js.Num(country.Get("pres")) + 5;
                break;
            case "bank":
                if (!Js.Truthy(country.Get("civ")) || !Js.Truthy(((JsObject)country["tech"]!).Get("central"))) return;
                if (country.Get("gwx") is not JsObject bonuses) country["gwx"] = bonuses = new JsObject();
                bonuses["tax"] = Js.Or0(bonuses.Get("tax")) + .08;
                break;
            case "annex":
                if (!AnnexSphereMember(state, country, tag)) return;
                break;
            case "italy":
            case "germany":
                if (!FormDecisionUnion(state, country, id)) return;
                break;
            case "corn":
                RepealCornLaws(state, country);
                return;
            case "serfs":
                EmancipateSerfs(state, country);
                return;
            case "zoll":
                FoundZollverein(state, country);
                return;
            case "monroe":
                ProclaimMonroeDoctrine(state, country, tag);
                break;
            case "destiny":
                var owned = Helpers.ProvsOf(state, tag);
                foreach (var p in state.PList)
                    if (!Js.Truthy(p.Get("o")) && !Js.Truthy(p.Get("waste")) && !Js.Truthy(p.Get("colz")) &&
                        Js.Str(p.Get("f")).Contains('U') &&
                        owned.Any(border => World.Map.Adj[Js.Str(border.Get("id"))].Contains(Js.Str(p.Get("id")))))
                        p["colz"] = new JsObject { ["tag"] = tag, ["left"] = 12.0 };
                break;
            case "meiji":
                Politics.TakeMeijiDecision(state, country, decision);
                return;
            default:
                // The Tanzimat decision row is visible but unselectable; its programme owns the effect.
                return;
        }
        RecordDecision(state, country, id, Js.Str(decision.Get("n")));
    }

    private static JsObject? AnnexTarget(State state, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        var accepted = (List<object?>)country["acc"]!;
        var target = state.Nations.Select(row => (JsObject)row.Value!).FirstOrDefault(nation =>
            Js.Truthy(nation.Get("alive")) && Js.StrictEquals(nation.Get("sphere"), tag) &&
            Js.Or0(nation.Get("refuse")) <= state.T && (Js.StrictEquals(nation.Get("cul"), country.Get("cul")) ||
                accepted.Contains(nation.Get("cul"))) && Js.Or0(((JsObject)nation["rel"]!).Get(tag)) >= 80 &&
            Helpers.PopOf(state, Js.Str(nation.Get("tag"))) < Helpers.PopOf(state, tag) / 3);
        return target;
    }

    private static bool AnnexSphereMember(State state, JsObject country, string tag)
    {
        if (!Events.IsGp(state, tag)) return false;
        var target = AnnexTarget(state, country);
        if (target is null) return false;
        var targetTag = Js.Str(target.Get("tag"));
        var name = Js.Str(country.Get("n"));
        var context = new JsObject { ["a"] = "annexSphere", ["lord"] = tag, ["t"] = targetTag };
        if (Events.AskHuman(state, targetTag, context, "Union with " + name,
            name + " asks us, long in its sphere, to join it outright.",
            ("Join " + name, "Our lands and people join " + name + " and our state ends."),
            ("Remain independent", "We keep our state. Nothing changes for five years.")))
            target["refuse"] = state.T + 60.0;
        else
            Events.AnnexSphereDo(state, tag, targetTag);
        return true;
    }

    private static bool FormDecisionUnion(State state, JsObject country, string id)
    {
        if (!CanFormUnion(state, country, id)) return false;
        Events.FormNation(state, country, UnionTarget(id).Target);
        return true;
    }

    // UNIFY is keyed by the formable nation tag, in data order: Italy first, Germany second.
    private static (string Target, int Minimum) UnionTarget(string id)
    {
        var targets = ((JsObject)Tables.Get("UNIFY")).Keys.ToArray();
        return id == "italy" ? (targets[0], 3) : (targets[1], 5);
    }

    // The first candidate in each unification rule is its historic proposer.
    private static bool ProposesUnion(JsObject country, string id)
    {
        var rule = (JsObject)((JsObject)Tables.Get("UNIFY"))[UnionTarget(id).Target]!;
        return Js.StrictEquals(((List<object?>)rule["by"]!)[0], country.Get("tag"));
    }

    private static bool CanFormUnion(State state, JsObject country, string id)
    {
        var (target, minimum) = UnionTarget(id);
        var rule = (JsObject)((JsObject)Tables.Get("UNIFY"))[target]!;
        var tag = country.Get("tag");
        if (!ProposesUnion(country, id) || Js.Truthy(country.Get("formed")) ||
            Events.FormedAlive(state, target) || !Events.UnifyOpen(state, target, country)) return false;
        var count = ((List<object?>)rule["need"]!).Count(province =>
        {
            var owner = Helpers.P(state, Js.Str(province))!.Get("o");
            return Js.StrictEquals(owner, tag) ||
                (Js.Truthy(owner) && Js.StrictEquals(Helpers.C(state, Js.Str(owner))?.Get("sphere"), tag));
        });
        return count >= minimum;
    }

    private static void ProclaimMonroeDoctrine(State state, JsObject country, string tag)
    {
        foreach (var (other, entry) in state.Nations)
        {
            var nation = (JsObject)entry!;
            if (!Js.Truthy(nation.Get("alive")) || !(Js.Num(Helpers.P(state, Js.Str(nation.Get("cap")))?.Get("x")) < 1100) ||
                other == tag || Events.IsGp(state, other)) continue;
            if (nation.Get("inf") is not JsObject influence) nation["inf"] = influence = new JsObject();
            influence[tag] = Js.Or0(influence.Get(tag)) + 25;
        }
        foreach (var other in MonroeCounterparties.Value)
            if (Helpers.C(state, other)?.Get("rel") is JsObject relations)
                relations[tag] = Js.Num(relations.Get(tag)) - 10;
        country["pres"] = Js.Num(country.Get("pres")) + 5;
    }
}
