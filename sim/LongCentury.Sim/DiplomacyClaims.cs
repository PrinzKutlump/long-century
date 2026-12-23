#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Diplomacy
{
    internal static readonly HashSet<string> AfricaColonies = new(StringComparer.Ordinal) { War.Ids.Sen, War.Ids.Gld, War.Ids.Lag, War.Ids.Cgo, War.Ids.Ken, War.Ids.Mog };

    private static bool LandAdjacent(State state, string tag, string province) =>
        Helpers.ProvsOf(state, tag).Any(p => World.Map.Adj[Js.Str(p.Get("id"))].Contains(province));

    private static bool Nearby(State state, string tag, string id, JsObject province, bool land, bool sea) =>
        Helpers.ProvsOf(state, tag).Any(home =>
        {
            var from = Js.Str(home.Get("id"));
            return (land && World.Map.Adj[from].Contains(id)) ||
                (sea && Js.Truthy(province.Get("sea")) && Js.Truthy(home.Get("sea")) && World.Map.SeaAdj[from].Any(edge => edge.To == id));
        });

    public static List<JsObject> Claims(State state, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        var claims = new List<JsObject>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var union = ((JsObject)Tables.Get("UNIFY_OF"))[tag] as List<object?> ?? [];
        var dormant = Tables.List("DORMANT").Cast<List<object?>>().ToArray();
        var formed = country.Get("formed");
        var formedCulture = Js.Truthy(formed) ? dormant.FirstOrDefault(d => Js.StrictEquals(d[0], formed))?[5] : null;

        void Add(object? target, string kind, object? province, string why, object? culture = null)
        {
            var owner = Js.Str(target);
            var key = owner + kind + Js.Str(province);
            if (owner == tag || Helpers.C(state, owner) is not { } rival || !Js.Truthy(rival.Get("alive")) || !seen.Add(key)) return;
            claims.Add(new JsObject { ["t"] = target, ["k"] = kind, ["prov"] = province, ["why"] = why, ["cul"] = culture ?? JsUndefined.Value });
        }

        foreach (var p in state.PList)
        {
            var owner = p.Get("o");
            if (!Js.Truthy(owner) || Js.StrictEquals(owner, tag)) continue;
            if (List(p, "core").Contains(tag)) Add(owner, "conquer", p.Get("id"), "Our core");
            else
            {
                var culture = p.Get("c");
                var matches = Js.StrictEquals(culture, country.Get("cul")) || (Js.Truthy(formed) && Js.StrictEquals(culture, formedCulture));
                var rival = Helpers.C(state, Js.Str(owner))!;
                if ((matches && !Js.StrictEquals(rival.Get("cul"), culture)) || union.Contains(culture))
                    Add(owner, "conquer", p.Get("id"), "Our people");
            }
        }

        if (Js.Truthy(country.Get("civ")))
        {
            foreach (var p in state.PList)
            {
                var owner = p.Get("o");
                if (!Js.Truthy(owner) || Js.StrictEquals(owner, tag) || Js.Truthy(Helpers.C(state, Js.Str(owner))!.Get("civ"))) continue;
                if (Nearby(state, tag, Js.Str(p.Get("id")), p, land: true, sea: true))
                    Add(owner, "conquer", p.Get("id"), "A civilizing mission");
            }
        }

        var great = IsGreatPower(state, tag);
        if (great)
        {
            foreach (var d in dormant)
            {
                if (Js.Truthy(d.ElementAtOrDefault(6)) || (Helpers.C(state, Js.Str(d[0])) is { } active && Js.Truthy(active.Get("alive")))) continue;
                var p = Helpers.P(state, Js.Str(d[4]))!;
                var owner = p.Get("o");
                if (Js.Truthy(owner) && !Js.StrictEquals(owner, tag) && Number(Object(country, "rel"), Js.Str(owner)) < -20)
                    Add(owner, "free", p.Get("id"), "Freedom for the " + Js.Str(d[2]), d[5]);
            }
        }
        foreach (var claim in (country["fab"] as List<object?> ?? []).Cast<JsObject>())
            if (Number(claim, "left") <= 0) Add(claim.Get("t"), "conquer", claim.Get("prov"), "A fabricated claim");
        foreach (var (rivalTag, item) in state.Nations)
            if (rivalTag != tag && item is JsObject rival && Js.Truthy(rival.Get("alive")) && rival["dflt"] is JsObject debt &&
                List(debt, "cr").Contains(tag) && Number(state.G, "t") - Number(debt, "t") < 120)
                Add(rivalTag, "humble", null, "Unpaid debts");
        if (great)
            foreach (var rivalTag in state.Nations.Keys)
                if (rivalTag != tag && Number(Object(country, "rel"), rivalTag) < -100) Add(rivalTag, "humble", null, "Old grievances");
        return claims;
    }

    public static JsObject Fabricate(State state, JsObject country, string target, string province)
    {
        var claims = country["fab"] as List<object?> ?? [];
        country["fab"] = claims;
        if (claims.Cast<JsObject>().Any(f => Js.StrictEquals(f.Get("prov"), province)))
            return new JsObject { ["ok"] = false, ["txt"] = "Already in hand." };
        claims.Add(new JsObject { ["t"] = target, ["prov"] = province, ["left"] = 10.0 });
        return Success($"Our agents begin to build a claim on {Helpers.P(state, province)!.Get("n")}.");
    }

    public static bool CanColonize(State state, JsObject country, JsObject province)
    {
        if (Js.Truthy(province.Get("o")) || Js.Truthy(province.Get("waste")) || !Js.Str(province.Get("f")).Contains('U') ||
            Js.Truthy(province.Get("colz"))) return false;
        var tag = Js.Str(country.Get("tag"));
        var id = Js.Str(province.Get("id"));
        var early = Tables.List("EARLY_COL").Contains(tag);
        var technology = Js.Truthy(Object(country, "tech").Get("colonial"));
        if (!Js.Truthy(country.Get("civ")) || (!early && !technology)) return false;
        var year = Helpers.YearOf(state.T);
        if (AfricaColonies.Contains(id) && (!technology || year < 1875)) return false;
        return Nearby(state, tag, id, province, land: true, sea: technology || (year < 1870 && early));
    }

    public static JsObject Colonize(State state, JsObject country, JsObject province)
    {
        if (!CanColonize(state, country, province))
            return new JsObject { ["ok"] = false, ["txt"] = "We cannot reach it." };
        var cost = 3000 + Number(province, "pop") * .5;
        var treasury = Number(country, "tr");
        if (treasury < cost)
            return new JsObject { ["ok"] = false, ["txt"] = FormattableString.Invariant($"It costs {Helpers.Round(cost)}.") };
        country["tr"] = treasury - cost;
        province["colz"] = new JsObject { ["tag"] = country.Get("tag"), ["left"] = 18.0 };
        return Success($"Settlers set out for {province.Get("n")}.");
    }

    public static void ColonizeMonth(State state)
    {
        foreach (var province in state.PList)
        {
            if (province["colz"] is not JsObject settlers) continue;
            var left = Number(settlers, "left") - 1;
            settlers["left"] = left;
            if (left > 0) continue;
            var tag = settlers.Get("tag");
            province["colz"] = null;
            var country = Helpers.C(state, Js.Str(tag));
            if (Js.Truthy(province.Get("o")) || country is null || !Js.Truthy(country.Get("alive"))) continue;
            province["o"] = tag;
            province["ctl"] = tag;
            province["core"] = new List<object?>();
            province["col"] = 0.0;
            country["pres"] = Number(country, "pres") + 2;
            foreach (var pop in List(province, "pops").Cast<JsObject>()) pop["cash"] = 1.0;
            Money.Msg(state, "diplomacy", $"{country.Get("n")} claims {province.Get("n")} as a colony.");
        }
        if (state.T % 4 != 0) return;
        foreach (var (_, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (!Js.Truthy(country.Get("ai")) || !Js.Truthy(country.Get("alive")) ||
                Number(country, "tr") < Js.Or0(Object(country, "stat").Get("inc")) * 3 + 6000 || Helpers.Rng(state) < .96) continue;
            var options = state.PList.Where(p => CanColonize(state, country, p)).ToList();
            World.JsSort(options, (a, b) => Number(b, "pop") - Number(a, "pop"));
            if (options.Count > 0) Colonize(state, country, options[0]);
        }
    }

    public static List<JsObject> ClaimsForScreen(State state, JsObject country)
    {
        var claims = Claims(state, country);
        var screen = new List<JsObject>(claims.Count);
        for (var index = 0; index < claims.Count; index++)
        {
            var claim = claims[index];
            var copy = new JsObject();
            foreach (var (key, value) in claim) copy[key] = value;
            copy["index"] = (double)index;
            copy["infamy"] = EstimatedInfamy(state, country, claim);
            screen.Add(copy);
        }
        return screen;
    }

    internal static double EstimatedInfamy(State state, JsObject country, JsObject claim)
    {
        var target = Helpers.C(state, Js.Str(claim.Get("t")));
        var kind = Js.Str(claim.Get("k"));
        var province = Js.Truthy(claim.Get("prov")) ? Helpers.P(state, Js.Str(claim.Get("prov"))) : null;
        var goal = (JsObject)((JsObject)Tables.Get("WARGOALS"))[kind]!;
        var amount = Number(goal, "inf") * .4 * (Js.StrictEquals(claim.Get("why"), "A fabricated claim") ? 1.5 : 1) *
            (province is not null && IsKinProvince(country, province) ? .6 : 1);
        if (target is null) return amount;
        return amount + (kind switch
        {
            "conquer" or "colony" when province is not null => ConquestInfamy(country, target,
                Number(province, "pop") / Math.Max(1, Helpers.PopOf(state, Js.Str(claim.Get("t")))), kind == "colony" ? .4 : 1, province),
            "annex" => ConquestInfamy(country, target, 1, Js.Truthy(target.Get("civ")) ? 2.2 : 1),
            "puppet" => ConquestInfamy(country, target, 1, .6),
            _ => 0,
        });
    }

    /// <summary>B606: the chance the old page showed beside a cause (warEV's p).</summary>
    internal static double WinChance(State state, JsObject country, JsObject claim)
    {
        var ratio = EvaluateWar(state, country, claim).Ratio;
        return ratio * ratio / (1 + ratio * ratio);
    }

    private static (double Value, double Ratio) EvaluateWar(State state, JsObject country, JsObject claim)
    {
        var tag = Js.Str(country.Get("tag"));
        var rivalTag = Js.Str(claim.Get("t"));
        var rival = Helpers.C(state, rivalTag)!;
        var ours = Backing(state, tag, rivalTag);
        var theirs = (Backing(state, rivalTag, tag) + 1) *
            (Js.Truthy(rival.Get("civ")) ? 1 : 1 + Js.Or0(rival.Get("modern")) / 100 * .6);
        var province = Js.Truthy(claim.Get("prov")) ? Helpers.P(state, Js.Str(claim.Get("prov"))) : null;
        var subject = province ?? Helpers.P(state, Js.Str(rival.Get("cap")))!;
        var union = ((JsObject)Tables.Get("UNIFY_OF"))[tag] as List<object?> ?? [];
        var kin = claim.Get("why") is "Our core" or "Our people" || union.Contains(subject.Get("c"));
        var ratio = ours / theirs * (kin ? 1.7 : 1);
        var probability = ratio * ratio / (1 + ratio * ratio);
        var population = province is null ? 0 : Number(province, "pop");
        var gain = claim.Get("k") switch
        {
            "annex" => Helpers.PopOf(state, rivalTag) / 400 + 8,
            "puppet" => Helpers.PopOf(state, rivalTag) / 500 + 6,
            "colony" => population / 500 + 3,
            "conquer" => population / 400 + 4,
            "free" => 5,
            _ => 6,
        };
        if (kin) gain *= 1.5;
        var infamy = EstimatedInfamy(state, country, claim);
        var crosses = Number(country, "infamy") + infamy > Js.Num(Tables.Get("COAL_AT")) ? 9 : 0;
        return (probability * gain - (1 - probability) * (10 + ours / 100) - theirs / 150 - infamy * .5 - crosses, ratio);
    }

    public static void AiWarMonth(State state)
    {
        var threshold = Js.Num(Tables.Get("COAL_AT"));
        foreach (var (tag, value) in state.Nations)
        {
            var country = (JsObject)value!;
            var infamy = Number(country, "infamy");
            if (!Js.Truthy(country.Get("alive")) || !Js.Truthy(country.Get("ai")) || List(country, "war").Count > 0 ||
                Number(country, "we") > 10 || infamy > threshold - 5 || Helpers.Rng(state) > .035) continue;
            JsObject? best = null;
            var margin = Js.Num(Tables.Get("EV_MARGIN"));
            foreach (var claim in Claims(state, country))
            {
                var target = Js.Str(claim.Get("t"));
                var rival = Helpers.C(state, target)!;
                var id = Js.Str(Js.Truthy(claim.Get("prov")) ? claim.Get("prov") : rival.Get("cap"));
                if (!CanReach(state, tag, id) || Number(Object(country, "truce"), target) > state.T ||
                    Js.StrictEquals(rival.Get("sphere"), tag) || Js.StrictEquals(rival.Get("overlord"), tag) ||
                    (Js.StrictEquals(claim.Get("why"), "A civilizing mission") && Helpers.YearOf(state.T) < 1850 &&
                        !LandAdjacent(state, tag, Js.Str(claim.Get("prov"))))) continue;
                var (score, ratio) = EvaluateWar(state, country, claim);
                if (ratio < (IsGreatPower(state, target) ? 1.8 : 1.2)) continue;
                if (infamy + EstimatedInfamy(state, country, claim) > threshold && ratio > 3 && Helpers.Rng(state) < .2) score += 15;
                if (!(score > margin)) continue;
                margin = score;
                best = claim;
            }
            if (best is not null)
            {
                var target = Js.Str(best.Get("t"));
                DeclareWar(state, tag, target, new JsObject
                {
                    ["k"] = best.Get("k"), ["tag"] = target, ["prov"] = best.Get("prov"), ["cul"] = best.Get("cul"),
                    ["fab"] = Js.StrictEquals(best.Get("why"), "A fabricated claim"),
                });
                continue;
            }
            if (!Js.Truthy(country.Get("civ")) || (country["fab"] as List<object?> ?? []).Count > 0 || !(infamy < 10) ||
                Helpers.Rng(state) >= .2) continue;
            foreach (var (rivalTag, standing) in Object(country, "rel"))
            {
                if (!(Js.Num(standing) < -40) || Helpers.C(state, rivalTag) is not { } rival ||
                    !Js.Truthy(rival.Get("alive")) || IsGreatPower(state, rivalTag)) continue;
                var province = Helpers.ProvsOf(state, rivalTag).FirstOrDefault(p => LandAdjacent(state, tag, Js.Str(p.Get("id"))));
                if (province is null) continue;
                Fabricate(state, country, rivalTag, Js.Str(province.Get("id")));
                break;
            }
        }
    }
}
