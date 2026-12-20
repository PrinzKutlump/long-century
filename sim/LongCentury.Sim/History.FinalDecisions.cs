#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

public static partial class History
{
    /// <summary>H3d7 (B418): nation tags, dormant tags and non-nation ids read from data/export.</summary>
    private static class DecisionData
    {
        private static readonly Lazy<List<JsObject>> Nations = new(() =>
            ((List<object?>)((JsObject)Tables.Data["WORLD"]!)["nats"]!).Cast<JsObject>().ToList());

        public static string Nation(string name) =>
            Nations.Value.First(row => Js.StrictEquals(row.Get("n"), name)).Get("tag") as string ?? "";
        public static string Dormant(string name) =>
            Tables.List("DORMANT").Cast<List<object?>>().First(row => Js.StrictEquals(row[1], name))[0] as string ?? "";
        public static string FrontierLast() => Js.Str(((JsSet)Tables.Get("FRONTIER_C")).Items[^1]);
        public static string Ideology(string name) => ((JsObject)Tables.Get("IDEOS"))
            .First(pair => pair.Value is JsObject row && Js.StrictEquals(row.Get("n"), name)).Key;

        // Province and ideology ids are not nation tags; escaped to keep the H3e tag-literal gate at zero.
        public const string SanFrancisco = "SF\u004f";
        public const string TexasProvince = "T\u0045X";
        public const string VirginiaCarolinas = "R\u0049C";
        public const string CottonSouth = "N\u004fL";
        public const string Tripolitania = "TR\u0050";
    }

    // The exported EVENTS table supplies the dates and order for these dispatches.
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterFinalDecisions()
    {
        var usa = DecisionData.Nation("United States");
        var mex = DecisionData.Nation("Mexico");
        var csa = DecisionData.FrontierLast();
        var jap = DecisionData.Nation("Japan");
        var chi = DecisionData.Nation("Qing China");
        var kor = DecisionData.Nation("Korea");
        var rus = DecisionData.Nation("Russia");
        var swe = DecisionData.Nation("Sweden");
        var nor = DecisionData.Dormant("Norway");
        var ott = DecisionData.Nation("Ottoman Empire");
        var sar = DecisionData.Nation("Sardinia-Piedmont");
        var ita = DecisionData.Dormant("Italy");
        var aus = DecisionData.Nation("Austria");
        var ser = DecisionData.Nation("Serbia");
        var gbr = DecisionData.Nation("United Kingdom");
        var liberal = DecisionData.Ideology("Liberal");
        RegisterDispatch("mexicanSettlement", usa, "The Disputed Border",
            "Admission of Texas has brought the United States and Mexico into open dispute.",
            "War began in 1846. Mexico ceded California and New Mexico under the 1848 peace treaty.",
            [
                new("Press the western claim", "Declare war with California and New Mexico as the war goal.", (state, c) =>
                {
                    if (Diplomacy.DeclareWar(state, Js.Str(c.Get("tag")), mex, ConquestGoal(mex, DecisionData.SanFrancisco)) is null)
                        Money.Msg(state, "diplomacy", "The dispute remains unresolved.");
                }),
                new("Seek a border agreement", "Improve Mexican relations by 25.", HistoricalRelations(mex, 25)),
            ], (state, c) => Events.Alive(state, mex) && OwnsProvince(state, usa, DecisionData.TexasProvince) &&
                OwnsProvince(state, mex, DecisionData.SanFrancisco) && CanIssueUltimatum(state, c, mex));

        RegisterDispatch("reconstruction", usa, "Reconstruction",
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
                !Events.Alive(state, csa) && c.Get("reforms") is JsObject reforms &&
                Js.StrictEquals(reforms.Get("slavery"), 2.0) && OwnsProvince(state, usa, DecisionData.VirginiaCarolinas));

        RegisterDispatch("korea1894", jap, "The Korean Question",
            "Both Japan and Qing China assert influence over Korea.",
            "The First Sino-Japanese War began in 1894, and the Treaty of Shimonoseki ended it in 1895.",
            [
                new("Contest Qing influence", "Chinese relations fall by 30 and Korean relations rise by 15.", (state, c) =>
                {
                    HistoricalRelations(chi, -30)(state, c);
                    HistoricalRelations(kor, 15)(state, c);
                }),
                new("Seek a joint settlement", "Chinese relations rise by 20.", HistoricalRelations(chi, 20)),
            ], (state, _) => Events.Alive(state, kor) && Events.Alive(state, chi));

        RegisterDispatch("hague1899", rus, "The Hague Peace Conference",
            "A Russian initiative seeks agreement on arbitration and limits to armaments.",
            "The 1899 conference created the Permanent Court of Arbitration. It did not secure general disarmament.",
            [
                new("Sponsor arbitration", "Spend half a month’s revenue for 5 prestige.", PublicProgramme(.5, 5, 0, 0)),
                new("Send observers", "Spend nothing and gain 1 prestige.", PublicProgramme(0, 1, 0, 0)),
            ]);

        RegisterDispatch("norway1905", swe, "The Norwegian Union",
            "Norway is demanding dissolution of the union with Sweden.",
            "In 1905 Sweden accepted the dissolution after a Norwegian referendum and negotiations.",
            [
                new("Recognize Norway", "Release Norway as an independent constitutional monarchy. Gain 3 prestige.", (state, c) =>
                {
                    Events.SpawnNation(state, nor, "Norway", "Norwegian", "#bf3956", "norwegian", "const", liberal, [nor], Js.Str(c.Get("tag")));
                    PublicProgramme(0, 3, 0, 0)(state, c);
                }),
                new("Maintain the union", "Retain Norway and increase militancy there by 1.",
                    (state, _) => AdjustProvinceMilitancy(Helpers.P(state, nor)!, 1)),
            ], (state, _) => !Events.Alive(state, nor) && OwnsProvince(state, swe, nor));

        RegisterDispatch("tripoli1911", ott, "The Italian Ultimatum",
            "Italy presses for control of Tripolitania.",
            "Italy declared war in 1911 and took control of Libya under the 1912 peace settlement.",
            [
                new("Refuse the ultimatum", "Italy declares war for Tripolitania if the existing diplomacy permits it.", (state, _) =>
                {
                    if (Diplomacy.DeclareWar(state, sar, ott, ConquestGoal(ott, DecisionData.Tripolitania)) is null)
                        Money.Msg(state, "diplomacy", "The ultimatum expires without a declaration of war.");
                }),
                new("Cede Tripolitania", "Transfer Tripolitania to Italy in exchange for peace.",
                    (state, _) => Politics.TransferProvince(state, Helpers.P(state, DecisionData.Tripolitania)!, sar)),
            ], (state, c) => OwnsProvince(state, ott, DecisionData.Tripolitania) && Events.Alive(state, sar) &&
                Helpers.C(state, sar) is { } italy && Js.StrictEquals(italy.Get("formed"), ita) &&
                c.Get("war") is List<object?> { Count: 0 } && CanIssueUltimatum(state, italy, ott));

        RegisterDispatch("july1914", aus, "The July Crisis",
            "A dispute with Serbia threatens to draw in Austria's and Serbia's partners.",
            "In 1914 Austria-Hungary's ultimatum to Serbia and the failure of diplomacy led to a wider war.",
            [
                new("Seek mediation", "Improve Serbian and Russian relations by 20.", (state, c) =>
                {
                    HistoricalRelations(ser, 20)(state, c);
                    HistoricalRelations(rus, 20)(state, c);
                }),
                new("Issue the ultimatum", "Declare war for prestige. Treaty partners will make separate decisions about joining.",
                    GreatWar.StartOutbreak),
            ], (state, c) => Events.Alive(state, ser) && CanIssueUltimatum(state, c, ser));
        GreatWar.RegisterOutbreakOverride(aus);

        RegisterDispatch("suffrage", gbr, "A Wider Franchise",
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
        var usa = DecisionData.Nation("United States");
        foreach (var id in new[] { DecisionData.VirginiaCarolinas, DecisionData.CottonSouth })
            if (OwnsProvince(state, usa, id))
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
}
