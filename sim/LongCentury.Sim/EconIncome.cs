#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// The incomes, spending and treasury part of econMonth (src/econ.js lines 126-213; GD9e part 3, #800). Port first: the JS
/// evaluation order, key creation and the order of rng draws are kept. Called by <see cref="EconCore.Month"/> after the
/// production, demand and market part (EconCore.Run), then moneyMonth and investMonth as the JS does.
/// </summary>
public static class EconIncome
{
    private static readonly string[] Ptk = { "ARI", "CAP", "CLE", "BUR", "OFF", "ART", "CLK", "CRA", "FAR", "LAB", "SOL", "SLA" };
    private static readonly string[] Tier = { "l", "e", "x" };
    private static readonly double[] KeepMonths = { 1, 3, 6 };
    private static readonly Dictionary<string, int> PtIndex =
        Ptk.Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i, StringComparer.Ordinal);

    private static double Num(object? v) => Js.Num(v);
    private static double Or0(object? v) => Js.Or0(v);
    private static JsObject Obj(JsObject o, string k) => (JsObject)o[k]!;
    private static double Clamp(double v, double a, double b) => Helpers.Clamp(v, a, b);

    /// <summary>Incomes of every province, rent and profit flows, household spending, freight receipts and the treasury.</summary>
    public static void Run(State state, bool warm, EconCore.Result core)
    {
        var g = state.G;
        var recipe = (JsObject)Tables.Get("RECIPE");
        var facWork = Calibration.FacWork;
        var facIn = Num(Tables.Get("FAC_IN"));
        var artisan = Tables.List("ARTISAN_GOODS").Select(x => (string)x!).ToList();

        foreach (var (_, cv) in state.Nations)
        {
            var c0 = (JsObject)cv!;
            if (!Js.Truthy(c0.Get("alive"))) continue;
            var st = Obj(c0, "stat");
            st["dividendsIn"] = 0.0;
            st["dividendsOut"] = 0.0;
            c0["_inc"] = new JsObject();
            c0["_gdp"] = 0.0;
            c0["_ari"] = 0.0;
            c0["_cap"] = 0.0; MoneyRules.ResetEarnings(c0);
        }

        // incomes: what each province produces, paid out to the classes
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o"))) continue;
            var c = (JsObject)state.Nations[Js.Str(p.Get("o"))]!;
            if (!Js.Truthy(c.Get("alive"))) continue;
            var n = Obj(p, "_n");
            var give = new double[Ptk.Length];
            double gdp = Num(c.Get("_gdp")), treasury = Num(c.Get("tr"));
            var pout = Obj(p, "_out"); var sold = Obj(c, "sold"); var price = Obj(g, "price");
            if (Js.Truthy(pout.Get("farm")))
            {
                var farm = Js.Str(p.Get("farm"));
                var v = Num(pout.Get("farm")) * Num(price.Get(farm)) * Num(sold.Get(farm))
                    + (Js.Truthy(pout.Get("grain")) ? Num(pout.Get("grain")) * Num(price.Get("grain")) * Num(sold.Get("grain")) : 0);
                var slv = Num(n.Get("SLA")) / (Num(n.Get("FAR")) + Num(n.Get("SLA")) + 1e-9);
                var rent = Num(n.Get("ARI")) > 0 ? .2 : 0;
                var sv = v * slv;
                var fv = v - sv;
                give[PtIndex["ARI"]] += fv * rent + sv * .85;
                give[PtIndex["SLA"]] += sv * .15;
                var fw = Num(n.Get("FAR")) + (Js.Truthy(p.Get("mine")) ? 0 : Num(n.Get("LAB")) * .6);
                var fr = fv * (1 - rent);
                if (fw > 0)
                {
                    give[PtIndex["FAR"]] += fr * Num(n.Get("FAR")) / fw;
                    give[PtIndex["LAB"]] += Js.Truthy(p.Get("mine")) ? 0 : fr * Num(n.Get("LAB")) * .6 / fw;
                }
                gdp += v;
            }
            if (Js.Truthy(pout.Get("mine")))
            {
                var mg = Js.Str(p.Get("mine"));
                var raw = Num(pout.Get("mine")) * Num(price.Get(mg));
                var mint = mg == "gold" ? raw * .5 : 0;
                var v = (raw - mint) * Num(sold.Get(mg)) + mint;
                treasury += mint * .4; MoneyRules.Minted(c, mint * .4);
                give[PtIndex["LAB"]] += v * .8 - mint * .4;
                c["_cap"] = Num(c.Get("_cap")) + v * .2;
                gdp += v;
            }

            var wC = 0.0; var wK = 0.0;
            foreach (var fo in (List<object?>)p["factories"]!)
            {
                var f = (JsObject)fo!;
                f["employerAccount"] = new JsObject { ["revenue"] = 0.0, ["inputs"] = 0.0, ["wages"] = 0.0, ["profit"] = 0.0 };
                if (Num(f.Get("lv")) <= 0) continue;
                if (!Js.Truthy(f.Get("_out")))
                {
                    f["_out"] = 0.0;
                    continue;
                }
                var fg = Js.Str(f.Get("g"));
                var r = (JsObject)recipe[fg]!;
                var rev = Num(f.Get("_out")) * SellPrice(state, c, fg) * Num(sold.Get(fg));
                var cost = 0.0;
                foreach (var (x, _) in (JsObject)r["I"]!)
                    cost += Num(((JsObject)r["I"]!).Get(x)) * Num(f.Get("lv")) * Num(f.Get("_e")) * (Js.Truthy(f.Get("_im")) ? Num(f.Get("_im")) : 1)
                        * Num(Obj(c, "bp").Get(x)) * (Js.Truthy(Obj(c, "fill").Get(x)) ? Num(Obj(c, "fill").Get(x)) : 1);
                var va = rev - cost;
                var reforms = Obj(c, "reforms");
                var tc00 = Num(((List<object?>)((List<object?>)c["tc"]!)[0]!)[0]);
                var minW = Or0(reforms.Get("wage")) * .1 * tc00 * Num(f.Get("lv")) * facWork * .9 * Num(f.Get("_e"));
                var wages = Math.Max(va * .7, minW);
                var prof = va - wages;
                f["employerAccount"] = new JsObject { ["revenue"] = rev, ["inputs"] = cost, ["wages"] = wages, ["profit"] = prof };
                f["_pr"] = prof;
                f["cash"] = Num(f.Get("cash")) + prof * .3;
                var fcap = facIn * Num(f.Get("lv")) * 2;
                if (Num(f.Get("cash")) > fcap)
                {
                    var x = Num(f.Get("cash")) - fcap;
                    f["cash"] = fcap;
                    if (Js.StrictEquals(f.Get("own"), "state")) { treasury += x; MoneyRules.FactoryMoney(c, x); }
                    else CapTo(state, f, c, x);
                }
                f["loss"] = prof < 0 ? Num(f.Get("loss")) + 1 : Math.Max(0, Num(f.Get("loss")) - 1);
                wC += wages * .78;
                wK += wages * .22;
                var isState = Js.StrictEquals(f.Get("own"), "state");
                if (prof > 0)
                {
                    if (isState) { treasury += prof * .7; MoneyRules.FactoryMoney(c, prof * .7); }
                    else CapTo(state, f, c, prof * .7);
                }
                else if (isState || Js.Truthy(f.Get("sub"))) { treasury += prof; MoneyRules.FactoryMoney(c, prof); }
                gdp += va;
                if (Num(f.Get("loss")) >= 8 && Num(f.Get("cash")) < 0 && !(isState || Js.Truthy(f.Get("sub"))))
                {
                    f["lv"] = Math.Max(0, Num(f.Get("lv")) - .5);
                    f["loss"] = 4.0;
                    f["cash"] = facIn * .5;
                }
                f["low"] = Num(f.Get("_e")) < .4 ? Or0(f.Get("low")) + 1 : 0.0;
                if (Num(f.Get("low")) >= 24)
                {
                    f["lv"] = Math.Max(0, Num(f.Get("lv")) - .5);
                    f["low"] = 12.0;
                }
                if (Num(f.Get("lv")) <= 0) f["_out"] = 0.0;
            }
            give[PtIndex["CRA"]] += wC;
            give[PtIndex["CLK"]] += wK;

            if (Num(n.Get("ART")) > 0 && p.Get("_art") is JsObject art)
            {
                var va = 0.0;
                var W = Js.Truthy(p.Get("artW")) ? Obj(p, "artW") : Obj(g, "artW");
                var mgd = new JsObject();
                foreach (var (ag, ov) in art)
                {
                    var r = (JsObject)recipe[ag]!;
                    var k = Num(ov) / Num(r.Get("O"));
                    var cost = 0.0;
                    foreach (var (x, _) in (JsObject)r["I"]!)
                        cost += Num(((JsObject)r["I"]!).Get(x)) * k * 1.1 * Num(Obj(c, "bp").Get(x)) * (Js.Truthy(Obj(c, "fill").Get(x)) ? Num(Obj(c, "fill").Get(x)) : 1);
                    var v = Num(ov) * Num(price.Get(ag)) * Num(sold.Get(ag)) - cost;
                    va += v;
                    mgd[ag] = cost > 0 ? v / cost : 0.0;
                }
                give[PtIndex["ART"]] += Math.Max(0, va);
                gdp += Math.Max(0, va);
                if (!warm && Num(g.Get("t")) % 3 == (double)(p["id"] as string ?? "\0")[0] % 3)
                {
                    var nw = new JsObject();
                    double tw = 0;
                    foreach (var ag in artisan)
                    {
                        if (!Investment.GoodOk(c, ag)) { nw[ag] = 0.0; continue; }
                        var w = Or0(W.Get(ag)) == 0 ? .02 : Num(W.Get(ag));
                        w = w * JsMath.Exp(Clamp(Or0(mgd.Get(ag)) * 1.5, -.6, .6));
                        nw[ag] = Math.Max(.02, w);
                        tw += Num(nw.Get(ag));
                    }
                    foreach (var (ag, _) in nw) nw[ag] = Helpers.Round(Num(nw.Get(ag)) / tw * 1000) / 1000;
                    p["artW"] = nw;
                }
            }
            c["_ari"] = Num(c.Get("_ari")) + give[PtIndex["ARI"]]; c["_gdp"] = gdp; c["tr"] = treasury; give[PtIndex["ARI"]] = 0.0;
            foreach (var qo in (List<object?>)p["pops"]!)
            {
                var q = (JsObject)qo!;
                var type = Js.Str(q.Get("t"));
                var tot = Num(n.Get(type));
                q["_gross"] = tot > 0 && Js.Truthy(give[PtIndex[type]]) ? give[PtIndex[type]] * Num(q.Get("n")) / tot : 0.0;
            }
        }

        Rents(state, core);
        Spend(state, core);
        FreightReceipts(state, core);
        Treasury(state, warm, core);
    }

    /// <summary>sp(g) in econ.js: the price a factory's good fetches, with the tariff on imports held in the home market.</summary>
    private static double SellPrice(State state, JsObject c, string good)
    {
        var price = Num(Obj(state.G, "price").Get(good));
        var impShare = Js.Truthy(c.Get("impSh")) ? Or0(Obj(c, "impSh").Get(good)) : 0;
        var home = Obj(c, "home");
        var homeF = home.Get(good) is null || home.Get(good) is JsUndefined ? 1 : Num(home.Get(good));
        return price * (1 + Num(c.Get("tariff")) * impShare * homeF);
    }

    /// <summary>capTo(f,x) in econ.js: a factory's surplus goes to its foreign owner (75% remitted) unless at war.</summary>
    private static void CapTo(State state, JsObject f, JsObject c, double x)
    {
        var fo = f.Get("fo");
        var o = Js.Truthy(fo) && state.Nations.Get(Js.Str(fo)) is JsObject oc ? oc : null;
        if (o != null && Js.Truthy(o.Get("alive")) && !Investment.AtWarWith(c, o))
        {
            var remittance = x * .75;
            o["_cap"] = Num(o.Get("_cap")) + remittance;
            c["_cap"] = Num(c.Get("_cap")) + (x - remittance);
            var oStat = Obj(o, "stat");
            oStat["dividendsIn"] = Num(oStat.Get("dividendsIn")) + remittance;
            var cStat = Obj(c, "stat");
            cStat["dividendsOut"] = Num(cStat.Get("dividendsOut")) + remittance;
        }
        else c["_cap"] = Num(c.Get("_cap")) + x;
    }

    /// <summary>Rents, profits and wages paid to each nation's classes, and state pay (econ.js lines 162-186).</summary>
    private static void Rents(State state, EconCore.Result core)
    {
        var ptypes = (JsObject)Tables.Get("PTYPES");
        var sClass = Ptk.Select(t => (int)Num(Obj(ptypes, t).Get("s"))).ToArray();
        foreach (var (tag, cv) in state.Nations)
        {
            var c = (JsObject)cv!;
            if (!Js.Truthy(c.Get("alive"))) continue;
            var counts = new double[Ptk.Length];
            foreach (var p in core.Provinces(tag))
                foreach (var qo in (List<object?>)p["pops"]!)
                    counts[PtIndex[Js.Str(((JsObject)qo!).Get("t"))]] += Num(((JsObject)qo!).Get("n"));
            var nCount = new JsObject();
            double pop = 0;
            for (var i = 0; i < Ptk.Length; i++) { nCount[Ptk[i]] = counts[i]; pop += counts[i]; }
            var tc = (List<object?>)c["tc"]!; var tc0 = (List<object?>)tc[0]!; var tc1 = (List<object?>)tc[1]!;
            var midCost = Num(tc1[0]) + Num(tc1[1]); var poorCost = Num(tc0[0]) + Num(tc0[1]);
            var sp = MoneyRules.Spending(state, c); var payRate = new double[Ptk.Length];
            payRate[PtIndex["CLE"]] = Num(sp.Get("edu")) * midCost * 1.1;
            payRate[PtIndex["BUR"]] = Num(sp.Get("adm")) * midCost * 1.2;
            payRate[PtIndex["OFF"]] = Num(sp.Get("mil")) * midCost * 1.5;
            payRate[PtIndex["SOL"]] = Num(sp.Get("mil")) * poorCost * 1.1;
            var capInc = Num(c.Get("_cap"));
            var ariInc = Num(c.Get("_ari"));
            var stat = Obj(c, "stat");
            stat["N"] = nCount;
            stat["pop"] = pop;
            var lastInc = Math.Max(1, Or0(stat.Get("inc")));
            var works = MoneyRules.Works(state, c, lastInc);
            var poorN = counts[PtIndex["FAR"]] + counts[PtIndex["LAB"]] + counts[PtIndex["CRA"]];
            c["_works"] = works;
            var ur = Obj(c, "reforms");
            var soc = Num(sp.Get("soc")) * (Or0(ur.Get("unemp")) + Or0(ur.Get("pension")) + Or0(ur.Get("health"))) / 12;
            double govPay = 0;
            var lr = c.Get("landRevenue");
            var landAdm = lr is JsObject lrObj && Js.Truthy(lrObj.Get("enacted"))
                ? Num(LandRevenue.Vote(state, c, lrObj.Get("amended")).Get("administration")) : 0;
            var taxArr = (List<object?>)c["tax"]!;
            var eff = Obj(c, "eff");
            foreach (var p in core.Provinces(tag))
                foreach (var qo in (List<object?>)p["pops"]!)
                {
                    var q = (JsObject)qo!;
                    var t = Js.Str(q.Get("t"));
                    var ti = PtIndex[t];
                    var qn = Num(q.Get("n"));
                    var gv = Or0(q.Get("_gross"));
                    if (ti == PtIndex["ARI"]) gv += counts[PtIndex["ARI"]] > 0 ? ariInc * qn / counts[PtIndex["ARI"]] : 0;
                    if (ti == PtIndex["CAP"]) gv += counts[PtIndex["CAP"]] > 0 ? capInc * qn / counts[PtIndex["CAP"]] : 0;
                    var rate = payRate[ti];
                    if (rate != 0 && !double.IsNaN(rate))
                    {
                        var w = rate * qn;
                        gv += w;
                        govPay += w;
                    }
                    var s = sClass[ti];
                    if (s == 0 && soc > 0)
                    {
                        var w = soc * Num(tc0[0]) * qn * ((ti == PtIndex["CRA"] ? Num(p.Get("_craUn")) : 0) * 2 + .3);
                        gv += w;
                        govPay += w;
                    }
                    if (works > 0 && (ti == PtIndex["FAR"] || ti == PtIndex["LAB"] || ti == PtIndex["CRA"]) && poorN > 0)
                    {
                        var w = works * qn / poorN;
                        gv += w;
                        govPay += w;
                    }
                    var tax = t == "SLA" ? 0 : gv * Helpers.Clamp(Num(taxArr[s]) + LandRevenue.Rate(c, p, q, landAdm), 0, 1) * Num(eff.Get("tax"));
                    q["inc"] = gv;
                    q["_tax"] = tax;
                    q["cash"] = Math.Max(0, Num(q.Get("cash"))) + gv - tax;
                }
            if (counts[PtIndex["CAP"]] <= 0) c["tr"] = Num(c.Get("tr")) + capInc * .5;
            if (counts[PtIndex["ARI"]] <= 0) c["tr"] = Num(c.Get("tr")) + ariInc * .5;
            c["_govPay"] = govPay;
        }
    }

    /// <summary>People buy what the market could give them, with last month's money (econ.js lines 188-212).
    /// Per-province and per-good values are read once per call (they do not change during the pass); the sums use the same expressions in the same order.</summary>
    private static void Spend(State state, EconCore.Result core)
    {
        var g = state.G;
        var ptypes = (JsObject)Tables.Get("PTYPES");
        var needs = (List<object?>)Tables.Get("NEEDS");
        var t = Num(g.Get("t"));
        var goodIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        var goodNames = new List<string>();
        var tierGoods = new (int Gi, double Amt)[needs.Count][][];
        (int Gi, double Amt)[][] TierGoods(int s)
        {
            if (tierGoods[s] != null) return tierGoods[s];
            var tiers = new (int Gi, double Amt)[3][];
            for (var i = 0; i < 3; i++)
            {
                var nd = (JsObject)((JsObject)needs[s]!)[Tier[i]]!;
                var list = new List<(int Gi, double Amt)>();
                foreach (var (gg, _) in nd)
                {
                    if (!goodIndex.TryGetValue(gg, out var gi)) { gi = goodNames.Count; goodIndex[gg] = gi; goodNames.Add(gg); }
                    list.Add((gi, Num(nd.Get(gg))));
                }
                tiers[i] = list.ToArray();
            }
            return tierGoods[s] = tiers;
        }
        for (var s = 0; s < needs.Count; s++) if (needs[s] is not null) TierGoods(s);
        var popClass = ptypes.ToDictionary(kv => kv.Key, kv => (int)Num(((JsObject)kv.Value!).Get("s")));
        var nationGoods = new Dictionary<string, (double[] Base, double[] Fill, bool[] Ok)>(StringComparer.Ordinal); var orders = new List<(JsObject Row, double Quantity, double Base, double Freight)>();
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o"))) continue;
            var oTag = Js.Str(p.Get("o"));
            var c = (JsObject)state.Nations[oTag]!;
            if (!Js.Truthy(c.Get("alive"))) continue;
            var pdm = core.PilotDemand.Get(Js.Str(p.Get("id"))); var pilotHere = Js.Truthy(pdm);
            var pops = (List<object?>)p["pops"]!;
            if (pops.Count == 0) continue;
            if (!nationGoods.TryGetValue(oTag, out var ng))
            {
                var bp = Obj(c, "bp");
                var cf = Obj(c, "fill");
                var baseArr = new double[goodNames.Count]; var fillArr = new double[goodNames.Count]; var okArr = new bool[goodNames.Count];
                for (var gi = 0; gi < goodNames.Count; gi++)
                {
                    var gg = goodNames[gi];
                    baseArr[gi] = Num(bp.Get(gg));
                    var fillValue = cf.Get(gg);
                    fillArr[gi] = fillValue is null or JsUndefined ? 1 : Num(fillValue);
                    okArr[gi] = Investment.GoodOk(c, gg);
                }
                ng = (baseArr, fillArr, okArr);
                nationGoods.Add(oTag, ng);
            }
            var goods = PilotGoodsValues(p, pilotHere, t, ng.Base, ng.Fill, ng.Ok);
            foreach (var qo in pops)
            {
                var q = (JsObject)qo!;
                var s = popClass[Js.Str(q.Get("t"))];
                var qn = Num(q.Get("n")); var qinc = Num(q.Get("inc")); var cash = Num(q.Get("cash"));
                double spent = 0;
                var got = new double[3];
                var qa = q.Get("_a") as List<object?>;
                var tiers = TierGoods(s);
                for (var i = 0; i < 3; i++)
                {
                    var a = qa != null && i < qa.Count ? Or0(qa[i]) : 0;
                    if (a <= 0) break;
                    orders.Clear();
                    double full = 0, filled = 0, bill = 0;
                    foreach (var (gi, amt) in tiers[i])
                    {
                        var v = goods[gi];
                        if (!v.Ok) continue;
                        var basePrice = v.BasePrice;
                        var fill = v.Fill;
                        var quantity = amt * qn * a * fill;
                        full += amt * basePrice;
                        filled += amt * basePrice * fill;
                        bill += quantity * (basePrice + v.Freight);
                        if (v.Row != null) orders.Add((v.Row, quantity, basePrice, v.Freight));
                    }
                    var affordable = pilotHere && bill > 0 ? Math.Min(1, Math.Max(0, cash - spent) / bill) : 1;
                    got[i] = Math.Min(1, a) * (full > 0 ? filled / full : 1) * affordable;
                    spent += bill * affordable;
                    foreach (var o in orders)
                    {
                        var qq = o.Quantity * affordable;
                        o.Row["purchased"] = Num(o.Row.Get("purchased")) + qq;
                        o.Row["basePaid"] = Num(o.Row.Get("basePaid")) + qq * o.Base;
                        o.Row["freightPaid"] = Num(o.Row.Get("freightPaid")) + qq * o.Freight;
                    }
                }
                if (pilotHere) q["_spent"] = spent;
                cash = Math.Max(0, cash - spent);
                q["cash"] = cash;
                var keep = KeepMonths[s];
                if (cash > qinc * keep + 1)
                {
                    var x = cash - qinc * keep;
                    c["capPool"] = Num(c.Get("capPool")) + x;
                    q["cash"] = qinc * keep;
                }
                q["ld"] = Num(q.Get("ld")) * .6 + got[0] * .4;
                q["ed"] = Num(q.Get("ed")) * .6 + got[1] * .4;
                q["xd"] = Num(q.Get("xd")) * .6 + got[2] * .4;
            }
        }

        // The per-good values of one province's market: constant for the whole pass over its people.
        GoodValues[] PilotGoodsValues(JsObject p, bool pilotHere, double t,
            double[] baseArr, double[] fillArr, bool[] okArr)
        {
            var values = new GoodValues[goodNames.Count];
            var lm = pilotHere ? p.Get("localMarket") as JsObject : null;
            for (var gi = 0; gi < goodNames.Count; gi++)
            {
                var basePrice = baseArr[gi];
                var market = lm?.Get(goodNames[gi]) as JsObject;
                var row = market != null && Js.StrictEquals(market.Get("month"), t) ? market : null;
                double fill;
                var rowFill = row?.Get("fill");
                if (rowFill is not null and not JsUndefined) fill = Num(rowFill);
                else fill = fillArr[gi];
                var remote = row != null && Js.Truthy(row.Get("received")) ? Num(row.Get("delivered")) / Num(row.Get("received")) : 0;
                var freight = basePrice * Or0(row?.Get("freight")) * remote;
                values[gi] = new GoodValues(okArr[gi], basePrice, fill, freight, row);
            }
            return values;
        }
    }

    private readonly record struct GoodValues(bool Ok, double BasePrice, double Fill, double Freight, JsObject? Row);

    private static void FreightReceipts(State state, EconCore.Result core)
    {
        foreach (var p in core.Pilot)
        {
            double receipts = 0;
            if (p.Get("localMarket") is JsObject lm)
                foreach (var (_, rv) in lm) receipts += Or0(((JsObject)rv!).Get("freightPaid"));
            var carriers = ((List<object?>)p["pops"]!).Select(x => (JsObject)x!).Where(q => Js.StrictEquals(q.Get("t"), "LAB")).ToList();
            double workers = 0;
            foreach (var q in carriers) workers += Num(q.Get("n"));
            if (workers > 0)
                foreach (var q in carriers) q["cash"] = Num(q.Get("cash")) + receipts * Num(q.Get("n")) / workers;
            else
            {
                var owner = (JsObject)state.Nations[Js.Str(p.Get("o"))]!;
                owner["tr"] = Num(owner.Get("tr")) + receipts;
            }
        }
    }

    /// <summary>gwx.key || 0 (the Great War bonus of a nation, when it has one).</summary>
    private static double Gwx(JsObject c, string key) => Js.Truthy(c.Get("gwx")) ? Or0(Obj(c, "gwx").Get(key)) : 0;

    /// <summary>The treasury: taxes and tariffs in, government, construction and interest out, credit and defaults (econ.js 221-250).</summary>
    private static void Treasury(State state, bool warm, EconCore.Result core)
    {
        var g = state.G;
        var ptypes = (JsObject)Tables.Get("PTYPES");
        var t = Num(g.Get("t"));
        // The COMPANY_DISTRICTS rows name the provinces whose original owner runs the Company budget.
        var companyOwners = ((List<object?>)Tables.Get("COMPANY_DISTRICTS"))
            .Select(id => Helpers.P(state, Js.Str(id))?.Get("o")).OfType<string>().ToHashSet(StringComparer.Ordinal);
        foreach (var (tag, cv) in state.Nations)
        {
            var c = (JsObject)cv!;
            if (!Js.Truthy(c.Get("alive"))) continue;
            var provinces = core.Provinces(tag);
            double taxes = 0;
            foreach (var p in provinces)
                foreach (var qo in (List<object?>)p["pops"]!) taxes += Or0(((JsObject)qo!).Get("_tax"));
            double govCost = 0;
            var bd = new JsObject();
            foreach (var p in provinces)
                foreach (var bo in (List<object?>)p["build"]!)
                {
                    var b = (JsObject)bo!;
                    if (!Js.Truthy(b.Get("left")) || MoneyRules.Paused(state, c, b)) continue;
                    foreach (var (x, _) in (JsObject)b["left"]!)
                    {
                        var q = Math.Min(Num(((JsObject)b["left"]!).Get(x)), Projects.MonthlyOrder(b, x));
                        bd[x] = Or0(bd.Get(x)) + q;
                    }
                }
            var gov = Obj(core.Gov, tag);
            var bp = Obj(c, "bp");
            var fill = Obj(c, "fill");
            foreach (var (gg, _) in gov)
            {
                var v = Num(gov.Get(gg)) * Num(bp.Get(gg)) * Or0(fill.Get(gg));
                var bv = Or0(bd.Get(gg)) * Num(bp.Get(gg)) * Or0(fill.Get(gg));
                govCost += v - bv;
            }
            var er = c.Get("exportRelief");
            var relief = 0.0;
            if (er is JsObject erO && Num(erO.Get("until")) > t)
                relief = Math.Min(Math.Max(0, Num(c.Get("tr"))), taxes * (.01 + .04 * Num(erO.Get("exposure"))));
            if (relief > 0)
            {
                var households = provinces.SelectMany(p => ((List<object?>)p["pops"]!).Select(x => (JsObject)x!))
                    .Where(q => Num(Obj(ptypes, Js.Str(q.Get("t"))).Get("s")) == 0).ToList();
                double people = 0;
                foreach (var q in households) people += Num(q.Get("n"));
                if (people > 0)
                    foreach (var q in households) q["cash"] = Num(q.Get("cash")) + relief * Num(q.Get("n")) / people;
            }
            var interest = MoneyRules.Interest(state, c);
            var stat = Obj(c, "stat");
            var companyBudget = !warm && companyOwners.Contains(tag) ? LandRevenue.CompanyBudget(state, c) : 0;
            var inc = taxes + Num(stat.Get("tariffs")) - companyBudget;
            var bx = c.Get("_bx") as JsObject;
            var exp = relief + Num(c.Get("_govPay")) + govCost + interest + (bx != null ? Num(bx.Get("up")) : 0);
            var (earned, lost) = MoneyRules.Earnings(c, stat); // already in tr, so counted in inc and exp but not added twice
            inc += earned; exp += lost; c["tr"] = Num(c.Get("tr")) + (inc - exp) - (earned - lost);
            c["inv"] = Or0(c.Get("inv")) + Num(c.Get("capPool")) * Money.CreditInvestmentFactor(state, c);
            c["_cpAvg"] = (Js.Truthy(c.Get("_cpAvg")) ? Num(c.Get("_cpAvg")) : Num(c.Get("capPool"))) * .9 + Num(c.Get("capPool")) * .1;
            var res = 25000 * (1 + 3 * ((bx != null ? Num(bx.Get("inv")) : 0) + Gwx(c, "inv")));
            if (Num(c.Get("inv")) > res)
            {
                var back = (Num(c.Get("inv")) - res) * .5;
                c["inv"] = Num(c.Get("inv")) - back;
                double rich = 0;
                foreach (var p in provinces)
                    foreach (var qo in (List<object?>)p["pops"]!)
                    {
                        var q = (JsObject)qo!;
                        if (Num(Obj(ptypes, Js.Str(q.Get("t"))).Get("s")) > 0) rich += Num(q.Get("n"));
                    }
                if (rich > 0)
                    foreach (var p in provinces)
                        foreach (var qo in (List<object?>)p["pops"]!)
                        {
                            var q = (JsObject)qo!;
                            if (Num(Obj(ptypes, Js.Str(q.Get("t"))).Get("s")) > 0) q["cash"] = Num(q.Get("cash")) + back * Num(q.Get("n")) / rich;
                        }
            }
            var openingDebt = Num(c.Get("debt"));
            if (Num(c.Get("tr")) < 0)
            {
                var lim = Math.Max(500, inc * Money.CreditMonths);
                if (t >= Or0(c.Get("noBorrow")) && Num(c.Get("debt")) < lim)
                {
                    var b = Math.Min(lim - Num(c.Get("debt")), -Num(c.Get("tr")) + inc);
                    c["debt"] = Num(c.Get("debt")) + b;
                    c["tr"] = Num(c.Get("tr")) + b;
                }
                if (Num(c.Get("tr")) < 0)
                {
                    c["insol"] = Or0(c.Get("insol")) + 1;
                    if (Num(c.Get("insol")) >= 6 && !warm) Money.DefaultDebt(state, c, false);
                }
                else c["insol"] = 0.0;
            }
            else
            {
                c["insol"] = 0.0;
                if (Num(c.Get("debt")) > 0 && Num(c.Get("tr")) > inc * (Js.Truthy(c.Get("ai")) ? 3 : 6))
                {
                    var r = Math.Min(Num(c.Get("debt")), Num(c.Get("tr")) - inc * (Js.Truthy(c.Get("ai")) ? 3 : 6));
                    c["debt"] = Num(c.Get("debt")) - r;
                    c["tr"] = Num(c.Get("tr")) - r;
                }
            }
            stat["taxes"] = taxes;
            stat["inc"] = inc;
            stat["exp"] = exp;
            stat["gov"] = govCost;
            stat["pay"] = c.Get("_govPay");
            stat["interest"] = interest;
            stat["debtChange"] = Num(c.Get("debt")) - openingDebt;
            stat["net"] = inc - exp;
            stat["gdp"] = c.Get("_gdp");
            var admRatio = Num(Obj(stat, "N").Get("BUR")) / Math.Max(1, Num(stat.Get("pop"))) / .01;
            var sp = MoneyRules.Spending(state, c);
            var eff = Obj(c, "eff");
            var civ = Js.Truthy(c.Get("civ")) ? .45 : .25;
            eff["tax"] = Helpers.Clamp(civ + Techs.TechFx(c, "tax") + Gwx(c, "tax") + .5 * (bx != null ? Num(bx.Get("admin")) : 0)
                + .15 * Math.Min(1.3, admRatio * Num(sp.Get("adm"))), .15, 1);
            eff["admin"] = Helpers.Clamp(.4 + Techs.TechFx(c, "admin") + Gwx(c, "admin") + (bx != null ? Num(bx.Get("admin")) : 0)
                + .4 * Math.Min(1.2, admRatio * Num(sp.Get("adm"))), .2, 1.2);
        }
    }
}
