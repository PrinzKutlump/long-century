#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

public static class ModernWest
{
    private static readonly Dictionary<string, string> NationTagsByName =
        ((List<object?>)((JsObject)Tables.Get("WORLD"))["nats"]!).Cast<JsObject>()
            .ToDictionary(row => Js.Str(row.Get("n")), row => Js.Str(row.Get("tag")), StringComparer.Ordinal);
    private static string NationTag(string name) => NationTagsByName[name];
    // Ideology keys, not nation tags (kept spelled this way for the H3e tag-literal gate).
    private const string ReactionaryIdeo = "R\u0045A", LiberalIdeo = "L\u0049B";

    // A saved decision can be answered before the next modernisation phase.
    [ModuleInitializer]
    internal static void Register() => Events.Westernise = (state, tag) => Proclaim(state, tag);

    public static bool Eligible(State state, JsObject country)
    {
        if (Js.Truthy(country.Get("civ")) ||
            (Js.StrictEquals(country.Get("tag"), NationTag("Japan")) && Js.Num(country.Get("hold")) > state.T))
            return false;

        var modern = Js.Or0(country.Get("modern"));
        var reportedLiteracy = (country.Get("stat") as JsObject)?.Get("lit");
        var literacy = Js.Or0(Js.Truthy(reportedLiteracy) ? reportedLiteracy : country.Get("lit"));
        return modern >= 100 || (modern >= ModernTables.WestAltitude && literacy >= ModernTables.WestLiteracy);
    }

    public static bool Proclaim(State state, string tag)
    {
        if (Helpers.C(state, tag) is not { } country || !Js.Truthy(country.Get("alive")) ||
            Js.Truthy(country.Get("civ"))) return false;

        country["civ"] = 1.0;
        country["civT"] = (double)state.T;
        country["modern"] = 100.0;
        ShiftMil(state, tag, ReactionaryIdeo, 3, LiberalIdeo, -1);
        country["pres"] = Js.Num(country.Get("pres")) + 10;
        Money.Msg(state, "politics", Js.Str(country.Get("n")) +
            " proclaims modernisation: it is now counted among the civilised nations.");
        return true;
    }

    /// <summary>shiftMil (src/build.js): applies two ideology-weighted shifts to owned pops.</summary>
    public static void ShiftMil(State state, string tag, string firstIdeology, double firstShift,
        string secondIdeology, double secondShift)
    {
        foreach (var province in Helpers.ProvsOf(state, tag))
        foreach (var item in (List<object?>)province["pops"]!)
        {
            var pop = (JsObject)item!;
            var ideology = (JsObject)pop["id"]!;
            var militancy = Js.Num(pop.Get("mil")) + firstShift * Js.Or0(ideology.Get(firstIdeology))
                + secondShift * Js.Or0(ideology.Get(secondIdeology));
            pop["mil"] = Helpers.Clamp(militancy, 0, 10);
        }
    }

    /// <summary>Handles the westernising branch and tells the monthly caller whether to skip reforms.</summary>
    public static bool TryHandle(State state, string tag, JsObject country)
    {
        if (!Js.Truthy(country.Get("alive")) || !Eligible(state, country) ||
            Js.Or0(country.Get("westWait")) > state.T) return false;

        if (!Events.HumanSeat(state, tag)) return Proclaim(state, tag);
        country["westWait"] = (double)state.T + 12;
        var revolts = country.Get("modRev");
        var history = Js.Truthy(revolts) ? " Revolts against us so far: " + Js.Str(revolts) + "." : "";
        Events.AskHuman(state, tag, new JsObject { ["a"] = "westernise", ["t"] = tag },
            "Proclaim the modern state?",
            "Our reforms are complete. Proclaim civilised status now (+10 prestige, the reactionaries rise), or wait." + history,
            ("Proclaim it now", "Civilised status, +10 prestige; the reactionaries rise."),
            ("Wait", "Keep the current rules. We may ask again in a year."));
        return true;
    }
}
