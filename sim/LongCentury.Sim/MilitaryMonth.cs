#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Military
{
    public static void ArmyMonth(State state)
    {
        var armies = BattleArray(state.G, "armies").Cast<JsObject>();
        foreach (var army in armies)
        {
            army["_fought"] = 0.0;
            army["_lost"] = 0.0;
            army["bt"] = 0.0;
        }

        MoveArmies(state);
        BattleTick(state);
        SiegeTick(state);
        BlockadeMonth(state);

        foreach (var army in armies)
        {
            var moving = BattleArray(army, "path").Count > 0;
            if (Js.Truthy(army.Get("tr")) && !moving) army["tr"] = null;
            var landing = Num(army.Get("lnd"));
            if (landing > 0) army["lnd"] = landing - 1;
            if (!Js.Truthy(army.Get("naval")))
            {
                var cap = Js.Truthy(army.Get("dc")) ? Num(army.Get("dc")) : 3;
                army["dig"] = moving || Js.Truthy(army.Get("_mv")) || Js.Truthy(army.Get("_lost"))
                    ? 0 : Math.Min(cap, Js.Or0(army.Get("dig")) + 1);
            }
            army["_mv"] = 0.0;
        }

        ApplyMonthlySupply(state);
        MergeStationaryArmies(state);
        CheckRebellions(state);
        foreach (var (_, entry) in state.Nations)
        {
            var country = (JsObject)entry!;
            if (Js.Truthy(country.Get("alive")))
            {
                RecruitTick(state, country);
                LeaderMonth(state, country);
                MobilizationMonth(state, country);
            }

            var weariness = Num(country.Get("we"));
            if (BattleArray(country, "war").Count == 0)
            {
                country["we"] = Math.Max(0, weariness - .6);
                continue;
            }
            var arms = ((JsObject)country["fill"]!).Get("arms");
            var access = country.Get("access");
            var shortage = 1 - Helpers.Clamp(arms is null or JsUndefined ? 1 : Num(arms), 0, 1);
            var disruption = 1 - Helpers.Clamp(access is null or JsUndefined ? 1 : Num(access), 0, 1);
            country["we"] = Helpers.Clamp(weariness + shortage * .6 + disruption * .8 -
                (shortage < .1 && disruption < .1 ? .25 : 0), 0, 100);
        }
    }

    private static void MergeStationaryArmies(State state)
    {
        var armies = BattleArray(state.G, "armies").Cast<JsObject>().ToArray();
        foreach (var army in armies)
        {
            if (BrigadeCount(army) > 0 || army["gen"] is not JsObject general) continue;
            var country = Helpers.C(state, Js.Str(army.Get("o")));
            if (country is not null && Js.Truthy(country.Get("alive"))) LeaderPool(country).Add(general);
            army["gen"] = null;
        }

        var active = armies.Where(a => BrigadeCount(a) > 0).Cast<object?>().ToList();
        state.G["armies"] = active;
        var byLocation = new Dictionary<string, JsObject>(StringComparer.Ordinal);
        foreach (var army in active.Cast<JsObject>())
        {
            if (BattleArray(army, "path").Count > 0 || Js.Truthy(army.Get("reb"))) continue;
            var tag = Js.Str(army.Get("o"));
            var navalGroup = Js.Truthy(army.Get("naval")) ? (BattleUnits(army).Any(IsWarship) ? "1" : "2") : "0";
            var theatre = Js.Truthy(army.Get("th")) ? Js.Str(army.Get("th")) : "";
            var key = tag + Js.Str(army.Get("loc")) + navalGroup + "|" + theatre + (Js.Truthy(army.Get("xf")) ? "x" : "");
            if (!byLocation.TryGetValue(key, out var target))
            {
                byLocation.Add(key, army);
                continue;
            }

            var size = BrigadeCount(target);
            var incoming = BrigadeCount(army);
            target["dig"] = (Js.Or0(target.Get("dig")) * size + Js.Or0(army.Get("dig")) * incoming) / (size + incoming);
            BattleArray(target, "u").AddRange(BattleArray(army, "u"));
            army["u"] = new List<object?>();
            if (army["gen"] is not JsObject general) continue;
            var country = Helpers.C(state, tag);
            if (target["gen"] is not JsObject incumbent || LeaderScore(general) > LeaderScore(incumbent))
            {
                if (target["gen"] is JsObject replaced && country is not null) LeaderPool(country).Add(replaced);
                target["gen"] = general;
            }
            else if (country is not null) LeaderPool(country).Add(general);
            army["gen"] = null;
        }
        state.G["armies"] = active.Cast<JsObject>().Where(a => BrigadeCount(a) > 0).Cast<object?>().ToList();
    }

    private static void CheckRebellions(State state)
    {
        var occupied = state.PList.Where(p => Js.StrictEquals(p.Get("ctl"), NationTags.Rebels) && Js.Truthy(p.Get("o")))
            .ToLookup(p => Js.Str(p.Get("o")), StringComparer.Ordinal);
        foreach (var tag in state.Nations.Keys.ToArray())
        {
            if (Helpers.C(state, tag) is not { } country) continue;
            if (!Js.Truthy(country.Get("alive"))) continue;
            var held = occupied[tag].ToArray();
            if (held.Length == 0) continue;

            bool RebelsAgainst(JsObject army) => army["reb"] is JsObject rebel && Js.StrictEquals(rebel.Get("vs"), tag);
            var armies = BattleArray(state.G, "armies").Cast<JsObject>();
            var rebelArmy = armies.FirstOrDefault(RebelsAgainst);
            if (rebelArmy is null)
            {
                foreach (var p in held) p["ctl"] = p["o"];
                continue;
            }

            var share = Helpers.Sum(held, p => Num(p.Get("pop"))) / Math.Max(1, Helpers.PopOf(state, tag));
            var capitalHeld = held.Any(p => Js.StrictEquals(p.Get("id"), country.Get("cap")));
            var months = share > .3 || capitalHeld ? Js.Or0(country.Get("_rebM")) + 1 : 0;
            country["_rebM"] = months;
            if (months < 3) continue;

            var key = Js.Str(((JsObject)rebelArmy["reb"]!).Get("key"));
            state.G["armies"] = armies.Where(a => !RebelsAgainst(a)).Cast<object?>().ToList();
            foreach (var p in held) p["ctl"] = p["o"];
            country["_rebM"] = 0.0;
            if (key.StartsWith("N:", StringComparison.Ordinal) && SecessionBlocked(state, country, key[2..]))
            {
                var culture = key[2..];
                foreach (var province in Helpers.ProvsOf(state, tag))
                foreach (var pop in BattleArray(province, "pops").Cast<JsObject>())
                    if (Js.StrictEquals(pop.Get("c"), culture)) pop["mil"] = Math.Max(0, Num(pop.Get("mil")) - 2);
                Money.Msg(state, "war", $"The revolt of the {culture} is put down in {country.Get("n")}: the state is still strong enough.");
            }
            else Politics.RebelWin(state, country, key);
        }
    }

    private static bool SecessionBlocked(State state, JsObject country, string culture)
    {
        var tag = Js.Str(country.Get("tag"));
        var configured = ((JsObject)Tables.Get("TANZ_PATRON"))[tag] as JsObject;
        var patron = configured?[culture] as string;
        if (string.IsNullOrEmpty(patron) && Tables.List("TANZ_ORTHODOX").Contains(culture)) patron = NationTags.Of("Russia");

        var month = Num(state.G.Get("t"));
        var weaknesses = 0;
        var lastLoss = country.Get("lostLand");
        if (lastLoss is not (null or JsUndefined) && month - Num(lastLoss) <= 60) weaknesses++;
        var provinces = Helpers.ProvsOf(state, tag);
        var unrest = Helpers.Sum(provinces, p => Js.Or0(p.Get("un"))) / Math.Max(1, provinces.Count);
        if (Js.Or0(country.Get("we")) > 50 || unrest >= 25) weaknesses++;
        if (country["dflt"] is JsObject defaulted && month - Num(defaulted.Get("t")) <= 120) weaknesses++;
        if (patron is not null && Helpers.C(state, patron) is { } patronCountry && Js.Truthy(patronCountry.Get("alive")) &&
            TotalLandStrength(state, tag) < .5 * TotalLandStrength(state, patron)) weaknesses++;

        var programId = Js.Str(((JsObject)Tables.Get("TANZ_ID")).Get(tag));
        var program = (country["prog"] as JsObject)?[programId] as JsObject;
        var guarantees = (program?["flags"] as JsObject)?["guar"] as JsObject;
        if (patron is not null && Js.StrictEquals(guarantees?.Get(culture), patron)) weaknesses++;
        return weaknesses < Num(Tables.Get("TANZ_SECESSION_NEED"));
    }

    internal static double TotalLandStrength(State state, string tag) =>
        Helpers.Sum(BattleArray(state.G, "armies").Cast<JsObject>().Where(a =>
            Js.StrictEquals(a.Get("o"), tag) && !Js.Truthy(a.Get("naval")) && !Js.Truthy(a.Get("reb"))),
            army => Helpers.Sum(BattleUnits(army), u => MilitaryUnitStrength(Helpers.C(state, tag), u)));
}
