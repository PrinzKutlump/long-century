#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// P3 (#2243) "money matters": state gold and factory earnings, home bond settlement, the bankruptcy penalty, tax anger
/// and public works. Every number here is a first try and untested in play.
/// </summary>
public static class MoneyRules
{
    public const double MaxDebtRate = .2, DefaultWorks = .15, BrokeSpending = .5, DesertionKeeps = .8, StrengthFloor = .3;
    public const int BankruptMonths = 24, VoluntaryMonths = 12, InsolventMonths = 6;

    // ---- state gold and factories ----

    public static void ResetEarnings(JsObject c)
    {
        c["_mint"] = 0.0;
        c["_sfIn"] = 0.0;
        c["_sfOut"] = 0.0;
    }

    /// <summary>Gold the state has already put in its treasury this month.</summary>
    public static void Minted(JsObject c, double x) => c["_mint"] = Js.Or0(c.Get("_mint")) + x;

    /// <summary>Money a factory has already paid into (positive) or taken from (negative) the treasury this month.</summary>
    public static void FactoryMoney(JsObject c, double x)
    {
        var key = x < 0 ? "_sfOut" : "_sfIn";
        c[key] = Js.Or0(c.Get(key)) + Math.Abs(x);
    }

    /// <summary>Records the month's gold and factory money in stat and returns what came in and what went out.</summary>
    public static (double In, double Out) Earnings(JsObject c, JsObject stat)
    {
        double mint = Js.Or0(c.Get("_mint")), profit = Js.Or0(c.Get("_sfIn")), loss = Js.Or0(c.Get("_sfOut"));
        stat["mint"] = mint;
        stat["factoryProfit"] = profit;
        stat["factoryLoss"] = loss;
        return (mint + profit, loss);
    }

    // ---- interest ----

    private static IEnumerable<JsObject> ActiveHomeBonds(JsObject c) =>
        c.Get("bonds") is List<object?> rows
            ? rows.OfType<JsObject>().Where(r => Js.StrictEquals(r.Get("status"), Bonds.ActiveStatus) &&
                Js.StrictEquals(r.Get("creditor"), Bonds.HomeCreditor))
            : Enumerable.Empty<JsObject>();

    /// <summary>The part of the debt that home bonds already charge for.</summary>
    public static double BondedDebt(JsObject c) => ActiveHomeBonds(c).Sum(r => Js.Or0(r.Get("principal")));

    /// <summary>Repaid debt retires home bonds, so a bond never charges for more than is still owed.</summary>
    private static void SettleHomeBonds(JsObject c)
    {
        var excess = BondedDebt(c) - Js.Max(0, Js.Or0(c.Get("debt")));
        foreach (var row in ActiveHomeBonds(c).ToList())
        {
            if (!(excess > 0)) return;
            var principal = Js.Or0(row.Get("principal"));
            var cut = Math.Min(principal, excess);
            excess -= cut;
            row["principal"] = principal - cut;
            if (principal - cut <= 0) row["status"] = Bonds.RepaidStatus;
        }
    }

    public static void DefaultHomeBonds(JsObject c)
    {
        foreach (var row in ActiveHomeBonds(c).ToList()) row["status"] = Bonds.DefaultedStatus;
    }

    /// <summary>A month's interest: bonds, plus any debt the bonds do not cover. Each unit of debt is charged once.</summary>
    public static double Interest(State state, JsObject c)
    {
        SettleHomeBonds(c);
        return Money.BondInterest(c) + Money.DebtInterest(state, c);
    }

    /// <summary>
    /// Pays the month's interest to the nation's own middle and rich households (s above 0), by head, and returns what they
    /// got; the caller takes exactly that from the treasury. Debt so moves money from taxpayers to lenders. Bonded and
    /// unbonded debt follow this one rule. With no such household there is no lender to pay, so nothing is charged.
    /// Every bond is a home bond today; a bond with a foreign creditor would need its own payee here.
    /// </summary>
    public static double PayInterest(State state, JsObject c, IEnumerable<JsObject> provinces)
    {
        var interest = Interest(state, c);
        if (!(interest > 0)) return 0;
        var types = (JsObject)Tables.Get("PTYPES");
        var holders = provinces.SelectMany(p => ((List<object?>)p["pops"]!).Cast<JsObject>())
            .Where(q => Js.Num(((JsObject)types[Js.Str(q.Get("t"))]!).Get("s")) > 0 && Js.Or0(q.Get("n")) > 0).ToList();
        var people = holders.Sum(q => Js.Num(q.Get("n")));
        if (!(people > 0)) return 0;
        foreach (var q in holders) q["cash"] = Js.Or0(q.Get("cash")) + interest * (Js.Num(q.Get("n")) / people);
        return interest;
    }

    // ---- bankruptcy ----

    public static bool Broke(State state, JsObject c) => Js.Or0(c.Get("brokeUntil")) > state.T;

    /// <summary>The share of planned state spending that is paid: half while broke.</summary>
    public static double SpendShare(State state, JsObject c) => Broke(state, c) ? BrokeSpending : 1;

    /// <summary>The state spending sliders in force: the chosen ones, or half of each while the state is broke.</summary>
    public static JsObject Spending(State state, JsObject c)
    {
        var chosen = (JsObject)c["sp"]!;
        if (!Broke(state, c)) return chosen;
        var halved = new JsObject();
        foreach (var (key, value) in chosen) halved[key] = Js.Num(value) * SpendShare(state, c);
        return halved;
    }

    /// <summary>State projects wait while the owner is broke; private building goes on.</summary>
    public static bool Paused(State state, JsObject c, JsObject project) =>
        Js.Truthy(project.Get("state")) && Broke(state, c);

    /// <summary>The one penalty for bankruptcy and default: a spell of being broke, desertion and anger.</summary>
    public static int Penalty(State state, JsObject c, int months)
    {
        c["brokeUntil"] = Js.Max(Js.Or0(c.Get("brokeUntil")), state.T + months);
        var deserted = 0;
        if (state.G.Get("armies") is List<object?> armies)
            foreach (var army in armies.OfType<JsObject>())
            {
                if (!Js.StrictEquals(army.Get("o"), c.Get("tag"))) continue;
                foreach (var unit in ((List<object?>)army["u"]!).Cast<JsObject>())
                {
                    var strength = Js.Num(unit.Get("str"));
                    if (strength > StrengthFloor) unit["str"] = Js.Max(StrengthFloor, strength * DesertionKeeps);
                    deserted++;
                }
            }
        foreach (var province in Helpers.ProvsOf(state, Js.Str(c.Get("tag"))))
            foreach (var pop in ((List<object?>)province["pops"]!).Cast<JsObject>())
            {
                var type = Js.Str(pop.Get("t"));
                var anger = type is "SOL" or "OFF" or "BUR" ? 2 : .5;
                pop["mil"] = Js.Min(10, Js.Or0(pop.Get("mil")) + anger);
            }
        return deserted;
    }

    /// <summary>
    /// Six months in a row with an empty treasury force a default. It runs before the month's orders, so what the state
    /// orders and what it pays for are decided by the same broke flag.
    /// </summary>
    public static void DefaultInsolvent(State state)
    {
        foreach (var (_, value) in state.Nations)
        {
            var c = (JsObject)value!;
            if (Js.Truthy(c.Get("alive")) && Js.Or0(c.Get("insol")) >= InsolventMonths && Js.Num(c.Get("tr")) < 0)
                Money.DefaultDebt(state, c, false);
        }
    }

    // ---- tax anger and public works ----

    /// <summary>Militancy added by a heavy tax on the pop's class (0 poor, 1 middle, 2 rich). Slaves pay no tax.</summary>
    public static double TaxAnger(JsObject c, string type, double stratum)
    {
        if (type == "SLA" || c.Get("tax") is not List<object?> tax) return 0;
        var i = (int)stratum;
        var (weight, free) = i == 0 ? (6.0, .35) : i == 1 ? (3.0, .50) : (1.5, .65);
        return Math.Max(0, weight * (Js.Or0(tax[i]) - free));
    }

    /// <summary>The share of spare cash spent on public works each month.</summary>
    public static double WorksShare(JsObject c) =>
        c.Get("works") is double share ? share : DefaultWorks; // every nation, player included, until the player sets the slider

    /// <summary>Public works this month: the share of cash above four months' income, halved while broke.</summary>
    public static double Works(State state, JsObject c, double lastIncome)
    {
        var spare = Js.Num(c.Get("tr")) - lastIncome * 4;
        return spare > 0 ? spare * WorksShare(c) * SpendShare(state, c) : 0;
    }
}
