#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Diplomacy
{
    private static List<object?> CoalitionMembers(State state, JsObject target)
    {
        var tag = Js.Str(target.Get("tag"));
        var neighbors = Helpers.ProvsOf(state, tag)
            .SelectMany(p => World.Map.Adj[Js.Str(p.Get("id"))])
            .Select(id => Helpers.P(state, id)!.Get("o")).Where(o => Js.Truthy(o) && !Js.StrictEquals(o, tag));
        var powers = state.G["gp"] as List<object?> ?? [];
        return neighbors.Concat(powers).Distinct().Where(member =>
        {
            var name = Js.Str(member);
            var country = Helpers.C(state, name);
            return country is not null && Js.Truthy(country.Get("alive")) && name != tag &&
                (Js.Truthy(country.Get("civ")) || IsGreatPower(state, name)) && !List(target, "ally").Contains(member) &&
                !Js.StrictEquals(country.Get("sphere"), tag) && !Js.StrictEquals(country.Get("overlord"), tag) &&
                !Js.StrictEquals(target.Get("sphere"), member) && !Js.StrictEquals(target.Get("overlord"), member) &&
                Relation(country, tag) < 50;
        }).ToList();
    }

    /// <summary>Above this share of world output a nation is feared sooner.</summary>
    public const double GiantShare = .2;
    /// <summary>The lowest the coalition line falls to, however large the nation.</summary>
    public const double LowestCoalitionLine = 10;

    /// <summary>Infamy above which a coalition forms: COAL_AT, less 1 for each percent of world output above a fifth.</summary>
    public static double CoalitionLine(State state, string tag)
    {
        double world = 0, own = 0;
        foreach (var (other, row) in state.Nations)
        {
            var country = (JsObject)row!;
            if (!Js.Truthy(country.Get("alive"))) continue;
            var output = Js.Or0((country["stat"] as JsObject)?.Get("gdp"));
            world += output;
            if (other == tag) own = output;
        }
        var line = Js.Num(Tables.Get("COAL_AT"));
        var excess = own / Math.Max(1, world) - GiantShare;
        return excess > 0 ? Math.Max(LowestCoalitionLine, line - excess * 100) : line;
    }

    public static void CoalitionMonth(State state)
    {
        var coalitions = state.G["coal"] as JsObject ?? new JsObject();
        state.G["coal"] = coalitions;
        var month = Number(state.G, "t");
        foreach (var (tag, row) in state.Nations)
        {
            var target = (JsObject)row!;
            var coalition = coalitions[tag] as JsObject;
            if (!Js.Truthy(target.Get("alive")))
            {
                if (coalition is not null) coalitions.Remove(tag);
                continue;
            }

            var infamy = Number(target, "infamy");
            if (coalition is not null)
            {
                if (infamy < CoalitionLine(state, tag) * .6)
                {
                    coalitions.Remove(tag);
                    DiplomacyLog(state, "diplomacy", $"The coalition against {target.Get("n")} breaks up.");
                    continue;
                }
                if (month % 12 == 0) coalition["mem"] = CoalitionMembers(state, target);
                var remaining = List(coalition, "mem").Where(m => Helpers.C(state, Js.Str(m)) is { } ally && Js.Truthy(ally.Get("alive"))).ToList();
                coalition["mem"] = remaining;
                if (remaining.Count < 2)
                {
                    coalitions.Remove(tag);
                    continue;
                }
                if (month % 2 == 0 && Helpers.Rng(state) < .6) LaunchContainmentWar(state, target, remaining);
                continue;
            }

            if (infamy <= CoalitionLine(state, tag)) continue;
            var members = CoalitionMembers(state, target);
            if (members.Count < 2) continue;
            coalitions[tag] = new JsObject { ["t0"] = state.G.Get("t"), ["mem"] = members };
            state.G["coalN"] = Js.Or0(state.G.Get("coalN")) + 1;
            foreach (var a in members.Cast<string>())
            foreach (var b in members.Cast<string>())
            {
                var ally = Helpers.C(state, a)!;
                if (a != b && ally["rel"] is JsObject rows) rows[b] = Math.Min(150, Relation(ally, b) + 10);
            }
            foreach (var a in members.Cast<string>())
            {
                var ally = Helpers.C(state, a)!;
                Object(ally, "rel")[tag] = Relation(ally, tag) - 20;
                Object(target, "rel")[a] = Relation(target, a) - 20;
            }

            var names = string.Join(", ", members.Take(5).Select(m => Helpers.C(state, Js.Str(m))!.Get("n")));
            DiplomacyLog(state, "diplomacy", $"A coalition forms against {target.Get("n")} ({names}{(members.Count > 5 ? " and others" : "")}).");
        }
    }

    private static void LaunchContainmentWar(State state, JsObject target, List<object?> members)
    {
        var tag = Js.Str(target.Get("tag"));
        var capital = Js.Str(target.Get("cap"));
        string? best = null;
        var threshold = .95;
        foreach (var contender in members.Cast<string>())
        {
            var member = Helpers.C(state, contender)!;
            if (!Js.Truthy(member.Get("ai")) || !Js.Truthy(member.Get("alive")) || List(member, "war").Count > 0 ||
                Js.Or0(Object(member, "truce").Get(tag)) > Number(state.G, "t") || SharesWar(member, target) ||
                !CanReach(state, contender, capital)) continue;

            var strength = SideStrength(state, contender, tag);
            foreach (var ally in members.Cast<string>())
                if (ally != contender && List(Helpers.C(state, ally)!, "war").Count < 2)
                    strength += Military.TotalLandStrength(state, ally) * .5;
            var ratio = strength / (SideStrength(state, tag, contender) + 1);
            if (!(ratio > threshold)) continue;
            threshold = ratio;
            best = contender;
        }
        if (best is null) return;
        var gain = (target["gains"] as List<object?> ?? []).Cast<JsObject>()
            .LastOrDefault(g => Js.StrictEquals(Helpers.P(state, Js.Str(g.Get("id")))!.Get("o"), tag));
        var goal = new JsObject { ["k"] = "contain", ["tag"] = tag, ["prov"] = gain?.Get("id") };
        if (DeclareWar(state, best, tag, goal) is not null) state.G["containWars"] = Js.Or0(state.G.Get("containWars")) + 1;
    }

    internal static double SideStrength(State state, string tag, string rival)
    {
        var country = Helpers.C(state, tag)!;
        var strength = Military.TotalLandStrength(state, tag);
        foreach (var ally in List(country, "ally").Cast<string>())
            if (ally != rival && Helpers.C(state, ally) is { } allied && Js.Truthy(allied.Get("alive")))
                strength += CountryStrength(ally, allied) * .6;
        if (country["sphere"] is string sphere && sphere.Length > 0 && sphere != rival)
            strength += CountryStrength(sphere, Helpers.C(state, sphere)) * .7;
        return strength;

        double CountryStrength(string owner, JsObject? nation) =>
            Helpers.Sum(List(state.G, "armies").Cast<JsObject>().Where(a =>
                Js.StrictEquals(a.Get("o"), owner) && !Js.Truthy(a.Get("naval"))),
                a => Helpers.Sum(List(a, "u").Cast<JsObject>(), u => Military.MilitaryUnitStrength(nation, u)));
    }

    internal static bool CanReach(State state, string attacker, string province) =>
        Helpers.ProvsOf(state, attacker).Any(p => World.Map.Adj[Js.Str(p.Get("id"))].Contains(province)) ||
        (Military.TransportCapacity(state, attacker) > 4 && Js.Truthy(Helpers.P(state, province)!.Get("sea")));
}
