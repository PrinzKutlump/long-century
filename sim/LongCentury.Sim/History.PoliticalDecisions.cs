#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

public static partial class History
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterPoliticalDecisions()
    {
        Events.Handlers["influenza1918"] = new Events.EventHandler
        {
            Run = state =>
            {
                state.G["influenzaUntil"] = (double)state.T + 12;
                Money.Msg(state, "politics",
                    "Influenza pandemic: population growth falls for twelve months. Hospitals reduce the demographic penalty.");
                return null;
            },
        };

        RegisterDispatch("zollverein", "PRU", "Extend the Zollverein",
            "Prussia can use its customs union to build influence among the German states.",
            "The Zollverein began in 1834 under Prussian leadership and added members over the following decades.",
            [
                new("Strengthen the union",
                    "Enact the Zollverein decision, adding influence and improving relations among the eligible German states.",
                    FoundZollverein),
                new("Leave membership as it stands", "Make no change to influence or relations.", PublicProgramme(0, 0, 0, 0)),
            ], (state, c) => DecisionsTaken(state, c)?.Contains("zoll") != true);

        RegisterDispatch("polish1863", "RUS", "The January Uprising",
            "Polish leaders demand greater autonomy under the empire.",
            "The January Uprising in Russian-ruled Poland began in 1863 and was defeated in 1864.",
            [
                new("Offer local concessions", "Spend one month’s revenue and reduce Polish militancy by 1.", (state, c) =>
                {
                    PublicProgramme(1, 0, 0, 0)(state, c);
                    UpdatePolishMilitancy(state, c, -1);
                }),
                new("Refuse autonomy", "Spend nothing. Polish militancy rises by 1.", (state, c) => UpdatePolishMilitancy(state, c, 1)),
            ], (state, c) => OwnsProvince(state, Js.Str(c.Get("tag")), "WAR"));

        RegisterDispatch("meijiChoice", "JAP", "The Meiji Restoration",
            "The imperial court challenges the shogunate and proposes a new government.",
            "The Restoration returned governing authority to the emperor in 1868. The Meiji Constitution came later, in 1889.",
            [
                new("Back the Restoration", "Enact the existing Restoration decision and begin modernization.", (state, c) =>
                {
                    var decision = Tables.List("DEC").Cast<JsObject>().First(row => Js.StrictEquals(row.Get("id"), "meiji"));
                    Politics.TakeMeijiDecision(state, c, decision);
                }),
                new("Retain the shogunate", "Keep the current institutions and reduce capital militancy by 0.4.", (state, c) =>
                {
                    c["hold"] = (double)state.T + 120;
                    PublicProgramme(0, 0, 0, -.4)(state, c);
                }),
            ], (state, c) => !Js.Truthy(c.Get("civ")) &&
                (state.G.Get("ev") as JsObject)?.Get("meiji") is null or JsUndefined &&
                !(Js.Num(c.Get("hold")) > state.T) && DecisionsTaken(state, c)?.Contains("meiji") != true);

        RegisterDispatch("congoReform", "BEL", "Responsibility for the Congo",
            "International scrutiny puts pressure on Belgium to answer for abuses in the Congo.",
            "Belgium annexed the Congo Free State in 1908 following international criticism of its administration and abuses.",
            [
                new("Fund civilian oversight", "Spend two months’ revenue and reduce militancy in Belgian-held Congo by 1.", (state, c) =>
                {
                    PublicProgramme(2, 0, 0, 0)(state, c);
                    foreach (var province in CongoProvinces(state, c))
                        AdjustProvinceMilitancy(province, -1);
                }),
                new("Decline funding", "Keep the treasury intact and lose 4 prestige.", PublicProgramme(0, -4, 0, 0)),
            ], (state, c) => CongoProvinces(state, c).Any());

        RegisterDispatch("washingtonNaval", "JAP", "The Washington Naval Treaty",
            "The maritime powers are negotiating limits on capital ships.",
            "The Five-Power Treaty signed in 1922 set limits on capital-ship tonnage for Britain, the United States, Japan, France and Italy.",
            [
                new("Support the agreement", "Improve American and British relations by 15. Fleet capacity stays the same.", (state, c) =>
                {
                    HistoricalRelations("USA", 15)(state, c);
                    HistoricalRelations("GBR", 15)(state, c);
                }),
                new("Stay outside the agreement", "Gain 2 prestige domestically but lose 15 American relations.", (state, c) =>
                {
                    PublicProgramme(0, 2, 0, 0)(state, c);
                    HistoricalRelations("USA", -15)(state, c);
                }),
            ], (state, c) => Js.Truthy(c.Get("civ")) && Events.Alive(state, "USA") && Events.Alive(state, "GBR"));
    }

    private static void FoundZollverein(State state, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        var powers = state.G.Get("gp") as List<object?>;
        foreach (var (other, value) in state.Nations)
        {
            if (other == tag || powers?.Contains(other) == true || value is not JsObject nation ||
                !Js.Truthy(nation.Get("alive")) || !Js.StrictEquals(nation.Get("cul"), "german")) continue;

            if (nation.Get("inf") is not JsObject influence)
                nation["inf"] = influence = new JsObject();
            influence[tag] = Js.Or0(influence.Get(tag)) + 30;
            var relations = (JsObject)nation["rel"]!;
            relations[tag] = Js.Or0(relations.Get(tag)) + 20;
        }
        RecordDecision(state, country, "zoll", "Found the Zollverein");
    }

    private static void UpdatePolishMilitancy(State state, JsObject country, double change)
    {
        foreach (var pop in OwnedPops(state, country).Where(pop => Js.StrictEquals(pop.Get("c"), "polish")))
        {
            var militancy = Js.Num(pop.Get("mil")) + change;
            pop["mil"] = change < 0 ? System.Math.Max(0, militancy) : System.Math.Min(10, militancy);
        }
    }

    private static IEnumerable<JsObject> CongoProvinces(State state, JsObject country) =>
        Helpers.ProvsOf(state, Js.Str(country.Get("tag"))).Where(province =>
            Js.Str(province.Get("n")).Contains("Congo", System.StringComparison.OrdinalIgnoreCase));
}
