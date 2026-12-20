#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

public static partial class Events
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterDomesticCards()
    {
        AttachCard("famine", _ => [NationTags.Of("United Kingdom")], FamineCard);
        AttachCard("y1848", RevolutionaryCapitals, RevolutionCard);
        AttachCard("taiping", _ => [NationTags.Of("Qing China")], TaipingCard);
        AttachCard("civilwar", _ => [NationTags.Of("United States")], CivilWarCard);
    }

    private static void AttachCard(string id, Func<State, string[]> who, Func<State, JsObject> build)
    {
        var handler = Handlers[id];
        EventChoiceBuilders[id] = build;
        Handlers[id] = new EventHandler
        {
            Condition = handler.Condition, Run = handler.Run, Who = who, Build = build,
        };
    }

    private static JsObject FamineCard(State state) => HistoricalCard("Potato blight in Ireland, 1845",
        "The potato crop has failed across Ireland. Landlords are evicting tenants who cannot pay, and grain is leaving the ports.", "market",
        HistoricalOption("market", "Leave it to the market",
            "The famine lasts about five years. Hundreds of thousands die or leave. No cost to the treasury.", () => Famine(state)),
        HistoricalOption("relief", "Open the ports and fund relief",
            "It costs six months of income, but the famine lasts about two years and many fewer die.", () =>
            {
                var country = Helpers.C(state, NationTags.Of("United Kingdom"))!;
                Pay(country, IncOf(country) * 6);
                state.G["famine"] = new JsObject { ["p"] = NationTags.IrelandProvince, ["until"] = (double)state.T + 24 };
                Money.Msg(state, "politics", "Potato blight: famine in Ireland. Relief works and open ports ease it.");
            }));

    private static string[] RevolutionaryCapitals(State state) => state.Nations
        .Where(entry => entry.Value is JsObject country && Js.Truthy(country.Get("alive")) && Js.Truthy(country.Get("civ")) &&
            Js.StrictEquals(country.Get("gov"), "abs") && Helpers.P(state, Js.Str(country.Get("cap"))) is { } capital &&
            Js.Num(capital.Get("x")) > 1250 && Js.Num(capital.Get("x")) < 1700 && Js.Num(capital.Get("y")) < 520)
        .Select(entry => entry.Key).ToArray();

    private static JsObject RevolutionCard(State state)
    {
        var player = state.Player!;
        var country = Helpers.C(state, player)!;
        var provinces = Helpers.ProvsOf(state, player);
        return HistoricalCard("1848: revolution in the capitals",
            "Crowds fill the streets of the cities of Europe. Students, workers and liberals demand a constitution.", "ride",
            HistoricalOption("ride", "Ride it out",
                "The unrest spreads: workers and the middle class become more militant for a while.", () => Year1848(state)),
            HistoricalOption("const", "Grant a constitution",
                "We become a constitutional monarchy; unrest fades, but the old nobles are angry and we lose 3 prestige.", () =>
                {
                    country["gov"] = "const";
                    ChangePrestige(country, -3);
                    foreach (var province in provinces)
                        foreach (var pop in ((List<object?>)province["pops"]!).Cast<JsObject>())
                            pop["mil"] = Math.Max(0, Js.Num(pop.Get("mil")) - 1);
                    Money.Msg(state, "politics", $"1848: {country["n"]} grants a constitution.");
                }),
            HistoricalOption("crush", "Send in the troops",
                "The revolt is crushed, but militancy rises sharply in the cities and we gain 3 prestige with the other crowns.", () =>
                {
                    Year1848(state);
                    var types = (JsObject)Tables.Get("PTYPES");
                    foreach (var province in provinces)
                        foreach (var pop in ((List<object?>)province["pops"]!).Cast<JsObject>())
                        {
                            var type = Js.Str(pop.Get("t"));
                            if (Js.Num(((JsObject)types[type]!).Get("s")) > 0 || type == NationTags.CraPop)
                                pop["mil"] = Math.Min(10, Js.Num(pop.Get("mil")) + 1);
                        }
                    ChangePrestige(country, 3);
                }));
    }

    private static JsObject TaipingCard(State state) => HistoricalCard("The Taiping rising, 1850",
        "A prophet who says he is Christ's younger brother has raised a huge army in the south, and the land is hungry.", "fight",
        HistoricalOption("fight", "Raise the banner armies",
            "A very large rebel army takes the south. We must beat it in the field.", () => Taiping(state)),
        HistoricalOption("relief", "Cut taxes and feed the south",
            "It costs six months of income, but the rebellion is half the size.", () =>
            {
                var country = Helpers.C(state, NationTags.Of("Qing China"))!;
                Pay(country, IncOf(country) * 6);
                RebelsIn(state, NationTags.NanjingProvince, NationTags.Of("Qing China"), 15, 3);
                RebelsIn(state, NationTags.WuhanProvince, NationTags.Of("Qing China"), 8, 1);
                Money.Msg(state, "war", "The Taiping Heavenly Kingdom rises in the south of China; tax relief weakens it.");
            }),
        HistoricalOption("west", "Hire Western drill",
            "We pay four months of income for 8 trained regiments, but the Great Powers gain a foothold: the rebellion stays large.", () =>
            {
                var country = Helpers.C(state, NationTags.Of("Qing China"))!;
                Pay(country, IncOf(country) * 4);
                var army = Military.NewArmy(state, NationTags.Of("Qing China"), NationTags.NanjingProvince, false);
                AddUnits((List<object?>)army["u"]!, "inf", 8);
                ((List<object?>)state.G["armies"]!).Add(army);
                Taiping(state);
            }));

    private static JsObject CivilWarCard(State state) => HistoricalCard("Secession, 1861",
        "Lincoln's election has led the cotton states to leave the Union. Rebel guns have fired on a federal fort.", "mob",
        HistoricalOption("mob", "Fight and call up everyone",
            "War against the Confederacy. The Union mobilizes fully: more troops, but workers leave farms and mills.", () =>
            {
                CivilWar(state);
                if (Alive(state, NationTags.Of("United States"))) Military.Mobilize(state, Helpers.C(state, NationTags.Of("United States"))!);
            }),
        HistoricalOption("fight", "Fight with the regular army",
            "War against the Confederacy with no mass call-up. The economy is spared but the war may be longer.", () => CivilWar(state)),
        HistoricalOption("go", "Let the South go",
            "A Confederate state is born and the war ends at once. We lose 10 prestige. Slavery stays legal there.", () =>
            {
                CivilWar(state);
                var war = ((List<object?>)state.G["wars"]!).Cast<JsObject>().FirstOrDefault(w => Js.Truthy(w.Get("civil")));
                if (war is not null) Diplomacy.EndWar(state, war, "white");
                ChangePrestige(Helpers.C(state, NationTags.Of("United States"))!, -10);
            }));
}
