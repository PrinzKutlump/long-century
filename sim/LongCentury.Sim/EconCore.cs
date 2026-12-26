#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// The production, demand, market and price core of econMonth (src/econ.js lines 34-119, and the local-household and
/// freight steps that follow, lines 120-125; GD9e part 2, #799). Port first: JS evaluation order and key creation kept.
/// Part 3 (incomes, spending and the treasury, lines 126-213) is <see cref="Economy"/> GD9E3 (#800), not here.
/// The cache fields the JS writes on provinces, factories and nations (_n, _out, _staff, _e, _im, landUse, sw, ...) are
/// written too, because the parity dump compares them.
/// </summary>
public static class EconCore
{
    public const double SphCall = 1;

    private static readonly string[] PilotGoods = { "grain", "timber", "fabric", "clothes", "livestock" };
    private static readonly string[] Tier = { "l", "e", "x" };
    private static readonly string[] IndustryPriority = { "machinery", "iron", "coal", "steel", "timber" };
    private static readonly string[] FoodPriority = { "grain", "livestock", "fish", "fruit", "fabric" };

    private static double Num(object? v) => Js.Num(v);
    private static double Or0(object? v) => Js.Or0(v);
    private static double Nullish(object? v, double d) => v is null or JsUndefined ? d : Js.Num(v);
    private static JsObject Obj(JsObject o, string k) => (JsObject)o[k]!;

    static EconCore()
    {
        Steps.Ported["econMonth"] = (state, args) => Month(state, Js.Truthy(args.Count > 0 ? args[0] : null));
    }

    /// <summary>Makes sure the static constructor has registered this file's steps.</summary>
    public static void Register() { }

    /// <summary>importOrderShare(country, good): the share of unmet demand a nation orders, by its import policy.</summary>
    private static double ImportOrderShare(JsObject country, string good)
    {
        var policy = country.Get("importPolicy");
        var p = Js.Truthy(policy) ? Js.Str(policy) : "balanced";
        if (p == "balanced") return 1;
        var priority = p == "industry" ? IndustryPriority : FoodPriority;
        var centres = Math.Max(0, Js.Or0(country.Get("_bx") is JsObject bx ? bx.Get("cust") : null));
        return Array.IndexOf(priority, good) >= 0 ? 1 : Math.Min(1, .35 + centres);
    }

    /// <summary>One month of production, demand, market clearing and prices (econMonth, part 2).</summary>
    /// <summary>What part 2 hands to the income, money and investment steps.</summary>
    public sealed record Result(List<JsObject> Pilot, JsObject PilotDemand, JsObject Gov, JsObject TS, Func<string, List<JsObject>> Provinces);

    /// <summary>One econMonth call, in the JS order: production and market, incomes, moneyMonth, then investMonth.</summary>
    public static Result Month(State state, bool warm)
    {
        if (!warm) MoneyRules.DefaultInsolvent(state);
        var core = Run(state, warm);
        EconIncome.Run(state, warm, core);
        Money.MoneyMonth(state, core.TS, warm);
        if (!warm) Investment.InvestMonth(state);
        return core;
    }

    public static Result Run(State state, bool warm)
    {
        var g = state.G;
        var goods = Tables.List("GK").Select(x => (string)x!).ToList();
        var goodsDef = (JsObject)Tables.Get("GOODS");
        var recipe = (JsObject)Tables.Get("RECIPE");
        var rgoOut = (JsObject)Tables.Get("RGO_OUT");
        var terrain = (JsObject)Tables.Get("TERRAIN");
        var needs = (List<object?>)Tables.Get("NEEDS");
        var ptypes = (JsObject)Tables.Get("PTYPES");
        var railK = Num(Tables.Get("RAILK"));
        var facWork = Calibration.FacWork;
        var tab = Tables.List("ARTISAN_GOODS");
        var territories = new Dictionary<string, List<JsObject>>(StringComparer.Ordinal);
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o"))) continue;
            var key = Js.Str(p.Get("o"));
            if (!territories.ContainsKey(key)) territories[key] = new List<JsObject>();
            territories[key].Add(p);
        }
        List<JsObject> Provinces(string tag) => territories.TryGetValue(tag, out var l) ? l : new List<JsObject>();

        var yr = Helpers.YearOf(state.T);
        Bonuses.BxAgg(state);
        var S = new JsObject();
        var D = new JsObject();
        var GOV = new JsObject();
        var yearsSince = yr - 1836;
        foreach (var (tag, cv) in state.Nations)
        {
            var c = (JsObject)cv!;
            if (!Js.Truthy(c.Get("alive"))) continue;
            var s = new JsObject(); var d = new JsObject(); var gov = new JsObject();
            foreach (var gg in goods) { s[gg] = 0.0; d[gg] = 0.0; gov[gg] = 0.0; }
            S[tag] = s; D[tag] = d; GOV[tag] = gov;
            var bp = new JsObject();
            c["bp"] = bp;
            foreach (var gg in goods) bp[gg] = Economy.BuyPrice(state, c, gg);
            var tc = new List<object?>();
            for (var sType = 0; sType < 3; sType++)
            {
                var row = new List<object?>();
                foreach (var t in Tier) row.Add(Economy.TierCost(c, sType, t, bp));
                tc.Add(row);
            }
            c["tc"] = tc;
            var fx = new JsObject();
            fx["rgo"] = Techs.TechFx(c, "rgo") + (Js.Truthy(c.Get("civ")) ? .0025 * yearsSince : .0008 * yearsSince);
            fx["fac"] = Techs.TechFx(c, "fac");
            c["fx"] = fx;
            if (!Js.Truthy(c.Get("fill"))) c["fill"] = new JsObject();
            c["capPool"] = 0.0;
        }

        var PE = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var gg in goods) PE[gg] = Helpers.Clamp(JsMath.Pow(Num(g.Get("price") is JsObject pr ? pr.Get(gg) : null) / Num(goodsDef.Get(gg) is JsObject gd ? gd.Get("p") : null), 1), .45, 1.5);

        var participants = warm
            ? new List<string>()
            : state.Nations.Where(kv => Js.Truthy(((JsObject)kv.Value!).Get("alive"))).Select(kv => kv.Key).ToList();
        var pilot = participants.SelectMany(Provinces).ToList();
        var pilotSupply = new JsObject();
        var pilotDemand = new JsObject();
        foreach (var p in pilot)
        {
            var id = Js.Str(p.Get("id"));
            var ps = new JsObject(); var pd = new JsObject();
            foreach (var gg in PilotGoods) { ps[gg] = 0.0; pd[gg] = 0.0; }
            pilotSupply[id] = ps;
            pilotDemand[id] = pd;
        }

        // production
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o"))) continue;
            var oTag = Js.Str(p.Get("o"));
            var c = (JsObject)state.Nations[oTag]!;
            if (!Js.Truthy(c.Get("alive"))) continue;
            var s = Obj(S, oTag);
            var n = Investment.Counts(p);
            var rail = railK * Num(p.Get("rail"));
            var om = Economy.OccMult(p);
            var un = 1 - Num(p.Get("un")) / 200;
            p["_n"] = n;
            var id = Js.Str(p.Get("id"));
            var ps = pilotSupply.Get(id) as JsObject;
            JsObject? previous = null;
            if (ps != null)
            {
                previous = new JsObject();
                foreach (var gg in PilotGoods) previous[gg] = Num(s.Get(gg));
            }
            var farmW = Num(n.Get("FAR")) + Num(n.Get("SLA")) + (Js.Truthy(p.Get("mine")) ? 0 : Num(n.Get("LAB")) * .6);
            var mineW = Js.Truthy(p.Get("mine")) ? Num(n.Get("LAB")) : 0;
            var outp = new JsObject();
            p["_out"] = outp;
            {
                var capacity = Js.Truthy(p.Get("farm")) ? Math.Max(0, Num(p.Get("farmCap"))) : 0;
                var utilisation = Math.Min(capacity, farmW);
                var subsistence = farmW != 0 && !double.IsNaN(farmW) ? utilisation * Num(n.Get("FAR")) / farmW : 0;
                var landUse = new JsObject();
                landUse["capacity"] = capacity;
                landUse["subsistence"] = subsistence;
                landUse["commercial"] = utilisation - subsistence;
                landUse["fallow"] = capacity - utilisation;
                p["landUse"] = landUse;
            }
            var mq = Economy.MobLoss(c, p, farmW + (Js.Truthy(p.Get("mine")) ? Num(n.Get("LAB")) : 0));
            var cFx = (JsObject)c["fx"]!;
            var fxRgo = Num(cFx.Get("rgo"));
            if (Js.Truthy(p.Get("farm")) && farmW > 0)
            {
                var farm = Js.Str(p.Get("farm"));
                var q = Num(rgoOut.Get(farm)) * Economy.RgoK(state, farm) * Num(p.Get("farmCap"))
                    * Js.Pow(farmW / Num(p.Get("farmCap")), .7)
                    * Num(((JsObject)terrain[Js.Str(p.Get("t"))]!).Get("farm"))
                    * (1 + .12 * Or0(p.Get("irr")))
                    * (1 + fxRgo + rail) * om * un * mq * PE[farm];
                if (farm != "grain" && Js.Str(p.Get("t")) != "d" && !warm)
                {
                    var rel = (Num(g.Get("price") is JsObject p1 ? p1.Get("grain") : null) / Num(goodsDef.Get("grain") is JsObject g1 ? g1.Get("p") : null))
                        / (Num(g.Get("price") is JsObject p2 ? p2.Get(farm) : null) / Num(goodsDef.Get(farm) is JsObject g2 ? g2.Get("p") : null));
                    var tgt = Helpers.Clamp((rel - 1) * .6, 0, .7);
                    p["sw"] = Or0(p.Get("sw")) + (tgt - Or0(p.Get("sw"))) * .08;
                }
                else p["sw"] = 0.0;
                var sw = Or0(p.Get("sw"));
                var qm = q * (1 - sw);
                var qg = q * sw * (Num(rgoOut.Get("grain")) * Economy.RgoK(state, "grain")) / (Num(rgoOut.Get(farm)) * Economy.RgoK(state, farm));
                s[farm] = Num(s.Get(farm)) + qm;
                outp["farm"] = qm;
                if (qg > 0)
                {
                    s["grain"] = Num(s.Get("grain")) + qg;
                    outp["grain"] = qg;
                }
            }
            if (Js.Truthy(p.Get("mine")) && mineW > 0)
            {
                var mine = Js.Str(p.Get("mine"));
                var q = Num(rgoOut.Get(mine)) * Economy.RgoK(state, mine) * Num(p.Get("mineCap"))
                    * Js.Pow(mineW / Num(p.Get("mineCap")), .7)
                    * (1 + .15 * Or0(p.Get("minew")))
                    * (1 + fxRgo + rail) * om * un * mq * PE[mine];
                s[mine] = Num(s.Get(mine)) + q;
                outp["mine"] = q;
            }
            var reqC = 0.0; var reqK = 0.0;
            var factories = (List<object?>)p["factories"]!;
            foreach (var fo in factories)
            {
                var f = (JsObject)fo!;
                reqC += Num(f.Get("lv")) * facWork * .9;
                reqK += Num(f.Get("lv")) * facWork * .1;
            }
            var staff = reqC != 0 ? Math.Min(1, Num(n.Get("CRA")) / reqC) * (.7 + .3 * Math.Min(1, Num(n.Get("CLK")) / Math.Max(.01, reqK))) : 0;
            p["_staff"] = staff;
            p["_craUn"] = reqC != 0 ? Math.Max(0, Num(n.Get("CRA")) - reqC) / Math.Max(.01, Num(n.Get("CRA"))) : 1.0;
            var cFill = Obj(c, "fill");
            var dOwn = Obj(D, oTag);
            foreach (var fo in factories)
            {
                var f = (JsObject)fo!;
                if (Num(f.Get("lv")) <= 0 || !Investment.GoodOk(c, Js.Str(f.Get("g"))))
                {
                    f["_out"] = 0.0; f["_e"] = 0.0; f["_im"] = 1.0; f["_pr"] = 0.0; f["_limitingInput"] = null; f["_inputFill"] = 0.0;
                    continue;
                }
                var fg = Js.Str(f.Get("g"));
                var r = (JsObject)recipe[fg]!;
                var fi = 1.0;
                f["_limitingInput"] = null;
                foreach (var (x, _) in (JsObject)r["I"]!)
                {
                    var fill = Nullish(cFill.Get(x), 1);
                    if (fill < fi) { fi = fill; f["_limitingInput"] = x; }
                }
                f["_inputFill"] = fi;
                var e = staff * Math.Max(.05, fi) * om * un;
                var capfac = (Js.StrictEquals(p.Get("id"), c.Get("cap")) && Js.Truthy(c.Get("gwx")) && Js.Truthy(Obj(c, "gwx").Get("capfac")))
                    ? Num(Obj(c, "gwx").Get("capfac")) : 0;
                var mult = 1 + Num(cFx.Get("fac")) + rail * .5 + capfac + .08 * Projects.Bxl(p, "power");
                f["_e"] = e;
                var method = MethodOf(f);
                var mm = 1 + .2 * method;
                var im = mm * (1 - .1 * method);
                f["_im"] = im;
                var mo = MethodOperation(f, cFill);
                f["_out"] = Num(r.Get("O")) * Num(f.Get("lv")) * e * mult * mm * mo;
                s[fg] = Num(s.Get(fg)) + Num(f.Get("_out"));
                foreach (var (x, _) in (JsObject)r["I"]!)
                    dOwn[x] = Num(dOwn.Get(x)) + Num(((JsObject)r["I"]!).Get(x)) * Num(f.Get("lv")) * e * im;
            }
            p["_art"] = new JsObject();
            var art = (JsObject)p["_art"]!;
            if (Num(n.Get("ART")) > 0)
            {
                var W = Js.Truthy(p.Get("artW")) ? (JsObject)p["artW"]! : (JsObject)g["artW"]!;
                foreach (var (gg, wv) in W)
                {
                    var w = Num(wv);
                    if (w <= 0 || !Investment.GoodOk(c, gg)) continue;
                    var r = (JsObject)recipe[gg]!;
                    var k = Num(n.Get("ART")) * w * Num(g.Get("artK")) / facWork * om;
                    var o = Num(r.Get("O")) * k;
                    art[gg] = o;
                    s[gg] = Num(s.Get(gg)) + o;
                    foreach (var (x, _) in (JsObject)r["I"]!)
                        dOwn[x] = Num(dOwn.Get(x)) + Num(((JsObject)r["I"]!).Get(x)) * k * 1.1;
                }
            }
            if (previous != null)
                foreach (var gg in PilotGoods)
                    Obj(pilotSupply, id)[gg] = Num(s.Get(gg)) - Num(previous.Get(gg));
        }

        // demand: needs, bought with last month's money
        var popD = new JsObject();
        g["_popD"] = popD;
        foreach (var gg in goods) popD[gg] = 0.0;

        // Build the demand lookups once per month: per-good indexes, the need amounts, and one array per nation.
        var goodIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var gi = 0; gi < goods.Count; gi++) goodIndex[goods[gi]] = gi;
        var pilotIndex = new int[goods.Count];
        Array.Fill(pilotIndex, -1);
        for (var pi = 0; pi < PilotGoods.Length; pi++) pilotIndex[goodIndex[PilotGoods[pi]]] = pi;
        var needIndex = new int[needs.Count][][];
        var needAmount = new double[needs.Count][][];
        for (var s = 0; s < needs.Count; s++)
        {
            if (needs[s] is not JsObject needRow) continue;
            needIndex[s] = new int[3][];
            needAmount[s] = new double[3][];
            for (var i = 0; i < 3; i++)
            {
                var nd = (JsObject)needRow[Tier[i]]!;
                var idxs = new int[nd.Count];
                var amounts = new double[nd.Count];
                var k = 0;
                foreach (var (gg, need) in nd)
                {
                    if (!goodIndex.TryGetValue(gg, out var gi))
                        throw new InvalidOperationException($"demand good {gg} is not in GK");
                    idxs[k] = gi;
                    amounts[k] = Num(need);
                    k++;
                }
                needIndex[s][i] = idxs;
                needAmount[s][i] = amounts;
            }
        }
        var popArr = new double[goods.Count];
        var demandData = new Dictionary<string, (bool[] Available, double[] D, List<object?> Tc)>(StringComparer.Ordinal);
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o"))) continue;
            var oTag = Js.Str(p.Get("o"));
            var c = (JsObject)state.Nations[oTag]!;
            if (!Js.Truthy(c.Get("alive"))) continue;
            if (!demandData.TryGetValue(oTag, out var info))
            {
                var availableNew = new bool[goods.Count];
                for (var gi = 0; gi < goods.Count; gi++) availableNew[gi] = Investment.GoodOk(c, goods[gi]);
                var dObj = Obj(D, oTag);
                var dArray = new double[goods.Count];
                for (var gi = 0; gi < goods.Count; gi++) dArray[gi] = Num(dObj.Get(goods[gi]));
                info = (availableNew, dArray, (List<object?>)c["tc"]!);
                demandData.Add(oTag, info);
            }
            var dArr = info.D;
            var available = info.Available;
            var tcList = info.Tc;
            var localDemand = pilotDemand.Get(Js.Str(p.Get("id"))) as JsObject;
            var localArr = localDemand is null ? null : new double[PilotGoods.Length];
            if (localArr is not null)
                for (var pi = 0; pi < PilotGoods.Length; pi++) localArr[pi] = Num(localDemand!.Get(PilotGoods[pi]));
            foreach (var qo in (List<object?>)p["pops"]!)
            {
                var q = (JsObject)qo!;
                var sType = (int)Num(Obj(ptypes, Js.Str(q.Get("t"))).Get("s"));
                var tc = (List<object?>)tcList[sType]!;
                var population = Num(q.Get("n"));
                var B = Math.Max(0, Num(q.Get("cash"))) + Math.Max(0, Num(q.Get("inc")) - Or0(q.Get("_tax"))) * .85;
                var a3 = new List<object?> { 0.0, 0.0, 0.0 };
                q["_a"] = a3;
                for (var i = 0; i < 3; i++)
                {
                    var cost = Num(tc[i]) * population;
                    if (cost <= 0) { a3[i] = 1.0; continue; }
                    var a = Math.Min(1, B / cost);
                    B -= a * cost;
                    if (i == 2 && sType > 0 && B > 0 && a >= 1)
                    {
                        var ex = Math.Min(sType == 2 ? 3 : 1, B * .35 / cost);
                        a += ex;
                        B -= ex * cost;
                    }
                    a3[i] = a;
                    if (a <= 0) continue;
                    var idxs = needIndex[sType][i];
                    var amounts = needAmount[sType][i];
                    for (var k = 0; k < idxs.Length; k++)
                    {
                        var gi = idxs[k];
                        if (!available[gi]) continue;
                        var v = amounts[k] * population * a;
                        dArr[gi] += v;
                        popArr[gi] += v;
                        if (localArr is not null)
                        {
                            var pi = pilotIndex[gi];
                            if (pi >= 0) localArr[pi] += v;
                        }
                    }
                    if (a < 1) break;
                }
            }
            if (localArr is not null)
                for (var pi = 0; pi < PilotGoods.Length; pi++) localDemand![PilotGoods[pi]] = localArr[pi];
        }
        foreach (var (tag, info) in demandData)
        {
            var d = Obj(D, tag);
            for (var gi = 0; gi < goods.Count; gi++) d[goods[gi]] = info.D[gi];
        }
        for (var gi = 0; gi < goods.Count; gi++) popD[goods[gi]] = popArr[gi];
        foreach (var (tag, cv) in state.Nations)
        {
            var c = (JsObject)cv!;
            if (!Js.Truthy(c.Get("alive"))) continue;
            var gd = Calibration.GovDemand(state, c, Provinces(tag));
            foreach (var (gg, _) in gd)
            {
                Obj(GOV, tag)[gg] = Num(Obj(GOV, tag).Get(gg)) + Num(gd[gg]);
                Obj(D, tag)[gg] = Num(Obj(D, tag).Get(gg)) + Num(gd[gg]);
            }
        }

        // the market: home supply first, then the world
        var EXs = new JsObject();
        var IMs = new JsObject();
        foreach (var (tag, _) in S) { EXs[tag] = new JsObject(); IMs[tag] = new JsObject(); }
        var spm = new List<(string, string)>();
        foreach (var (_, mv) in state.Nations)
        {
            var m = (JsObject)mv!;
            if (!Js.Truthy(m.Get("alive")) || !Js.Truthy(m.Get("sphere")) || !S.ContainsKey(Js.Str(m.Get("tag")))) continue;
            if (state.Nations.Get(Js.Str(m.Get("sphere"))) is not JsObject L) continue;
            if (Js.Truthy(L.Get("alive")) && !Js.StrictEquals(L.Get("tag"), m.Get("tag")) && S.ContainsKey(Js.Str(L.Get("tag")))
                && !Investment.AtWarWith(m, L) && Js.Truthy(m.Get("civ")))
                spm.Add((Js.Str(L.Get("tag")), Js.Str(m.Get("tag"))));
        }
        if (spm.Count > 0)
            foreach (var gg in goods)
            {
                double wd0 = 0;
                foreach (var (t, _) in S)
                {
                    var acc = Nullish(((JsObject)state.Nations[t]!).Get("access"), 1);
                    wd0 += Math.Max(0, Num(Obj(D, t).Get(gg)) - Num(Obj(S, t).Get(gg)) * acc);
                }
                foreach (var (a, b) in spm)
                    foreach (var (x, y) in new[] { (a, b), (b, a) })
                    {
                        var ax = Nullish(((JsObject)state.Nations[x]!).Get("access"), 1);
                        var ay = Nullish(((JsObject)state.Nations[y]!).Get("access"), 1);
                        var sur = Math.Max(0, Num(Obj(S, x).Get(gg)) * ax - Num(Obj(D, x).Get(gg)) - Or0(Obj(EXs, x).Get(gg)));
                        var def = Math.Max(0, Num(Obj(D, y).Get(gg)) - Num(Obj(S, y).Get(gg)) * ay - Or0(Obj(IMs, y).Get(gg)));
                        if (sur <= 1e-6 || def <= 1e-6) continue;
                        var ship = Math.Min(sur, Math.Min(def / Math.Max(.05, ay), sur * SphCall * def / Math.Max(1, wd0)));
                        Obj(EXs, x)[gg] = Or0(Obj(EXs, x).Get(gg)) + ship;
                        Obj(IMs, y)[gg] = Or0(Obj(IMs, y).Get(gg)) + ship * ay;
                    }
            }
        if (!warm)
            g["tradeReceipts"] = Economy.BilateralOrders(state, S, D, EXs, IMs);

        var WS = new JsObject(); var WD = new JsObject(); var TS = new JsObject(); var TD = new JsObject();
        foreach (var gg in goods) { WS[gg] = 0.0; WD[gg] = 0.0; TS[gg] = 0.0; TD[gg] = 0.0; }
        foreach (var (tag, _) in S)
        {
            var nation = (JsObject)state.Nations[tag]!;
            var sObj = Obj(S, tag);
            var dObj = Obj(D, tag);
            var exObj = Obj(EXs, tag);
            var imObj = Obj(IMs, tag);
            var acc = Nullish(nation.Get("access"), 1);
            foreach (var gg in goods)
            {
                var rawS = Num(sObj.Get(gg));
                var s = rawS * acc - Or0(exObj.Get(gg));
                var d = Num(dObj.Get(gg)) - Or0(imObj.Get(gg));
                TS[gg] = Num(TS.Get(gg)) + rawS;
                TD[gg] = Num(TD.Get(gg)) + d;
                if (s > d) WS[gg] = Num(WS.Get(gg)) + (s - d);
                else WD[gg] = Num(WD.Get(gg)) + (d - s) * ImportOrderShare(nation, gg);
            }
        }
        var wf = new JsObject(); var ws = new JsObject();
        foreach (var gg in goods)
        {
            wf[gg] = Num(WD.Get(gg)) > 0 ? Math.Min(1, Num(WS.Get(gg)) / Num(WD.Get(gg))) : 1.0;
            ws[gg] = Num(WS.Get(gg)) > 0 ? Math.Min(1, Num(WD.Get(gg)) / Num(WS.Get(gg))) : 1.0;
        }
        var playerTag = g.Get("player");
        var priceObj = Obj(g, "price");
        foreach (var (tag, _) in S)
        {
            var c = (JsObject)state.Nations[tag]!;
            var cFill = new JsObject();
            var cSold = new JsObject();
            var cImpSh = new JsObject();
            var cHome = new JsObject();
            var cSphI = new JsObject();
            c["fill"] = cFill;
            c["sold"] = cSold;
            c["impSh"] = cImpSh;
            c["home"] = cHome;
            c["sphI"] = cSphI;
            JsObject? cTIm = null, cTEx = null;
            var isPlayer = Js.StrictEquals(tag, playerTag);
            if (isPlayer)
            {
                cTIm = new JsObject();
                cTEx = new JsObject();
                c["_tIm"] = cTIm;
                c["_tEx"] = cTEx;
            }
            var sObj = Obj(S, tag);
            var dObj = Obj(D, tag);
            var exObj = Obj(EXs, tag);
            var imObj = Obj(IMs, tag);
            double imp = 0, exp = 0, impS = 0;
            var acc = Nullish(c.Get("access"), 1);
            foreach (var gg in goods)
            {
                var s = Num(sObj.Get(gg));
                var sa = s * acc;
                var d = Num(dObj.Get(gg));
                var ex = Or0(exObj.Get(gg));
                var im = Or0(imObj.Get(gg));
                var home = Math.Min(sa, d);
                var got = home + im + Math.Max(0, d - sa - im) * Num(wf.Get(gg)) * acc * ImportOrderShare(c, gg);
                cFill[gg] = d > 0 ? got / d : 1.0;
                var soldQ = home + ex + Math.Max(0, sa - d - ex) * Num(ws.Get(gg));
                cSold[gg] = s > 0 ? soldQ / s : 1.0;
                cHome[gg] = soldQ > 0 ? home / soldQ : 1.0;
                var mq = Math.Max(0, got - home);
                var xq = Math.Max(0, soldQ - home);
                cImpSh[gg] = d > 0 ? Math.Max(0, mq - im) / d : 0.0;
                var goodPrice = Num(priceObj.Get(gg));
                imp += mq * goodPrice;
                impS += im * goodPrice;
                exp += xq * goodPrice;
                if (im > 1e-6) cSphI[gg] = im;
                if (isPlayer)
                {
                    if (mq > 1e-6) cTIm![gg] = new List<object?> { mq, im };
                    if (xq > 1e-6) cTEx![gg] = new List<object?> { xq, ex };
                }
            }
            var stat = Obj(c, "stat");
            stat["imp"] = imp;
            c["exportValue"] = exp;
            stat["exp"] = exp;
            stat["impS"] = impS;
            stat["tariffs"] = (imp - impS) * Num(c.Get("tariff")) * Num(Obj(c, "eff").Get("tax"))
                * (1 + (c.Get("_bx") is JsObject bxo ? Num(bxo.Get("cust")) : 0)) * Bonuses.ModTradeX(c);
        }

        // prices move toward balance
        var pricePrev = Obj(g, "pricePrev");
        var price = Obj(g, "price");
        foreach (var gg in goods)
        {
            var s = Num(TS.Get(gg));
            var d = Num(TD.Get(gg));
            pricePrev[gg] = price.Get(gg);
            if (s + d <= 0) continue;
            var ex = Helpers.Clamp((d - s) / Math.Max(s, d), -1, 1);
            var gp = Num(goodsDef.Get(gg) is JsObject gd2 ? gd2.Get("p") : null);
            var fl = gp * .2;
            if (recipe.Get(gg) is JsObject R)
            {
                var ci = 0.0;
                foreach (var (x, _) in (JsObject)R["I"]!) ci += Num(((JsObject)R["I"]!).Get(x)) * Num(price.Get(x));
                fl = Math.Max(fl, 1.02 * ci / Num(R.Get("O")));
            }
            price[gg] = Helpers.Clamp(Num(price.Get(gg)) * (1 + .04 * ex), fl, Math.Max(fl, gp * 5));
            if (!Js.Truthy(g.Get("tight"))) g["tight"] = new JsObject();
            var tight = Obj(g, "tight");
            tight[gg] = (Js.Truthy(tight.Get(gg)) ? Num(tight.Get(gg)) : 1) * .9 + .1 * (s > 0 ? d / s : 1);
        }

        // local households and freight (the pilot pool)
        foreach (var tag in participants)
            Economy.AllocateLocalHouseholds(state, (JsObject)state.Nations[tag]!, Provinces(tag).Cast<object?>().ToList(), pilotSupply, pilotDemand);
        if (!warm)
            FreightMatch.FreightMonth(state, pilotSupply, pilotDemand);
        return new Result(pilot, pilotDemand, GOV, TS, Provinces);
    }

    /// <summary>f.activeMethod ?? f.m ?? 0</summary>
    private static double MethodOf(JsObject factory)
    {
        var am = factory.Get("activeMethod");
        if (am is not null && am is not JsUndefined) return Num(am);
        var m = factory.Get("m");
        return m is null || m is JsUndefined ? 0 : Num(m);
    }

    /// <summary>methodOperation(factory, fill) (src/econ.js): conventional equipment needs no parts.</summary>
    private static double MethodOperation(JsObject factory, JsObject fill)
    {
        var am = factory.Get("activeMethod");
        var method = MethodOf(factory);
        if (am is null || am is JsUndefined || method == 0) return 1;
        return .55 + .45 * Helpers.Clamp(Nullish(fill.Get("machinery"), 1), 0, 1);
    }
}
