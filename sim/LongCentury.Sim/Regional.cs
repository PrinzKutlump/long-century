#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

public static class Regional
{
    private const string CompanySeat = "GBR";
    private const string PunjabSeat = "PUN";

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterCompanyActions()
    {
        Events.CompanyLahore = AcceptLahoreOffer;
        History.RegisterDispatch("companyLahore", CompanySeat, "The Company and Lahore",
            "Company officials ask London for instructions on commercial negotiations with Punjab.",
            "This is an alternate-history decision. It uses the Lahore settlement already modelled in the Punjab campaign.",
            [
                new("Authorise a commercial offer", "Request access to Punjab grain without acquiring Punjab's territory or tax powers.",
                    MakeLahoreOffer),
                new("Keep existing terms", "Leave territory, taxation and commercial rights as they stand.",
                    (state, _) => RememberChoice(state, "companyLahore", "hold")),
            ], (state, _) => Events.Alive(state, PunjabSeat) && PunjabOwnsLahore(state) &&
                ((List<object?>)Tables.Get("COMPANY_DISTRICTS")).Any(id =>
                    LandRevenue.IndiaAdministrator(state, Helpers.P(state, Js.Str(id))) == "East India Company"));
    }

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterPunjabDispatches()
    {
        History.RegisterDispatch("punjabTrade", PunjabSeat, "The Lahore Settlement",
            "The Sikh state faces pressure from the British East India Company. You can open talks or retain a more independent policy.",
            "The Treaty of Lahore ended the First Anglo-Sikh War in 1846. Another war ended with British annexation of Punjab in 1849.",
            [
                new("Negotiate with the Company", "Improve British relations by 20. This opens a later option for fiscal concessions.", (state, c) =>
                {
                    History.HistoricalRelations(CompanySeat, 20)(state, c);
                    RememberChoice(state, "lahore", "talk");
                }),
                new("Insist on independence", "Gain 2 prestige and reduce British relations by 20.", (state, c) =>
                {
                    History.PublicProgramme(0, 2, 0, 0)(state, c);
                    History.HistoricalRelations(CompanySeat, -20)(state, c);
                    RememberChoice(state, "lahore", "hold");
                }),
            ], (state, _) => PunjabCanNegotiate(state));

        History.RegisterDispatch("punjab1849", PunjabSeat, "Revenue and Sovereignty",
            "You previously opened talks. The Company now asks for concessions in exchange for continued cooperation.",
            "In actual history the British annexed the Punjab in March 1849. This settlement is a counterfactual.",
            [
                new("Reduce duties", "Lower tariffs by 10 percentage points and improve British relations by 20.", (state, c) =>
                {
                    c["tariff"] = Math.Max(0, Js.Num(c.Get("tariff")) - .1);
                    History.HistoricalRelations(CompanySeat, 20)(state, c);
                }),
                new("Reject further concessions", "Keep the current tariff. British relations fall by 20.",
                    History.HistoricalRelations(CompanySeat, -20)),
            ], (state, _) => PunjabCanNegotiate(state) &&
                state.G.Get("regionalChoices") is JsObject choices && Js.StrictEquals(choices.Get("lahore"), "talk"));
    }

    private static bool PunjabCanNegotiate(State state) =>
        Events.Alive(state, CompanySeat) && PunjabOwnsLahore(state);

    private static bool PunjabOwnsLahore(State state) => Js.StrictEquals(Helpers.P(state, "LAH")?.Get("o"), PunjabSeat);

    public static JsObject OrderBuilding(State state, JsObject country, JsObject province, string kind,
        Func<JsObject, JsObject, string, JsObject> startBuilding, Func<JsObject, string, string, JsObject> queueBuilding)
    {
        var provinceId = Js.Str(province.Get("id"));
        if (country.Get("bq") is List<object?> entries && entries.OfType<JsObject>().Any(entry =>
            Js.StrictEquals(entry.Get("p"), provinceId) && Js.StrictEquals(entry.Get("b"), kind)))
        {
            const string reason = "Already in the queue.";
            Money.Msg(state, "economy", reason);
            return new JsObject { ["ok"] = false, ["txt"] = reason };
        }

        var result = startBuilding(country, province, kind);
        var order = Js.Truthy(result.Get("full")) ? queueBuilding(country, provinceId, kind) : result;
        var text = order.Get("txt");
        Money.Msg(state, "economy", Js.Str(Js.Truthy(text) ? text : order.Get("why")));
        return order;
    }

    internal static void RememberChoice(State state, string key, string value)
    {
        if (state.G.Get("regionalChoices") is not JsObject choices) state.G["regionalChoices"] = choices = new JsObject();
        choices[key] = value;
    }

    private static void MakeLahoreOffer(State state, JsObject company)
    {
        var punjab = Helpers.C(state, PunjabSeat)!;
        if (Js.Or0(((JsObject)punjab["rel"]!).Get(CompanySeat)) < 0 || Investment.AtWarWith(company, punjab))
        {
            Money.Msg(state, "diplomacy", "Punjab refuses the Company's commercial proposal.");
            return;
        }

        if (Events.AskHuman(state, PunjabSeat, new JsObject { ["a"] = "companyLahore" }, "The Company's commercial proposal",
            "The Company asks for access to Punjab grain, without territory or tax powers.",
            ("Accept the offer", "Punjab sells grain to the Company under a two-year commercial route."),
            ("Refuse the offer", "Nothing changes."))) return;

        AcceptLahoreOffer(state);
    }

    private static void AcceptLahoreOffer(State state)
    {
        if (!Events.Alive(state, CompanySeat) || !Events.Alive(state, PunjabSeat)) return;
        var company = Helpers.C(state, CompanySeat)!;
        RememberChoice(state, "companyLahore", "offer");
        if (company.Get("commercialRoute") is not JsObject route || !(Js.Num(route.Get("until")) > state.T))
        {
            company["commercialRoute"] = new JsObject
            {
                ["seller"] = PunjabSeat, ["good"] = "grain", ["until"] = (double)state.T + 24,
                ["rights"] = new List<object?> { "trade" },
            };
        }
        Money.Msg(state, "diplomacy", "Punjab accepts the Company's commercial proposal.");
    }
}
