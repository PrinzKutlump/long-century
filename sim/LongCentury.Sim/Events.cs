#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// Event helpers from src/events.js (GD14a, split of #747). Card choices, the nation factory, eventsMonth and the
/// EVENTS rows are ported in GD14b; this file holds only the helpers that need no unported module.
/// </summary>
public static class Events
{
    public static bool Alive(State state, string tag) =>
        Helpers.C(state, tag) is { } country && Js.Truthy(country.Get("alive"));

    /// <summary>annexAll(winner,loser): every province of the loser changes hands.</summary>
    public static void AnnexAll(State state, string winner, string loser)
    {
        foreach (var province in Helpers.ProvsOf(state, loser).ToList())
            Politics.TransferProvince(state, province, winner);
    }

    /// <summary>plebisciteDo(to,id): the province joins when it has another owner and the target is alive.</summary>
    public static bool PlebisciteDo(State state, string to, string id)
    {
        var province = Helpers.P(state, id)!;
        var owner = province.Get("o");
        if (!Js.Truthy(owner) || Js.StrictEquals(owner, to) || !Alive(state, to)) return false;
        Politics.TransferProvince(state, province, to);
        Money.Msg(state, "politics",
            $"A plebiscite joins {Js.Str(province.Get("n"))} to {Js.Str(Helpers.C(state, to)!.Get("n"))}.");
        return true;
    }

    /// <summary>annexSphereDo(lord,t): annex a sphere member and add five infamy.</summary>
    public static void AnnexSphereDo(State state, string lord, string tag)
    {
        var lordCountry = Helpers.C(state, lord);
        var member = Helpers.C(state, tag);
        if (lordCountry is null || member is null || !Js.Truthy(lordCountry.Get("alive")) ||
            !Js.Truthy(member.Get("alive"))) return;
        AnnexAll(state, lord, tag);
        lordCountry["infamy"] = Js.Num(lordCountry.Get("infamy")) + 5;
        Money.Msg(state, "diplomacy",
            $"{Js.Str(member.Get("n"))} is annexed by {Js.Str(lordCountry.Get("n"))}.");
    }

    /// <summary>rebelsIn(id,vs,inf,cav): mkArmy("REB",...) with inf infantry then cav cavalry.</summary>
    public static void RebelsIn(State state, string id, string vs, double inf, double cav)
    {
        var army = Military.NewArmy(state, "REB", id, false);
        var units = new List<object?>();
        AddUnits(units, "inf", inf);
        AddUnits(units, "cav", cav);
        army["u"] = units;
        army["reb"] = new JsObject { ["key"] = "I:REA", ["vs"] = vs };
        ((List<object?>)state.G["armies"]!).Add(army);
    }

    private static void AddUnits(List<object?> units, string kind, double count)
    {
        for (double i = 0; i < count; i++)
            units.Add(new JsObject { ["k"] = kind, ["str"] = 1.0, ["org"] = 1.0 });
    }

    /// <summary>mutiny(sz): the Delhi and Calcutta risings.</summary>
    public static void Mutiny(State state, double size)
    {
        if (size <= 0) return;
        RebelsIn(state, "DEL", "GBR", size, Math.Ceiling(size / 5));
        RebelsIn(state, "CAL", "GBR", Math.Ceiling(size * .55), 1);
    }

    /// <summary>landPow(t): strength of the country's land armies, rebels and fleets left out.</summary>
    public static double LandPow(State state, string tag) => Military.TotalLandStrength(state, tag);

    /// <summary>stayOut(w,tags): remove tags from a war, except its two original sides.</summary>
    public static void StayOut(State state, JsObject? war, IEnumerable<string> tags)
    {
        if (war is null) return;
        var attackers = (List<object?>)war["att"]!;
        var defenders = (List<object?>)war["def"]!;
        foreach (var tag in tags)
        {
            var country = Helpers.C(state, tag);
            if (country is null || Js.StrictEquals(attackers.FirstOrDefault(), tag) ||
                Js.StrictEquals(defenders.FirstOrDefault(), tag)) continue;
            if (!attackers.Any(item => Js.StrictEquals(item, tag)) &&
                !defenders.Any(item => Js.StrictEquals(item, tag))) continue;
            attackers = attackers.Where(item => !Js.StrictEquals(item, tag)).ToList();
            defenders = defenders.Where(item => !Js.StrictEquals(item, tag)).ToList();
            war["att"] = attackers;
            war["def"] = defenders;
            var memberships = (List<object?>)country["war"]!;
            country["war"] = memberships
                .Where(item => !Js.StrictEquals(item, war.Get("id"))).ToList();
        }
    }

    /// <summary>claimAfrica(c,n): claim up to n free African provinces, richest first.</summary>
    public static int ClaimAfrica(State state, JsObject country, double n)
    {
        var free = state.PList.Where(province => !Js.Truthy(province.Get("o")) &&
            !Js.Truthy(province.Get("waste")) && !Js.Truthy(province.Get("colz")) &&
            province.Get("f") is string flags && flags.Contains('U') &&
            Diplomacy.AfricaColonies.Contains(Js.Str(province.Get("id")))).ToList();
        World.JsSort(free, (a, b) => Js.Num(b.Get("pop")) - Js.Num(a.Get("pop")));
        var claimed = 0;
        foreach (var province in free)
        {
            if (claimed >= n) break;
            province["colz"] = new JsObject { ["tag"] = country.Get("tag"), ["left"] = 12.0 };
            claimed++;
        }
        return claimed;
    }
}
