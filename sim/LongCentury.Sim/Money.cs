#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// Money and credit (GD9b #775): src/econ.js lines 214-230 (credit limit, interest, bankruptcy, default, moneyMonth)
/// and histYear (lines 372-377). Port first: every JS quirk (x||0, NaN from missing fields, key creation order) is kept.
/// </summary>
public static class Money
{
    public const double CreditMonths = 60;

    private static readonly Lazy<Dictionary<string, string>> NationTagsByName = new(() =>
    {
        var world = (JsObject)Tables.Get("WORLD");
        var tags = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in ((List<object?>)world["nats"]!).Cast<JsObject>())
            tags[Js.Str(row.Get("n"))] = Js.Str(row.Get("tag"));
        return tags;
    });

    // econ.js reads the relief tag directly; read it from the nation data row instead (H3d3).
    private static string CreditShockNation => NationTagsByName.Value["United States"];

    static Money()
    {
        Steps.Ported["moneyMonth"] = (state, args) => MoneyMonth(state, (JsObject)args[0]!, Js.Truthy(args.Count > 1 ? args[1] : null));
        Steps.Ported["histYear"] = (state, _) => HistYear(state);
    }

    /// <summary>Makes sure the static constructor has registered this file's steps.</summary>
    public static void Register() { }

    private static JsObject Stat(JsObject c) => (JsObject)c["stat"]!;

    /// <summary>creditLimit(c): max(500, (c.stat.inc||0) * 60).</summary>
    public static double CreditLimit(JsObject c) => Js.Max(500, Js.Or0(Stat(c)["inc"]) * CreditMonths);

    /// <summary>interestRate(c): 3% for the top 8 ranks, 4.5% for the top 20, else 6%, plus a debt-to-income charge.</summary>
    public static double InterestRate(State state, JsObject c)
    {
        var inc = Js.Max(1, Js.Or0(Stat(c)["inc"]));
        var d = Js.Or0(c["debt"]) / (inc * 12);
        var rk = state.G["rank"] is List<object?> rank ? rank.IndexOf(c["tag"]) : -1;
        var b = rk >= 0 && rk < 8 ? .03 : rk >= 0 && rk < 20 ? .045 : .06;
        return b + .012 * d + .004 * d * d;
    }

    /// <summary>
    /// creditInvestmentFactor(c) (src/econ.js 378-384, GD9h3 #803): a credit shock cuts a nation's investment for its
    /// duration; a bank or a relief decree halves the cut. Copied as the JS is, including its nation-tag test ("USA").
    /// </summary>
    public static double CreditInvestmentFactor(State state, JsObject c)
    {
        var g = state.G;
        var s = g.Get("creditShock");
        if (!Js.Truthy(s)) return 1;
        var shock = (JsObject)s!;
        if (state.T >= Js.Num(shock.Get("until")) || (!Js.Truthy(shock.Get("worldwide")) && !Js.StrictEquals(c.Get("tag"), CreditShockNation))) return 1;
        var decDone = g.Get("decDone");
        var decisions = Js.Truthy(decDone) ? ((JsObject)decDone!).Get(Js.Str(c.Get("tag"))) : JsUndefined.Value;
        var banked = Js.Truthy(decisions) && ((List<object?>)decisions!).Exists(x => Js.StrictEquals(x, "bank"));
        var cushioned = banked || Js.Num(c.Get("creditRelief")) > state.T;
        return 1 - Js.Num(shock.Get("rate")) * (cushioned ? .5 : 1);
    }

    /// <summary>msg(cat,txt) (econ.js line 350): newest first, at most 80.</summary>
    public static void Msg(State state, string cat, string txt)
    {
        var msgs = (List<object?>)state.G["msgs"]!;
        msgs.Insert(0, new JsObject { ["t"] = state.G["t"], ["cat"] = cat, ["txt"] = txt });
        if (msgs.Count > 80) msgs.RemoveRange(80, msgs.Count - 80);
    }

    private static void Log(State state, string txt) =>
        ((List<object?>)state.G["log"]!).Insert(0, new JsObject { ["t"] = state.G["t"], ["txt"] = txt });

    /// <summary>bankrupt(c): no debt left to wipe, so unpaid soldiers desert (a fifth of every unit).</summary>
    public static void Bankrupt(State state, JsObject c, int months = MoneyRules.BankruptMonths)
    {
        var t = Js.Num(state.G["t"]);
        c["tr"] = Js.Max(0, Js.Num(c["tr"]));
        c["pres"] = Js.Max(0, Js.Num(c["pres"]) - 4);
        c["noBorrow"] = Js.Max(Js.Or0(c["noBorrow"]), t + 24);
        var n = MoneyRules.Penalty(state, c, months);
        c["bankN"] = Js.Or0(c["bankN"]) + 1;
        if (n == 0) return;
        var txt = Js.Str(c["n"]) + " cannot pay its soldiers: they desert.";
        Msg(state, "diplomacy", txt);
        Log(state, txt);
    }

    /// <summary>defaultDebt(c, voluntary): clears the debt, costs prestige, shuts credit ten years, angers the Great Powers.</summary>
    public static void DefaultDebt(State state, JsObject c, bool voluntary)
    {
        var g = state.G;
        var t = Js.Num(g["t"]);
        var old = Js.Or0(c["debt"]);
        c["insol"] = 0.0;
        if (old <= 0)
        {
            Bankrupt(state, c, voluntary ? MoneyRules.VoluntaryMonths : MoneyRules.BankruptMonths);
            return;
        }
        c["debt"] = 0.0;
        MoneyRules.DefaultHomeBonds(c);
        MoneyRules.Penalty(state, c, voluntary ? MoneyRules.VoluntaryMonths : MoneyRules.BankruptMonths);
        c["tr"] = Js.Max(0, Js.Num(c["tr"]));
        c["noBorrow"] = t + 120;
        c["pres"] = Js.Max(0, Js.Num(c["pres"]) - (voluntary ? 10 : 15));
        var nations = state.Nations;
        var cr = new List<object?>();
        if (Js.Truthy(g["gp"]))
            foreach (var tag in (List<object?>)g["gp"]!)
                if (!Js.StrictEquals(tag, c["tag"]) && nations[(string)tag!] is JsObject other && Js.Truthy(other["alive"])) cr.Add(tag);
        c["dflt"] = new JsObject { ["t"] = t, ["cr"] = cr, ["amt"] = old };
        var rel = (JsObject)c["rel"]!;
        foreach (var tag in cr.Cast<string>())
        {
            rel[tag] = Js.Or0(rel[tag]) - 30;
            var theirs = (JsObject)((JsObject)nations[tag]!)["rel"]!;
            var me = (string)c["tag"]!;
            theirs[me] = Js.Or0(theirs[me]) - 30;
        }
        g["bankr"] = Js.Or0(g["bankr"]) + 1;
        if (!Js.Truthy(g["defaults"])) g["defaults"] = new List<object?>();
        var defaults = (List<object?>)g["defaults"]!;
        defaults.Add(new JsObject { ["t"] = t, ["tag"] = c["tag"], ["amt"] = old });
        if (defaults.Count > 60) defaults.RemoveAt(0);
        var names = cr.Cast<string>().Select(tag => Js.Str(((JsObject)nations[tag]!)["n"])).Take(3);
        var txt = Js.Str(c["n"]) + " defaults on its debts" + (cr.Count > 0 ? "; " + string.Join(", ", names) + " are furious" : "") + ".";
        Msg(state, "diplomacy", txt);
        Log(state, txt);
    }

    /// <summary>
    /// moneyMonth(TS, warm): money follows output. Gold strikes and bank credit when money runs short against what the
    /// world makes; credit called in, pro rata, when there is too much.
    /// </summary>
    public static void MoneyMonth(State state, JsObject ts, bool warm)
    {
        var g = state.G;
        var goods = (JsObject)Tables.Get("GOODS");
        double r = 0;
        foreach (var good in Tables.List("GK")) r += Js.Num(ts.Get((string)good!)) * Js.Num(((JsObject)goods[(string)good!]!)["p"]);
        double m = 0;
        foreach (var q in OwnedPops(state)) m += Js.Num(q.Get("cash"));
        foreach (var c in AliveNations(state)) m += Js.Max(0, Js.Or0(c["inv"]));
        if (r <= 0) return;    // also false for NaN, as in JS: a NaN r goes on below
        var ratio = m / r;
        if (warm || !Js.Truthy(g["m0"]))
        {
            g["m0"] = ratio;
            return;
        }
        var m0 = Js.Num(g["m0"]);
        if (ratio < m0 * .9)
        {
            var add = (m0 * .95 - ratio) * r * .12;
            double inc = 0;
            foreach (var q in OwnedPops(state)) inc += Js.Max(0, Js.Or0(q["inc"]));
            if (inc > 0)
                foreach (var q in OwnedPops(state)) q["cash"] = Js.Num(q.Get("cash")) + add * Js.Max(0, Js.Or0(q["inc"])) / inc;
            g["minted"] = Js.Or0(g["minted"]) + add;
        }
        else if (ratio > m0 * 1.15)
        {
            var cut = (ratio - m0 * 1.1) * r * .04;
            double mc = 0;
            foreach (var q in OwnedPops(state)) mc += Js.Max(0, Js.Num(q.Get("cash")));
            double mi = 0;
            foreach (var c in AliveNations(state)) mi += Js.Max(0, Js.Or0(c["inv"]));
            var tot = mc + mi;
            var f = tot > 0 ? Js.Min(.3, cut / tot) : 0;
            if (f > 0)
            {
                foreach (var q in OwnedPops(state))
                    if (Js.Num(q.Get("cash")) > 0) q["cash"] = Js.Num(q["cash"]) * (1 - f);
                foreach (var c in AliveNations(state))
                    if (Js.Num(c.Get("inv")) > 0) c["inv"] = Js.Num(c["inv"]) * (1 - f);
                g["minted"] = Js.Or0(g["minted"]) - f * tot;
            }
        }
    }

    /// <summary>histYear(): once a year, the player's and the twelve leading nations' population, income, factories, rank; price index.</summary>
    public static void HistYear(State state)
    {
        var g = state.G;
        if (!Js.Truthy(g["hist"])) g["hist"] = new JsObject { ["y"] = new List<object?>(), ["n"] = new JsObject(), ["pr"] = new JsObject() };
        var h = (JsObject)g["hist"]!;
        var years = (List<object?>)h["y"]!;
        double y = Helpers.YearOf((int)Js.Num(g["t"]));
        if (years.Count > 0 && Js.StrictEquals(years[^1], y)) return;
        double i = years.Count;
        years.Add(y);
        var lv = new JsObject();
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p["o"]) || ((List<object?>)p["factories"]!).Count == 0) continue;
            double l = 0;
            foreach (var f in (List<object?>)p["factories"]!) l += Js.Num(((JsObject)f!).Get("lv"));
            var o = (string)p["o"]!;
            lv[o] = Js.Or0(lv[o]) + l;
        }
        var rank = g["rank"] as List<object?>;
        var hn = (JsObject)h["n"]!;
        foreach (var (tag, value) in state.Nations)
        {
            var c = (JsObject)value!;
            if (!Js.Truthy(c["alive"])) continue;
            var rk = rank != null ? rank.IndexOf(tag) : -1;
            if (!Js.StrictEquals(tag, g["player"]) && !(rk >= 0 && rk < 12)) continue;
            if (!Js.Truthy(hn[tag]))
                hn[tag] = new JsObject { ["i"] = i, ["pop"] = new List<object?>(), ["inc"] = new List<object?>(), ["fac"] = new List<object?>(), ["rank"] = new List<object?>() };
            var e = (JsObject)hn[tag]!;
            var pop = (List<object?>)e["pop"]!;
            var inc = (List<object?>)e["inc"]!;
            var fac = (List<object?>)e["fac"]!;
            var rnk = (List<object?>)e["rank"]!;
            while (Js.Num(e["i"]) + pop.Count < i)
            {
                pop.Add(null);
                inc.Add(null);
                fac.Add(null);
                rnk.Add(null);
            }
            var stat = Stat(c);
            pop.Add(Helpers.Round(Js.Or0(stat["pop"])));
            inc.Add(Helpers.Round(Js.Or0(stat["gdp"]) * 12));
            fac.Add(Helpers.Round(Js.Or0(lv[tag]) * 10) / 10);
            rnk.Add((double)((rank != null ? rank.IndexOf(tag) : -1) + 1));
        }
        var goods = (JsObject)Tables.Get("GOODS");
        var prices = (JsObject)g["price"]!;
        var pr = (JsObject)h["pr"]!;
        foreach (var good in Tables.List("GK").Cast<string>())
        {
            if (!Js.Truthy(pr[good])) pr[good] = new List<object?>();
            var price = Js.Num(prices.Get(good));
            ((List<object?>)pr[good]!).Add(Helpers.Round(price / Js.Num(((JsObject)goods[good]!)["p"]) * 1000) / 1000);
        }
    }

    /// <summary>Every pop group of every owned province, in world order (for(const p of G.plist){if(!p.o)continue;for(const q of p.pops)...}).</summary>
    private static IEnumerable<JsObject> OwnedPops(State state)
    {
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p["o"])) continue;
            foreach (var q in (List<object?>)p["pops"]!) yield return (JsObject)q!;
        }
    }

    /// <summary>FIN2b (#1480, B369): a nation's saved bond rows decoded to Bond records in docs/specs/BONDS.md fields.</summary>
    public static List<Bond> BondsOf(JsObject country)
    {
        var bonds = new List<Bond>();
        if (country.Get("bonds") is not List<object?> rows) return bonds;
        foreach (var row in rows.OfType<JsObject>()) bonds.Add(BondFromRow(row));
        return bonds;
    }

    /// <summary>FIN2b (#1480): appends one Bond to the nation's saved bond list.</summary>
    public static void AddBond(JsObject country, Bond bond)
    {
        if (country.Get("bonds") is not List<object?> rows)
        {
            rows = new List<object?>();
            country["bonds"] = rows;
        }
        rows.Add(new JsObject
        {
            ["id"] = bond.Id, ["debtor"] = bond.Debtor, ["creditor"] = bond.Creditor,
            ["principal"] = bond.Principal, ["rateYear"] = bond.RateYear,
            ["issuedMonth"] = (double)bond.IssuedMonth, ["termMonths"] = (double)bond.TermMonths,
            ["maturityMonth"] = (double)bond.MaturityMonth, ["status"] = bond.Status,
            ["controlShare"] = bond.ControlShare,
        });
    }

    private static Bond BondFromRow(JsObject row) => new()
    {
        Id = Js.Str(row.Get("id")), Debtor = Js.Str(row.Get("debtor")), Creditor = Js.Str(row.Get("creditor")),
        Principal = Js.Num(row.Get("principal")), RateYear = Js.Num(row.Get("rateYear")),
        IssuedMonth = (int)Js.Num(row.Get("issuedMonth")), TermMonths = (int)Js.Num(row.Get("termMonths")),
        MaturityMonth = (int)Js.Num(row.Get("maturityMonth")), Status = Js.Str(row.Get("status")),
        ControlShare = Js.Num(row.Get("controlShare")),
    };

    /// <summary>P3: no debt, bonded or not, is charged more than 20% a year.</summary>
    private static double CappedRate(double rateYear) => Js.Min(MoneyRules.MaxDebtRate, rateYear);

    /// <summary>FIN2b (#1480): each active bond costs Principal x RateYear / 12 a month.</summary>
    public static double BondInterest(JsObject country)
    {
        double interest = 0;
        foreach (var bond in BondsOf(country))
            if (bond.Status == Bonds.ActiveStatus) interest += bond.Principal * CappedRate(bond.RateYear) / 12;
        return interest;
    }

    /// <summary>P3 (Choice 4): debt not covered by home bonds pays interest monthly, at the nation's rate, at most 20% a year.</summary>
    public static double DebtInterest(State state, JsObject country)
    {
        var debt = Js.Or0(country["debt"]) - MoneyRules.BondedDebt(country);
        return debt > 0 ? debt * CappedRate(InterestRate(state, country)) / 12 : 0;
    }

    /// <summary>FIN2b (#1480): turns each nation's existing debt into one home bond at new-game start.</summary>
    public static void SeedHomeBonds(State state)
    {
        var next = 1;
        foreach (var (_, value) in state.Nations)
            foreach (var bond in BondsOf((JsObject)value!))
                if (bond.Id.Length > 1 && int.TryParse(bond.Id.AsSpan(1), out var number) && number >= next)
                    next = number + 1;
        foreach (var (_, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (!(Js.Num(country.Get("debt")) > 0)) continue;
            AddBond(country, Bonds.FromDebt(state, country, "d" + next++));
        }
    }

    /// <summary>for(const t in G.c)if(G.c[t].alive): living nations in key order.</summary>
    private static IEnumerable<JsObject> AliveNations(State state)
    {
        foreach (var (_, value) in state.Nations)
            if (Js.Truthy(((JsObject)value!)["alive"])) yield return (JsObject)value!;
    }
}
