#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

public static partial class History
{
    // The exported EVENTS table supplies the dates and order for these dispatches.
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterFinalDecisions()
    {
        RegisterDispatch("mexicanSettlement", "USA", "The Disputed Border",
            "Admission of Texas has brought the United States and Mexico into open dispute.",
            "War began in 1846. Mexico ceded California and New Mexico under the 1848 peace treaty.",
            [
                new("Press the western claim", "Declare war with California and New Mexico as the war goal.", (state, c) =>
                {
                    if (Diplomacy.DeclareWar(state, Js.Str(c.Get("tag")), "MEX", ConquestGoal("MEX", "SFO")) is null)
                        Money.Msg(state, "diplomacy", "The dispute remains unresolved.");
                }),
                new("Seek a border agreement", "Improve Mexican relations by 25.", HistoricalRelations("MEX", 25)),
            ], (state, c) => Events.Alive(state, "MEX") && OwnsProvince(state, "USA", "TEX") &&
                OwnsProvince(state, "MEX", "SFO") && CanIssueUltimatum(state, c, "MEX"));

        RegisterDispatch("reconstruction", "USA", "Reconstruction",
            "The seceded states are back under federal authority. Congress must settle the terms of reunification.",
            "After the Civil War, constitutional amendments abolished slavery and established citizenship and voting protections. Enforcement faced sustained opposition.",
            [
                new("Fund federal enforcement", "Spend two months’ revenue and reduce militancy by 1 in the former Confederate core.", (state, c) =>
                {
                    PublicProgramme(2, 3, 0, 0)(state, c);
                    AdjustReconstructionMilitancy(state, -1);
                }),
                new("Restore local control quickly", "Preserve the treasury. Militancy rises by 0.6 in the former Confederate core.",
                    (state, _) => AdjustReconstructionMilitancy(state, .6)),
            ], (state, c) => state.G.Get("ev") is JsObject seen && Js.Truthy(seen.Get("civilwar")) &&
                !Events.Alive(state, "CSA") && c.Get("reforms") is JsObject reforms &&
                Js.StrictEquals(reforms.Get("slavery"), 2.0) && OwnsProvince(state, "USA", "RIC"));

        RegisterDispatch("korea1894", "JAP", "The Korean Question",
            "Both Japan and Qing China assert influence over Korea.",
            "The First Sino-Japanese War began in 1894, and the Treaty of Shimonoseki ended it in 1895.",
            [
                new("Contest Qing influence", "Chinese relations fall by 30 and Korean relations rise by 15.", (state, c) =>
                {
                    HistoricalRelations("CHI", -30)(state, c);
                    HistoricalRelations("KOR", 15)(state, c);
                }),
                new("Seek a joint settlement", "Chinese relations rise by 20.", HistoricalRelations("CHI", 20)),
            ], (state, _) => Events.Alive(state, "KOR") && Events.Alive(state, "CHI"));

        RegisterDispatch("hague1899", "RUS", "The Hague Peace Conference",
            "A Russian initiative seeks agreement on arbitration and limits to armaments.",
            "The 1899 conference created the Permanent Court of Arbitration. It did not secure general disarmament.",
            [
                new("Sponsor arbitration", "Spend half a month’s revenue for 5 prestige.", PublicProgramme(.5, 5, 0, 0)),
                new("Send observers", "Spend nothing and gain 1 prestige.", PublicProgramme(0, 1, 0, 0)),
            ]);

        RegisterDispatch("norway1905", "SWE", "The Norwegian Union",
            "Norway is demanding dissolution of the union with Sweden.",
            "In 1905 Sweden accepted the dissolution after a Norwegian referendum and negotiations.",
            [
                new("Recognize Norway", "Release Norway as an independent constitutional monarchy. Gain 3 prestige.", (state, c) =>
                {
                    Events.SpawnNation(state, "NOR", "Norway", "Norwegian", "#bf3956", "norwegian", "const", "LIB", ["NOR"], Js.Str(c.Get("tag")));
                    PublicProgramme(0, 3, 0, 0)(state, c);
                }),
                new("Maintain the union", "Retain Norway and increase militancy there by 1.",
                    (state, _) => AdjustProvinceMilitancy(Helpers.P(state, "NOR")!, 1)),
            ], (state, _) => !Events.Alive(state, "NOR") && OwnsProvince(state, "SWE", "NOR"));

        RegisterDispatch("tripoli1911", "OTT", "The Italian Ultimatum",
            "Italy presses for control of Tripolitania.",
            "Italy declared war in 1911 and took control of Libya under the 1912 peace settlement.",
            [
                new("Refuse the ultimatum", "Italy declares war for Tripolitania if the existing diplomacy permits it.", (state, _) =>
                {
                    if (Diplomacy.DeclareWar(state, "SAR", "OTT", ConquestGoal("OTT", "TRP")) is null)
                        Money.Msg(state, "diplomacy", "The ultimatum expires without a declaration of war.");
                }),
                new("Cede Tripolitania", "Transfer Tripolitania to Italy in exchange for peace.",
                    (state, _) => Politics.TransferProvince(state, Helpers.P(state, "TRP")!, "SAR")),
            ], (state, c) => OwnsProvince(state, "OTT", "TRP") && Events.Alive(state, "SAR") &&
                Helpers.C(state, "SAR") is { } italy && Js.StrictEquals(italy.Get("formed"), "ITA") &&
                c.Get("war") is List<object?> { Count: 0 } && CanIssueUltimatum(state, italy, "OTT"));

        RegisterDispatch("july1914", "AUS", "The July Crisis",
            "A dispute with Serbia threatens to draw in Austria's and Serbia's partners.",
            "In 1914 Austria-Hungary's ultimatum to Serbia and the failure of diplomacy led to a wider war.",
            [
                new("Seek mediation", "Improve Serbian and Russian relations by 20.", (state, c) =>
                {
                    HistoricalRelations("SER", 20)(state, c);
                    HistoricalRelations("RUS", 20)(state, c);
                }),
                new("Issue the ultimatum", "Declare war for prestige. Treaty partners will make separate decisions about joining.",
                    StartJulyWar),
            ], (state, c) => Events.Alive(state, "SER") && CanIssueUltimatum(state, c, "SER"));

        RegisterDispatch("suffrage", "GBR", "A Wider Franchise",
            "Parliament can broaden participation in national elections.",
            "The Representation of the People Act 1918 enfranchised most adult men and some women. Equal voting terms followed in 1928.",
            [
                new("Broaden the franchise", "Advance the franchise by one step and reduce capital militancy by 0.5.", (state, c) =>
                {
                    var reforms = (JsObject)c["reforms"]!;
                    reforms["vote"] = Js.Num(reforms.Get("vote")) + 1;
                    PublicProgramme(0, 0, 0, -.5)(state, c);
                }),
                new("Delay the bill", "Capital militancy rises by 0.8.", PublicProgramme(0, 0, 0, .8)),
            ], (_, c) => c.Get("reforms") is JsObject reforms && Js.Num(reforms.Get("vote")) < 3);
    }

    private static bool OwnsProvince(State state, string nation, string province) =>
        Js.StrictEquals(Helpers.P(state, province)?.Get("o"), nation);

    private static bool CanIssueUltimatum(State state, JsObject country, string opponent) =>
        country.Get("war") is List<object?> { Count: 0 } &&
        !(country.Get("truce") is JsObject truces && Js.Num(truces.Get(opponent)) > state.T);

    private static JsObject ConquestGoal(string opponent, string province) =>
        new() { ["k"] = "conquer", ["tag"] = opponent, ["prov"] = province, ["hist"] = 1.0 };

    private static void AdjustReconstructionMilitancy(State state, double change)
    {
        foreach (var id in new[] { "RIC", "NOL" })
            if (OwnsProvince(state, "USA", id))
                AdjustProvinceMilitancy(Helpers.P(state, id)!, change);
    }

    private static void AdjustProvinceMilitancy(JsObject province, double change)
    {
        foreach (var item in (List<object?>)province["pops"]!)
        {
            var pop = (JsObject)item!;
            var militancy = Js.Num(pop.Get("mil")) + change;
            pop["mil"] = change < 0 ? Math.Max(0, militancy) : Math.Min(10, militancy);
        }
    }

    private static void StartJulyWar(State state, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        var goal = new JsObject { ["k"] = "humble", ["tag"] = "SER", ["hist"] = 1.0, ["managed"] = true };
        var war = Diplomacy.DeclareWar(state, tag, "SER", goal);
        if (war is null)
        {
            Money.Msg(state, "diplomacy", "The ultimatum expires without a declaration of war.");
            return;
        }

        war["july"] = new JsObject
        {
            ["wear"] = new JsObject { [tag] = 0.0, ["SER"] = 0.0 },
            ["answers"] = new JsObject(),
            ["general"] = false,
        };
        Money.Msg(state, "diplomacy", "The July Crisis becomes a regional war. Treaty partners must decide whether to intervene.");
    }
}
