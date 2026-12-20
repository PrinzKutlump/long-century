#nullable enable
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

public static partial class History
{
    // Use the existing exported rows so shock events run before their relief decisions.
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterFinancialDecisions()
    {
        RegisterFinancialPanic("panic1837", "Panic of 1837",
            "Bank suspensions and a prolonged downturn followed the 1837 panic.", 12, .18, false);
        RegisterFinancialPanic("panic1857", "Panic of 1857",
            "The 1857 financial crisis spread across the Atlantic.", 10, .16, true);
        RegisterFinancialPanic("panic1873", "Panic of 1873",
            "The crises of 1873 affected European and American markets and railway finance.", 18, .24, true);
        RegisterFinancialPanic("panic1893", "Panic of 1893",
            "American railway and banking failures contributed to a severe downturn.", 14, .22, false);
        RegisterFinancialPanic("panic1907", "Panic of 1907",
            "Runs on American trust companies disrupted the financial system.", 8, .20, false);
        RegisterFinancialPanic("crash1929", "Stock Market Crash of 1929",
            "The Wall Street crash accompanied the onset of a prolonged international depression.", 30, .34, true);

        RegisterDispatch("gold1931", NationDataIds.Gbr, "Sterling Under Pressure",
            "The government faces a choice between defending monetary commitments and easing credit.",
            "Britain suspended gold convertibility in September 1931.",
            [
                new("Ease credit", "Spend one month’s revenue to halve the remaining worldwide credit penalty at home.", EaseCredit),
                new("Defend sterling", "Keep the treasury intact and gain 2 prestige.", PublicProgramme(0, 2, 0, 0)),
            ], (state, _) => state.G.Get("creditShock") is JsObject shock &&
                Js.Truthy(shock.Get("worldwide")) && Js.Num(shock.Get("until")) > state.T);

        RegisterDispatch("newDeal", NationDataIds.Usa, "The First Hundred Days",
            "Bank failures and unemployment have intensified demands for federal intervention.",
            "The Roosevelt administration passed a series of banking, relief and recovery measures in 1933.",
            [
                new("Fund emergency relief", "Spend two months’ revenue and lower capital militancy by 1.5.", PublicProgramme(2, 0, 0, -1.5)),
                new("Prioritize the budget", "Preserve treasury funds. Capital militancy rises by 1.", PublicProgramme(0, 0, 0, 1)),
            ], (state, _) => state.G.Get("ev") is JsObject seen && Js.Truthy(seen.Get("crash1929")));
    }

    private static void EaseCredit(State state, JsObject country)
    {
        PublicProgramme(1, 0, 0, 0)(state, country);
        country["creditRelief"] = ((JsObject)state.G["creditShock"]!).Get("until");
    }
}
