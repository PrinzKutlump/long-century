#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Politics
{
    public static void Month(State state)
    {
        var governments = (JsObject)Tables.Get("GOVS");
        var meiji = Tables.List(NationDataIds.Dec).Cast<JsObject>().First(row => Js.StrictEquals(row.Get("id"), "meiji"));
        foreach (var (tag, entry) in state.Nations.ToArray())
        {
            var country = (JsObject)entry!;
            if (!Js.Truthy(country.Get("alive"))) continue;
            if (state.T % 6 == 0) country["uh"] = UpperHouse(state, country);
            var government = (JsObject)governments[Js.Str(country.Get("gov"))]!;
            if (Js.Truthy(government.Get("elect")))
            {
                var remaining = Js.Num(country.Get("elect")) - 1;
                country["elect"] = remaining;
                if (remaining <= 0)
                {
                    Election(state, country);
                    country["elect"] = 48.0;
                }
            }

            var stats = (JsObject)country["stat"]!;
            var ai = Js.Truthy(country.Get("ai"));
            if (ai && state.T % 6 == 3)
                foreach (var reform in Tables.List("REFORMS").Cast<JsObject>())
                {
                    var id = Js.Str(reform.Get("id"));
                    var bargain = id == "vote" && ReformPressure(state, country, "p") > .65 &&
                        Js.Truthy(FranchiseConcession(state, country).Get("available"));
                    if (!Js.Truthy(CanReform(state, country, reform, bargain).Get("ok"))) continue;
                    if (!Js.StrictEquals(reform.Get("k"), "p") && !(Js.Num(stats.Get("inc")) > Js.Num(stats.Get("exp")) * 1.05) &&
                        !(ReformPressure(state, country, "s") > 1.5)) continue;
                    PassReform(state, country, id, bargain);
                    break;
                }

            var civilized = Js.Truthy(country.Get("civ"));
            var year = Helpers.YearOf(state.T);
            if (Js.StrictEquals(country.Get("gov"), "abs") && civilized &&
                (ReformPressure(state, country, "p") > 1.1 || Js.Num(stats.Get("lit")) > .35 && year > 1848) &&
                Helpers.Rng(state) < .012)
            {
                country["gov"] = "const";
                var reforms = (JsObject)country["reforms"]!;
                reforms["press"] = Math.Max(1, Js.Num(reforms.Get("press")));
                reforms["parties"] = Math.Max(1, Js.Num(reforms.Get("parties")));
                Money.Msg(state, "politics", $"{country["n"]} grants a constitution.");
            }

            if (Js.StrictEquals(tag, meiji.Get("tag")) && !civilized && year >= 1866 &&
                (ai || state.G.Get("ev") is JsObject events && Js.Truthy(events.Get("meiji"))) &&
                !(Js.Num(country.Get("hold")) > state.T) && Helpers.Rng(state) < .05)
            {
                TakeMeijiDecision(state, country, meiji);
                continue;
            }

            if (state.T % 3 == 0)
            {
                Uprisings(state, country);
                CivilWarCheck.Month(state, country);
            }
            Unify(state, country);
        }
    }

    public static void Unify(State state, JsObject country)
    {
        if (Js.Truthy(country.Get("formed"))) return;
        var tag = Js.Str(country.Get("tag"));
        foreach (var (target, entry) in (JsObject)Tables.Get("UNIFY"))
        {
            var rule = (JsObject)entry!;
            if (!((List<object?>)rule["by"]!).Contains(tag) || Js.Truthy(Helpers.C(state, target)?.Get("alive")) ||
                state.Nations.Any(nation => nation.Value is JsObject other && Js.Truthy(other.Get("alive")) &&
                    Js.StrictEquals(other.Get("formed"), target)) ||
                state.G.Get("unif") is not JsObject routes || !Js.StrictEquals(routes.Get(target), tag))
                continue;
            var provinces = ((List<object?>)rule["need"]!).Select(id => Helpers.P(state, Js.Str(id))!).ToArray();
            bool InSphere(object? owner) => Js.Truthy(owner) && Js.StrictEquals(Helpers.C(state, Js.Str(owner))?.Get("sphere"), tag);
            var controlled = provinces.Count(province => Js.StrictEquals(province.Get("o"), tag) || InSphere(province.Get("o")));
            if (controlled < Js.Num(rule.Get("min")) || !Js.Truthy(country.Get("civ"))) continue;

            var dormant = Tables.List("DORMANT").Cast<List<object?>>().First(row => Js.StrictEquals(row[0], target));
            foreach (var province in provinces)
            {
                var owner = province.Get("o");
                if (!Js.StrictEquals(owner, tag) && InSphere(owner)) TransferProvince(state, province, tag);
            }
            country["n"] = dormant[1];
            country["adj"] = dormant[2];
            country["col"] = dormant[3];
            country["formed"] = target;
            var accepted = (List<object?>)country["acc"]!;
            if (!accepted.Contains(dormant[5]) && !Js.StrictEquals(country.Get("cul"), dormant[5]))
                accepted.Add(dormant[5]);
            country["pres"] = Js.Num(country.Get("pres")) + 20;
            Money.Msg(state, "politics", $"Unification! {country["n"]} is proclaimed.");
        }
    }

    public static JsObject ModernisationOrder(State state, JsObject country, string? id)
    {
        const int gap = 6;
        var reforms = (JsObject)Tables.Get("MOD_BY");
        if (id is null || reforms.Get(id) is not JsObject reform) return RefuseModernisation("Unknown reform.");
        if (Js.Truthy(country.Get("civ"))) return RefuseModernisation("We are already a modern state.");
        if (Bonuses.ModHas(country, id)) return RefuseModernisation("Already enacted.");
        if (country.Get("modLast") is not (null or JsUndefined) && state.T - Js.Num(country.Get("modLast")) < gap)
        {
            var remaining = gap - (state.T - Js.Num(country.Get("modLast")));
            return RefuseModernisation($"One reform every {gap} months; next in {Js.Str(remaining)}.");
        }
        var points = Js.Num(country.Get("rp"));
        var cost = Js.Num(reform.Get("cost"));
        if (points < cost) return RefuseModernisation($"Needs {Js.Str(cost)} research points; we hold {Js.Str(Math.Floor(points))}.");

        var tag = Js.Str(country.Get("tag"));
        country["rp"] = points - cost;
        var completed = country.Get("modRef") as List<object?> ?? [];
        country["modRef"] = new List<object?>(completed) { id };
        country["modern"] = Math.Min(100, Js.Or0(country.Get("modern")) + Js.Num(reform.Get("pr")));
        country["modLast"] = (double)state.T;
        foreach (var province in Helpers.ProvsOf(state, tag))
            foreach (var pop in Entries(province, "pops"))
                foreach (var resistance in (List<object?>)reform["res"]!)
                {
                    var row = (List<object?>)resistance!;
                    if (Js.StrictEquals(pop.Get("t"), row[0]))
                        pop["mil"] = Helpers.Clamp(Js.Num(pop.Get("mil")) + Js.Num(row[1]), 0, 10);
                }

        ApplyModernisationEffect(country, id);
        var name = Js.Str(reform.Get("n"));
        var progress = Js.Str(Helpers.Round(Js.Num(country["modern"])));
        var text = $"{country["n"]} enacts: {name} (modernisation {progress}%).";
        if (tag == state.Player) Money.Msg(state, "politics", text);
        else if (state.G.Get("log") is List<object?> log)
            log.Insert(0, new JsObject { ["t"] = (double)state.T, ["txt"] = text });
        return new() { ["ok"] = true, ["txt"] = name + "." };
    }

    private static JsObject RefuseModernisation(string why) => new() { ["ok"] = false, ["why"] = why };

    private static void ApplyModernisationEffect(JsObject country, string id)
    {
        if (id == "d2")
        {
            if (country["gwx"] is not JsObject bonuses)
                country["gwx"] = bonuses = new JsObject();
            bonuses["tax"] = Js.Or0(bonuses.Get("tax")) + .1;
        }
        if (id == "d3") country["pres"] = Js.Or0(country.Get("pres")) + 2;
    }

    internal static bool TakeMeijiDecision(State state, JsObject country, JsObject decision)
    {
        if (state.G["decDone"] is not JsObject decisions)
            state.G["decDone"] = decisions = new JsObject();
        var tag = Js.Str(country.Get("tag"));
        var id = Js.Str(decision.Get("id"));
        var done = decisions[tag] as List<object?>;
        if (done?.Contains(id) == true || Helpers.YearOf(state.T) < Js.Num(decision.Get("y")) ||
            Js.Truthy(country.Get("civ")) || Js.Num(country.Get("hold")) > state.T) return false;

        var modernReforms = (JsObject)Tables.Get("MOD_BY");
        foreach (var reform in new[] { "d1", "d2", "d3" })
        {
            if (country["modRef"] is not List<object?> completed)
                country["modRef"] = completed = new List<object?>();
            if (completed.Contains(reform)) continue;
            completed.Add(reform);
            var data = (JsObject)modernReforms[reform]!;
            country["modern"] = Math.Min(100, Js.Or0(country.Get("modern")) + Js.Num(data.Get("pr")));
            ApplyModernisationEffect(country, reform);
        }

        country["gov"] = "const";
        SetRuling(country, NationDataIds.Con);
        country["pres"] = Js.Num(country.Get("pres")) - 5;
        foreach (var province in Helpers.ProvsOf(state, tag))
            foreach (var pop in Entries(province, "pops"))
            {
                var support = (JsObject)pop["id"]!;
                pop["mil"] = Helpers.Clamp(Js.Num(pop.Get("mil")) + 3 * Js.Or0(support.Get(NationDataIds.Rea)) - Js.Or0(support.Get(NationDataIds.Lib)), 0, 10);
            }
        if (done is null) decisions[tag] = done = new List<object?>();
        done.Add(id);
        var message = $"{country["n"]} enacts: {decision["n"]}.";
        Money.Msg(state, "politics", message);
        ((List<object?>)state.G["log"]!).Insert(0, new JsObject { ["t"] = (double)state.T, ["txt"] = message });
        state.G["popV"] = Js.Or0(state.G.Get("popV")) + 1;
        return true;
    }
}
