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
    private const string EthiopiaSeat = "ETH";
    private const string SardiniaSeat = "SAR";
    private const string BrazilSeat = "BRA";
    private const string ItalyTag = "ITA";
    private const string FranceSeat = "FRA";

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

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterWichaleAndBrazilDispatches()
    {
        History.RegisterDispatch("wichale", EthiopiaSeat, "The Treaty of Wichalē",
            "The choice is whether to enter a treaty with Italy or keep negotiations informal.",
            "The 1889 treaty's Amharic and Italian texts differed over the role of Italy in Ethiopian foreign relations.",
            [
                new("Sign the treaty", "Improve Italian relations by 20. A later dispute over its interpretation may follow.",
                    (state, c) =>
                    {
                        History.HistoricalRelations(SardiniaSeat, 20)(state, c);
                        RememberChoice(state, "wichale", "signed");
                    }),
                new("Leave the treaty unsigned", "Lose 5 Italian relations and retain full freedom of action.",
                    (state, c) =>
                    {
                        History.HistoricalRelations(SardiniaSeat, -5)(state, c);
                        RememberChoice(state, "wichale", "unsigned");
                    }),
            ], (state, _) => Events.Alive(state, SardiniaSeat) &&
                Js.StrictEquals(Helpers.C(state, SardiniaSeat)?.Get("formed"), ItalyTag));

        History.RegisterDispatch("wichaleDenounced", EthiopiaSeat, "The Protectorate Dispute",
            "You signed the treaty. Italy's interpretation is now testing the relationship.",
            "Menelik II rejected Italy's claim to a protectorate. The dispute preceded the Battle of Adwa in 1896.",
            [
                new("Repudiate the disputed clause", "Gain 4 prestige. Italian relations fall by 30.",
                    (state, c) =>
                    {
                        History.PublicProgramme(0, 4, 0, 0)(state, c);
                        History.HistoricalRelations(SardiniaSeat, -30)(state, c);
                    }),
                new("Offer arbitration", "Spend half a month of revenue and gain 10 Italian relations.",
                    (state, c) =>
                    {
                        History.PublicProgramme(.5, 0, 0, 0)(state, c);
                        History.HistoricalRelations(SardiniaSeat, 10)(state, c);
                    }),
            ], (state, _) => Events.Alive(state, SardiniaSeat) && Chose(state, "wichale", "signed"));

        History.RegisterDispatch("wichaleUnsigned", EthiopiaSeat, "Diplomacy Without a Treaty",
            "You declined to sign. Ethiopia can invest in foreign representation without renegotiating treaty clauses.",
            "This dispatch represents a counterfactual in which the 1889 treaty was never signed.",
            [
                new("Fund overseas missions", "Spend one month of revenue. Gain 4 prestige and 10 French relations.",
                    (state, c) =>
                    {
                        History.PublicProgramme(1, 4, 0, 0)(state, c);
                        History.HistoricalRelations(FranceSeat, 10)(state, c);
                    }),
                new("Concentrate on domestic affairs", "Preserve the treasury.", History.PublicProgramme(0, 0, 0, 0)),
            ], (state, _) => Chose(state, "wichale", "unsigned"));

        History.RegisterDispatch("brazilTransition", BrazilSeat, "Citizenship After Abolition",
            "Abolition is now law. The cabinet must decide whether to direct public funding toward education.",
            "Brazil abolished slavery in 1888 and adopted its first republican constitution in 1891. Formal citizenship left large exclusions in practice.",
            [
                new("Fund schooling", "Queue a school in the capital at the normal construction cost.",
                    (state, c) => Buildings.OrderRegional(state, c,
                        Helpers.P(state, Js.Str(c.Get("cap")))!, "school")),
                new("Leave provision to local authorities", "Keep the national treasury intact.",
                    History.PublicProgramme(0, 0, 0, 0)),
            ], (state, c) => Js.StrictEquals((c.Get("reforms") as JsObject)?.Get("slavery"), 2.0) &&
                Js.Truthy(Buildings.BldCan(state, c, Helpers.P(state, Js.Str(c.Get("cap")))!, "school").Get("ok")));
    }

    private static bool Chose(State state, string key, string value) =>
        state.G.Get("regionalChoices") is JsObject choices && Js.StrictEquals(choices.Get(key), value);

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
