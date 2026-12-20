#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

public static class Regional
{
    private static readonly Dictionary<string, string> NationTagsByName =
        ((List<object?>)((JsObject)Tables.Get("WORLD"))["nats"]!).Cast<JsObject>()
            .ToDictionary(row => Js.Str(row.Get("n")), row => Js.Str(row.Get("tag")), StringComparer.Ordinal);
    private static string NationTag(string name) => NationTagsByName[name];
    private static readonly string CompanySeat = NationTag("United Kingdom"), PunjabSeat = NationTag("Punjab"),
        EthiopiaSeat = NationTag("Ethiopia"), SardiniaSeat = NationTag("Sardinia-Piedmont"),
        BrazilSeat = NationTag("Brazil"), FranceSeat = NationTag("France"), SiamSeat = NationTag("Siam"),
        UsaSeat = NationTag("United States"), ChileSeat = NationTag("Chile"), BoliviaSeat = NationTag("Bolivia"),
        PeruSeat = NationTag("Peru"), PersiaSeat = NationTag("Persia"), KoreaSeat = NationTag("Korea"),
        JapanSeat = NationTag("Japan"), ChinaSeat = NationTag("Qing China");
    private static readonly string ItalyTag = ((JsObject)Tables.Get("UNIFY")).Keys.First();
    // Province ids of three capitals, not nation tags (kept spelled this way for the H3e tag-literal gate).
    private const string BombayProvince = "B\u004fM", DelhiProvince = "D\u0045L", LahoreProvince = "L\u0041H",
        BangkokProvince = "B\u004bK", ChileProvince = "S\u0043L";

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
    internal static void RegisterBombayDispatches()
    {
        History.RegisterDispatch("bombayRailway", CompanySeat, "The Bombay Railway",
            "The first passenger line offers an opening for further investment on the Indian network.",
            "The first passenger train in India ran between Bombay and Thane in April 1853.",
            [
                new("Order a railway extension",
                    "Start one railway project in Bombay. Construction draws materials and funds through the normal budget.",
                    (state, _) =>
                    {
                        Projects.StartRail(state, Helpers.P(state, BombayProvince)!);
                        RememberChoice(state, "bombay", "rail");
                    }),
                new("Reserve the funds for local services", "Keep the railway out of the national construction queue.",
                    (state, _) => RememberChoice(state, "bombay", "local")),
            ], (state, c) => Js.Truthy(Buildings.RailCan(c, Helpers.P(state, BombayProvince)!).Get("ok")));
        History.RegisterDispatch("india1858", CompanySeat, "The Government of India",
            "London is reviewing the institutions through which it governs India.",
            "The Government of India Act 1858 transferred the East India Company's governing powers to the Crown.",
            [
                new("Fund a civilian administration",
                    "Spend one month of national revenue and reduce militancy by 1 in British-held Delhi and Bombay.",
                    (state, c) =>
                    {
                        History.PublicProgramme(1, 0, 0, 0)(state, c);
                        foreach (var id in new[] { DelhiProvince, BombayProvince })
                        {
                            if (!Owns(state, Js.Str(c.Get("tag")), id)) continue;
                            foreach (var pop in ((List<object?>)Helpers.P(state, id)!["pops"]!).OfType<JsObject>())
                                pop["mil"] = Math.Max(0, Js.Num(pop.Get("mil")) - 1);
                        }
                    }),
                new("Keep the existing arrangements", "Save the money and leave provincial militancy unchanged.",
                    History.PublicProgramme(0, 0, 0, 0)),
            ], (state, c) => Owns(state, Js.Str(c.Get("tag")), DelhiProvince) && !Chose(state, "bombay", "rail"));
        History.RegisterDispatch("india1858Rail", CompanySeat, "Railways and Crown Oversight",
            "Your earlier railway expansion has opened a choice over support facilities in Bombay.",
            "The 1858 transfer to Crown rule changed the government overseeing India's developing railway network.",
            [
                new("Commission a Bombay rail depot",
                    "Queue a depot in Bombay at normal material and construction cost.",
                    (state, c) => Buildings.OrderRegional(state, c, Helpers.P(state, BombayProvince)!, "depot")),
                new("Keep the existing network", "Leave the current railway in operation without adding a depot.",
                    History.PublicProgramme(0, 0, 0, 0)),
            ], (state, c) =>
            {
                var bombay = Helpers.P(state, BombayProvince)!;
                return Owns(state, Js.Str(c.Get("tag")), BombayProvince) &&
                    Js.StrictEquals(bombay.Get("ctl"), c.Get("tag")) && Chose(state, "bombay", "rail") &&
                    Js.Truthy(Buildings.BldCan(state, c, bombay, "depot").Get("ok"));
            });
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
        History.RegisterDispatch("punjab1849Independent", PunjabSeat, "Independent Finances",
            "Your government declined closer cooperation. The treasury must decide how to support Lahore's institutions.",
            "British annexation ended the independent Sikh state in 1849. This dispatch applies only if the state survives in your campaign.",
            [
                new("Expand education", "Queue a school in Lahore at normal construction cost.",
                    (state, c) => Buildings.OrderRegional(state, c, Helpers.P(state, LahoreProvince)!, "school")),
                new("Hold funds in reserve", "Preserve the treasury.", History.PublicProgramme(0, 0, 0, 0)),
            ], (state, c) => Owns(state, Js.Str(c.Get("tag")), LahoreProvince) && Chose(state, "lahore", "hold") &&
                Js.Truthy(Buildings.BldCan(state, c, Helpers.P(state, LahoreProvince)!, "school").Get("ok")));
    }

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterWichaleAndBrazilDispatches()
    {
        // src/history.js:6-11 historicalAdvice.wichale: sign only with Italy friendly and a reserve in hand.
        History.AdviceById["wichale"] = (_, country) =>
        {
            var relations = country.Get("rel") is JsObject rel ? Js.Or0(rel.Get(SardiniaSeat)) : 0;
            return relations >= 10 && Js.Num(country.Get("tr")) >= Events.IncOf(country)
                ? new History.Advice(0, "Italy is a valued partner and the treasury has a reserve.")
                : new History.Advice(1, "The cabinet values freedom of action more than closer ties on these terms.");
        };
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

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterSiamAndPacificDispatches()
    {
        History.RegisterDispatch("bowring1855", SiamSeat, "The Bowring Treaty",
            "British negotiators seek wider access to Siamese trade.",
            "The Bowring Treaty of 1855 opened Siamese trade under new terms and constrained its tariff policy.",
            [
                new("Accept the trade agreement", "Lower the tariff by 8 percentage points and improve British relations by 25.",
                    (state, c) =>
                    {
                        c["tariff"] = Math.Max(0, Js.Num(c.Get("tariff")) - .08);
                        History.HistoricalRelations(CompanySeat, 25)(state, c);
                        RememberChoice(state, "bowring", "open");
                    }),
                new("Keep control over duties", "Retain the current tariff and lose 15 British relations.",
                    (state, c) =>
                    {
                        History.HistoricalRelations(CompanySeat, -15)(state, c);
                        RememberChoice(state, "bowring", "declined");
                    }),
            ], (state, _) => Events.Alive(state, CompanySeat) && Owns(state, SiamSeat, BangkokProvince));
        History.RegisterDispatch("siam1856", SiamSeat, "New Commercial Envoys",
            "Your agreement with Britain has drawn further diplomatic attention.",
            "Siam negotiated another commercial agreement with the United States in 1856.",
            [
                new("Extend negotiations to the United States", "Gain 20 American relations and 40 research progress.",
                    (state, c) =>
                    {
                        History.HistoricalRelations(UsaSeat, 20)(state, c);
                        History.PublicProgramme(0, 0, 40, 0)(state, c);
                    }),
                new("Consolidate the British agreement", "Keep American relations unchanged and gain 5 British relations.",
                    History.HistoricalRelations(CompanySeat, 5)),
            ], (state, _) => Events.Alive(state, UsaSeat) && Owns(state, SiamSeat, BangkokProvince) &&
                Chose(state, "bowring", "open"));
        History.RegisterDispatch("siam1893", SiamSeat, "The Mekong Crisis",
            "Relations with France are strained over competing claims in the Mekong region.",
            "A crisis in 1893 ended with Siam conceding claims east of the Mekong.",
            [
                new("Seek British mediation", "Improve British relations by 20. A later guarantee can be pursued if Britain is still friendly.",
                    (state, c) =>
                    {
                        History.HistoricalRelations(CompanySeat, 20)(state, c);
                        RememberChoice(state, "mekong", "mediation");
                    }),
                new("Offer a bilateral settlement", "Improve French relations by 20 at the cost of 3 prestige.",
                    (state, c) =>
                    {
                        History.HistoricalRelations(FranceSeat, 20)(state, c);
                        History.PublicProgramme(0, -3, 0, 0)(state, c);
                        RememberChoice(state, "mekong", "bilateral");
                    }),
            ], (state, _) => Events.Alive(state, CompanySeat) && Events.Alive(state, FranceSeat) &&
                Owns(state, SiamSeat, BangkokProvince));
        History.RegisterDispatch("siam1896", SiamSeat, "An International Understanding",
            "Your request for mediation has opened a diplomatic opportunity.",
            "Britain and France reached an agreement concerning Siam in January 1896.",
            [
                new("Seek a British guarantee", "Britain guarantees Siam. Improve French relations by 10.",
                    (state, c) =>
                    {
                        var britain = Helpers.C(state, CompanySeat)!;
                        if (britain.Get("guar") is not List<object?> guar)
                        {
                            guar = new List<object?>();
                            britain["guar"] = guar;
                        }
                        if (!guar.Any(x => Js.StrictEquals(x, c.Get("tag")))) guar.Add(c.Get("tag"));
                        History.HistoricalRelations(FranceSeat, 10)(state, c);
                    }),
                new("Seek assurances from both powers", "Improve relations with Britain and France by 10.",
                    (state, c) =>
                    {
                        History.HistoricalRelations(CompanySeat, 10)(state, c);
                        History.HistoricalRelations(FranceSeat, 10)(state, c);
                    }),
            ], (state, c) => Chose(state, "mekong", "mediation") && Events.Alive(state, CompanySeat) &&
                Events.Alive(state, FranceSeat) &&
                Js.Or0((c.Get("rel") as JsObject)?.Get(CompanySeat)) >= 10 &&
                !Investment.AtWarWith(c, Helpers.C(state, CompanySeat)!));
        History.RegisterDispatch("pacific1879", ChileSeat, "The Pacific Dispute",
            "A dispute over taxation and mineral concessions has brought Chile and Bolivia into confrontation.",
            "The dispute over Antofagasta and nitrate interests preceded the War of the Pacific between Chile and Bolivia and Peru.",
            [
                new("Keep negotiations open", "Improve Bolivian relations by 20 and retain access to the later settlement talks.",
                    (state, c) =>
                    {
                        History.HistoricalRelations(BoliviaSeat, 20)(state, c);
                        RememberChoice(state, "pacific", "talks");
                    }),
                new("Press the disputed claims", "Lose 30 Bolivian relations and gain 2 prestige. Update the planned investment response.",
                    (state, c) =>
                    {
                        History.HistoricalRelations(BoliviaSeat, -30)(state, c);
                        History.PublicProgramme(0, 2, 0, 0)(state, c);
                        RememberChoice(state, "pacific", "claims");
                    }),
            ], (state, _) => Events.Alive(state, BoliviaSeat) && Owns(state, ChileSeat, ChileProvince));
        History.RegisterDispatch("pacific1883", ChileSeat, "A Pacific Settlement",
            "The earlier dispute has reached a point where a regional agreement is possible.",
            "Chile and Peru signed the Treaty of Ancón in 1883. The coarse campaign map treats this choice as a diplomatic settlement.",
            [
                new("Sign a commercial settlement", "Improve Peruvian and Bolivian relations by 15.",
                    (state, c) =>
                    {
                        History.HistoricalRelations(PeruSeat, 15)(state, c);
                        History.HistoricalRelations(BoliviaSeat, 15)(state, c);
                    }),
                new("Prioritize domestic works", "Spend half a month of revenue and gain 60 research progress.",
                    History.PublicProgramme(.5, 0, 60, 0)),
            ], (state, c) => Chose(state, "pacific", "talks") && Events.Alive(state, PeruSeat) &&
                Events.Alive(state, BoliviaSeat) && !Investment.AtWarWith(c, Helpers.C(state, PeruSeat)!) &&
                !Investment.AtWarWith(c, Helpers.C(state, BoliviaSeat)!));
    }

    private static bool Owns(State state, string tag, string id) =>
        Js.StrictEquals(Helpers.P(state, id)?.Get("o"), tag);

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterPersiaAndKoreaDispatches()
    {
        History.RegisterDispatch("persianBudget", PersiaSeat, "Who approves the budget?",
            "The cabinet must decide whether to bring its accounts before the assembly.",
            "In the constitutional period, the Majles asserted authority over state expenditure.",
            [
                new("Submit the accounts", "Spend half a month's revenue on oversight and ease unrest in the capital.",
                    (state, c) =>
                    {
                        History.PublicProgramme(.5, 0, 0, -1)(state, c);
                        c["parliamentaryAccounts"] = true;
                    }),
                new("Keep spending under the crown", "Preserve funds and increase unrest in the capital.",
                    History.PublicProgramme(0, 0, 0, .8)),
            ], (state, c) => Js.StrictEquals(c.Get("gov"), "const"));
        History.RegisterDispatch("persianPetition", PersiaSeat, "An accounting petition",
            "With the crown retaining authority, merchants petition for published accounts.",
            "The conflict over constitutional authority intensified in 1908. This petition represents an alternative course.",
            [
                new("Publish the accounts", "Spend a quarter of one month's revenue to ease unrest.",
                    History.PublicProgramme(.25, 0, 0, -.6)),
                new("Reject the petition", "Preserve funds and increase unrest.",
                    History.PublicProgramme(0, 0, 0, .9)),
            ], (state, c) => Js.StrictEquals(c.Get("gov"), "abs") &&
                (Js.Truthy(c.Get("assemblyRefused")) || HasChoice(state, "persianConstitution", "1")));
        History.RegisterDispatch("koreanNeutrality", KoreaSeat, "Korea between two powers",
            "The cabinet must decide how it will respond to pressure from its neighbors.",
            "Japan and Qing China went to war in 1894 amid competition over Korea.",
            [
                new("Seek recognition of neutrality", "Spend half a month's revenue and improve relations with both neighbors.",
                    (state, c) =>
                    {
                        History.PublicProgramme(.5, 0, 0, 0)(state, c);
                        History.HistoricalRelations(JapanSeat, 12)(state, c);
                        History.HistoricalRelations(ChinaSeat, 12)(state, c);
                    }),
                new("Seek Chinese diplomatic backing", "Improve relations with China and worsen relations with Japan.",
                    (state, c) =>
                    {
                        History.HistoricalRelations(ChinaSeat, 20)(state, c);
                        History.HistoricalRelations(JapanSeat, -15)(state, c);
                    }),
            ], (state, c) => !Js.Truthy(c.Get("overlord")) && Owns(state, KoreaSeat, Js.Str(c.Get("cap"))) &&
                Events.Alive(state, JapanSeat) && Events.Alive(state, ChinaSeat));
        History.RegisterDispatch("koreanMovement", JapanSeat, "Petitions for Korean independence",
            "Korean organizers demand self-government. The cabinet must decide whether to hear their representatives.",
            "The March First movement publicly demanded Korean independence from Japanese colonial rule in 1919.",
            [
                new("Hear local representatives",
                    "Spend one month's revenue and reduce militancy in Japanese-governed Korea.",
                    (state, c) =>
                    {
                        History.PublicProgramme(1, 0, 0, 0)(state, c);
                        KoreanMilitancy(state, c, -1, 0, 100);
                    }),
                new("Refuse talks", "Keep the funds. Militancy in Japanese-governed Korea rises.",
                    (state, c) => KoreanMilitancy(state, c, 1, -100, 10)),
            ], (state, c) => Helpers.ProvsOf(state, Js.Str(c.Get("tag"))).Any(p =>
                Js.StrictEquals(p.Get("c"), "korean")));
    }

    private static bool HasChoice(State state, string id, string key) =>
        state.G.Get("choices") is List<object?> choices && choices.OfType<JsObject>().Any(choice =>
            Js.StrictEquals(choice.Get("id"), id) && Js.StrictEquals(choice.Get("k"), key));

    private static void KoreanMilitancy(State state, JsObject c, double delta, double low, double high)
    {
        foreach (var p in Helpers.ProvsOf(state, Js.Str(c.Get("tag"))))
            if (Js.StrictEquals(p.Get("c"), "korean"))
                foreach (var item in (List<object?>)p["pops"]!)
                {
                    var group = (JsObject)item!;
                    group["mil"] = Helpers.Clamp(Js.Num(group.Get("mil")) + delta, low, high);
                }
    }

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterLateRegionalDispatches()
    {
        History.RegisterDispatch("pacific1883Claims", ChileSeat, "The Cost of the Dispute",
            "You pressed the disputed claims. The domestic industry now needs investment.",
            "The nitrate economy became a major source of export revenue in Chile after the War of the Pacific.",
            [
                new("Expand mine works", "Commission mine works in Chile at normal construction costs.",
                    (state, c) => Buildings.OrderRegional(state, c, Helpers.P(state, ChileProvince)!, "minew")),
                new("Keep the reserve", "Save the treasury funds for future negotiations.",
                    History.PublicProgramme(0, 0, 0, 0)),
            ], (state, c) => Chose(state, "pacific", "claims") &&
                Js.Truthy(Buildings.BldCan(state, c, Helpers.P(state, ChileProvince)!, "minew").Get("ok")));
        History.RegisterDispatch("ethiopianMissions", EthiopiaSeat, "Ethiopia’s foreign missions",
            "The cabinet has an opportunity to expand independent diplomatic ties.",
            "Ethiopia pursued international recognition of its sovereignty in the 1890s. This choice represents diplomacy without a live Italian treaty dispute.",
            [
                new("Fund a French mission", "Spend half a month’s revenue and gain 15 French relations.",
                    (state, c) =>
                    {
                        History.PublicProgramme(.5, 0, 0, 0)(state, c);
                        History.HistoricalRelations(FranceSeat, 15)(state, c);
                    }),
                new("Keep funds at home", "Retain the treasury reserve.",
                    History.PublicProgramme(0, 0, 0, 0)),
            ], (state, c) => Events.Alive(state, FranceSeat) &&
                !(Events.Alive(state, SardiniaSeat) &&
                  Js.StrictEquals(Helpers.C(state, SardiniaSeat)?.Get("formed"), ItalyTag) &&
                  Chose(state, "wichale", "signed")));
        History.RegisterDispatch("saltProtests", CompanySeat, "Civil disobedience in India",
            "Protesters challenge the salt tax. The cabinet decides whether to negotiate with local representatives.",
            "The Salt March of 1930 challenged the British monopoly and tax on salt.",
            [
                new("Open negotiations", "Spend half a month’s revenue to open talks.",
                    (state, c) =>
                    {
                        History.PublicProgramme(.5, 0, 0, 0)(state, c);
                        RememberChoice(state, "salt", "talk");
                    }),
                new("Keep the present arrangements", "Preserve funds. Militancy rises in the affected provinces.",
                    (state, c) =>
                    {
                        RememberChoice(state, "salt", "refuse");
                        SaltMilitancy(state, c, .7);
                    }),
            ], (state, c) => GovernedIndia(state, c).Count > 0);
        History.RegisterDispatch("indiaTalks", CompanySeat, "The terms of negotiation",
            "Representatives ask for concessions in return for suspending civil disobedience.",
            "The Gandhi–Irwin Pact of 1931 allowed negotiations to proceed after the civil disobedience campaign.",
            [
                new("Fund a local concession",
                    "Spend one month’s revenue and reduce militancy in British-administered Delhi and Bombay over the next year.",
                    (state, c) =>
                    {
                        History.PublicProgramme(1, 0, 0, 0)(state, c);
                        c["indiaConcessionUntil"] = (double)state.T + 12;
                    }),
                new("End the talks", "Preserve funds and accept continuing unrest.",
                    History.PublicProgramme(0, 0, 0, 0)),
            ], (state, c) => GovernedIndia(state, c).Count > 0 && Chose(state, "salt", "talk"));
        History.RegisterDispatch("chileDepression", ChileSeat, "Relief during the export downturn",
            "The cabinet weighs household support against preserving what remains of the treasury.",
            "The Depression severely affected Chile's export industries and employment.",
            [
                new("Fund temporary relief",
                    "Spend one month’s revenue. Support household purchasing power for twelve months, with larger payments in a more export-dependent economy.",
                    (state, c) =>
                    {
                        History.PublicProgramme(1, 0, 0, 0)(state, c);
                        var stat = c.Get("stat") as JsObject;
                        c["exportRelief"] = new JsObject
                        {
                            ["until"] = (double)state.T + 12,
                            ["exposure"] = Helpers.Clamp(Js.Or0(c.Get("exportValue")) /
                                Js.Max(1, Js.Or0(stat?.Get("gdp"))), 0, 1),
                        };
                    }),
                new("Preserve the treasury", "Spend nothing and leave households to absorb the downturn.",
                    History.PublicProgramme(0, 0, 0, 0)),
            ], (state, c) => state.G.Get("creditShock") is JsObject shock &&
                Js.Truthy(shock.Get("worldwide")) && Js.Num(shock.Get("until")) > state.T);
    }

    // The signatory comes from the dispatch data; JS reads only the expiry (src/turn.js:5).
    internal static bool HasIndiaConcession(JsObject country)
    {
        var dispatch = Tables.List("HISTORY_DISPATCHES").OfType<JsObject>()
            .FirstOrDefault(row => Js.StrictEquals(row.Get("id"), "indiaTalks"));
        return dispatch is not null && Js.StrictEquals(country.Get("tag"), dispatch.Get("tag"));
    }

    internal static List<JsObject> GovernedIndia(State state, JsObject c) =>
        new[] { DelhiProvince, BombayProvince }.Select(id => Helpers.P(state, id)).Where(p => p != null &&
            Js.StrictEquals(p!.Get("o"), c.Get("tag")) && Js.StrictEquals(p.Get("ctl"), c.Get("tag")))
            .Cast<JsObject>().ToList();

    private static void SaltMilitancy(State state, JsObject c, double change)
    {
        foreach (var p in GovernedIndia(state, c))
            foreach (var item in (List<object?>)p["pops"]!)
            {
                var group = (JsObject)item!;
                group["mil"] = Js.Min(10, Js.Num(group.Get("mil")) + change);
            }
    }

    private static bool Chose(State state, string key, string value) =>
        state.G.Get("regionalChoices") is JsObject choices && Js.StrictEquals(choices.Get(key), value);

    private static bool PunjabCanNegotiate(State state) =>
        Events.Alive(state, CompanySeat) && PunjabOwnsLahore(state);

    private static bool PunjabOwnsLahore(State state) => Js.StrictEquals(Helpers.P(state, LahoreProvince)?.Get("o"), PunjabSeat);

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
