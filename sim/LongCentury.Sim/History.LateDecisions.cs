#nullable enable
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

public static partial class History
{
    // The exported EVENTS table supplies the dates and order for this batch.
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterLateDecisions()
    {
        var bra = DecisionData.Nation("Brazil");
        var fra = DecisionData.Nation("France");
        var eth = DecisionData.Nation("Ethiopia");
        var sar = DecisionData.Nation("Sardinia-Piedmont");
        var ita = DecisionData.Dormant("Italy");
        var gbr = DecisionData.Nation("United Kingdom");
        var rus = DecisionData.Nation("Russia");
        var per = DecisionData.Nation("Persia");
        var ott = DecisionData.Nation("Ottoman Empire");
        var mex = DecisionData.Nation("Mexico");
        var chi = DecisionData.Nation("Qing China");
        var usa = DecisionData.Nation("United States");
        var tex = DecisionData.Nation("Texas");
        RegisterDispatch("brazilAbolition", bra, "The Golden Law",
            "Abolitionists press for an immediate end to slavery.",
            "Brazil abolished slavery in May 1888 with the Lei Áurea.",
            [
                new("Abolish slavery", "Set the slavery reform to full abolition and gain 5 prestige.", (state, c) =>
                {
                    ((JsObject)c["reforms"]!)["slavery"] = 2.0;
                    PublicProgramme(0, 5, 0, 0)(state, c);
                }),
                new("Delay the law", "Capital militancy rises by 1.", PublicProgramme(0, 0, 0, 1)),
            ], (_, c) => c.Get("reforms") is JsObject reforms && Js.Num(reforms.Get("slavery")) < 2);

        RegisterDispatch("brazilRepublic", bra, "Empire or Republic",
            "Military and republican leaders challenge the monarchy.",
            "The Brazilian monarchy fell in November 1889, and a republic was proclaimed.",
            [
                new("Accept the republic", "Change to republican government and reduce capital militancy by 0.6.",
                    ChangeGovernment("dem", -.6)),
                new("Defend the monarchy", "Keep the present government. Capital militancy rises by 1.",
                    PublicProgramme(0, 0, 0, 1)),
            ], (_, c) => !Js.StrictEquals(c.Get("gov"), "dem"));

        RegisterDispatch("dreyfus", fra, "The Dreyfus Affair",
            "The conviction of an army officer exposes deep divisions over justice and antisemitism.",
            "Alfred Dreyfus was convicted in 1894. His conviction was overturned in 1906.",
            [
                new("Open an independent review", "Spend half a month’s revenue and reduce capital militancy by 0.6.",
                    PublicProgramme(.5, 0, 0, -.6)),
                new("Uphold the military verdict", "Lose 3 prestige and raise capital militancy by 0.6.",
                    PublicProgramme(0, -3, 0, .6)),
            ]);

        RegisterDispatch("adwa", eth, "Ethiopian Sovereignty",
            "A dispute over the terms of a treaty with Italy tests Ethiopia's international standing.",
            "Ethiopia defeated Italy at Adwa in 1896 and secured international recognition of its independence.",
            [
                new("Fund diplomatic missions", "Spend one month’s revenue. Gain 6 prestige.", PublicProgramme(1, 6, 0, 0)),
                new("Conserve resources", "Preserve the treasury.", PublicProgramme(0, 0, 0, 0)),
            ], (state, _) => Events.Alive(state, sar) && Js.StrictEquals(Helpers.C(state, sar)!.Get("formed"), ita) &&
                state.G.Get("regionalChoices") is JsObject choices && Js.StrictEquals(choices.Get("wichale"), "signed"));

        RegisterDispatch("fashoda", fra, "The Fashoda Crisis",
            "British and French colonial claims have met on the Upper Nile.",
            "France withdrew from Fashoda rather than risk a war with Britain.",
            [
                new("Seek a settlement", "Improve British relations by 25 at a cost of 2 prestige.", (state, c) =>
                {
                    HistoricalRelations(gbr, 25)(state, c);
                    PublicProgramme(0, -2, 0, 0)(state, c);
                }),
                new("Maintain the claim", "Gain 2 prestige. British relations fall by 30.", (state, c) =>
                {
                    HistoricalRelations(gbr, -30)(state, c);
                    PublicProgramme(0, 2, 0, 0)(state, c);
                }),
            ], (state, c) => Events.Alive(state, gbr) && !Investment.AtWarWith(Helpers.C(state, gbr)!, c));

        RegisterDispatch("russian1905", rus, "The October Manifesto",
            "Strikes and unrest have placed constitutional reform on the agenda.",
            "Nicholas II issued the October Manifesto in 1905, promising civil liberties and a legislative Duma.",
            [
                new("Promise a legislature", "Move to constitutional monarchy. Capital militancy falls by 1.",
                    ChangeGovernment("const", -1)),
                new("Retain absolute rule", "Capital militancy rises by 1.4.", PublicProgramme(0, 0, 0, 1.4)),
            ], (_, c) => Js.StrictEquals(c.Get("gov"), "abs"));

        RegisterDispatch("persianConstitution", per, "The Persian Constitution",
            "Merchants, clerics and reformers press for an elected assembly.",
            "The shah granted a constitution in 1906, and the first Majles convened that year.",
            [
                new("Recognize the assembly", "Move to constitutional monarchy and reduce capital militancy by 0.8.",
                    ChangeGovernment("const", -.8)),
                new("Refuse the petition", "Capital militancy rises by 1.2.", (state, c) =>
                {
                    c["assemblyRefused"] = true;
                    PublicProgramme(0, 0, 0, 1.2)(state, c);
                }),
            ], (_, c) => Js.StrictEquals(c.Get("gov"), "abs"));

        RegisterDispatch("youngTurks", ott, "The Young Turk Revolution",
            "A movement of officers and reformers demands the restoration of parliamentary government.",
            "The Young Turk Revolution restored the Ottoman constitution in 1908.",
            [
                new("Restore parliamentary government", "Move to constitutional monarchy and reduce capital militancy by 1.2.",
                    ChangeGovernment("const", -1.2)),
                new("Reject the demand", "Capital militancy rises by 1.5.", PublicProgramme(0, 0, 0, 1.5)),
            ], (_, c) => Js.StrictEquals(c.Get("gov"), "abs"));

        RegisterDispatch("mexicanRevolution", mex, "The Mexican Revolution",
            "Opposition to the existing regime has grown over contested elections and land inequality.",
            "The 1910 revolt against Porfirio Díaz began a long revolutionary struggle.",
            [
                new("Concede electoral reform", "Increase franchise reform by one step, up to full reform. Capital militancy falls by 1.",
                    (state, c) =>
                    {
                        var reforms = (JsObject)c["reforms"]!;
                        reforms["vote"] = System.Math.Min(3, Js.Or0(reforms.Get("vote")) + 1);
                        PublicProgramme(0, 0, 0, -1)(state, c);
                    }),
                new("Refuse concessions", "Capital militancy rises by 1.5.", PublicProgramme(0, 0, 0, 1.5)),
            ]);

        RegisterDispatch("xinhai", chi, "The Xinhai Revolution",
            "Revolutionaries challenge the Qing dynasty.",
            "The revolution began in 1911. The Qing emperor abdicated in February 1912.",
            [
                new("Accept a republic", "Change to republican government. Capital militancy falls by 1.",
                    ChangeGovernment("dem", -1)),
                new("Defend the dynasty", "Keep the present government. Capital militancy rises by 1.5.",
                    PublicProgramme(0, 0, 0, 1.5)),
            ], (_, c) => Js.StrictEquals(c.Get("gov"), "abs"));

        RegisterDispatch("texasAdmission", usa, "Admission of Texas",
            "Congress can admit an independent Texas to the Union.",
            "Texas entered the Union in December 1845. Mexico disputed the annexation and the border.",
            [
                new("Offer statehood", "Admit Texas and worsen relations with Mexico by 30.", (state, c) =>
                {
                    Politics.TransferProvince(state, Helpers.P(state, tex)!, Js.Str(c.Get("tag")));
                    HistoricalRelations(mex, -30)(state, c);
                }),
                new("Recognize an independent Texas", "Improve Texan relations by 20.", HistoricalRelations(tex, 20)),
            ], (state, _) => Events.Alive(state, tex) &&
                Js.StrictEquals(Helpers.P(state, tex)?.Get("o"), tex) && Helpers.ProvsOf(state, tex).Count == 1 &&
                Helpers.C(state, tex)!.Get("war") is List<object?> { Count: 0 });
    }

    private static System.Action<State, JsObject> ChangeGovernment(string government, double militancy) => (state, c) =>
    {
        c["gov"] = government;
        PublicProgramme(0, 0, 0, militancy)(state, c);
    };
}
