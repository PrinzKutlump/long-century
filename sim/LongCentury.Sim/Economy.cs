#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// The economy's leaf helpers (GD9e part 1, #798, split of #778): src/econ.js lines 3-52 (tierCost, buyPrice, rgoK,
/// occMult, mobLoss), 379-383 (targetDemand, seedCash), 400-428 (settleLocalGood, allocateLocalHouseholds) and 430-452
/// (bilateralOrders). Port first: JS quirks kept (x||0, NaN from missing fields, key creation order, nullish access).
/// goodOK and counts already exist as <see cref="Investment.GoodOk"/> and <see cref="Investment.Counts"/>.
/// Values are JsObjects so that the step check (tools/parity.py --step) can pass the JS arguments straight in.
/// </summary>
public static class Economy
{
    /// <summary>TIER in src/econ.js: the three need tiers, poor, middle, rich.</summary>
    public static readonly string[] Tier = { "l", "e", "x" };

    static Economy()
    {
        Steps.Ported["bilateralOrders"] = (state, args) =>
            BilateralOrders(state, (JsObject)args[0]!, (JsObject)args[1]!, (JsObject)args[2]!, (JsObject)args[3]!);
        Steps.Ported["allocateLocalHouseholds"] = (state, args) =>
            AllocateLocalHouseholds(state, (JsObject)args[0]!, (List<object?>)args[1]!, (JsObject)args[2]!, (JsObject)args[3]!);
    }

    /// <summary>Makes sure the static constructor has registered this file's steps.</summary>
    public static void Register() { }

    private static JsObject Sub(JsObject o, string key) => (JsObject)o[key]!;

    /// <summary>x ?? d: null and undefined take the default; every other value, NaN included, is read as a number.</summary>
    private static double Nullish(object? v, double d) => v is null or JsUndefined ? d : Js.Num(v);

    /// <summary>(x) || d: a falsy value (NaN included) takes the default.</summary>
    private static double OrD(object? v, double d) => Js.Truthy(v) ? Js.Num(v) : d;

    /// <summary>JS sum(a, f): a reduce from 0 in array order.</summary>
    private static double Sum<T>(IEnumerable<T> items, Func<T, double> f)
    {
        double s = 0;
        foreach (var x in items) s += f(x);
        return s;
    }

    /// <summary>buyPrice(c,g) = G.price[g] * (1 + c.tariff * ((c.impSh && c.impSh[g]) || 0)).</summary>
    public static double BuyPrice(State state, JsObject c, string g)
    {
        var price = Sub(state.G, "price");
        var impShare = Js.Truthy(c.Get("impSh")) ? Js.Or0(Sub(c, "impSh").Get(g)) : 0;
        return Js.Num(price.Get(g)) * (1 + Js.Num(c.Get("tariff")) * impShare);
    }

    /// <summary>tierCost(c,s,T,bp): what one tier of needs costs at the buy prices bp, for goods the nation has open.</summary>
    public static double TierCost(JsObject c, int s, string tier, JsObject bp)
    {
        double v = 0;
        var need = (JsObject)((List<object?>)Tables.Get("NEEDS"))[s]!;
        var n = (JsObject)need[tier]!;
        foreach (var (g, _) in n)
            if (Investment.GoodOk(c, g)) v += Js.Num(n[g]) * Js.Num(bp.Get(g));
        return v;
    }

    /// <summary>occMult(p): 0.4 in a province held by an occupier, else 1.</summary>
    public static double OccMult(JsObject p) =>
        Js.Truthy(p.Get("ctl")) && !Js.StrictEquals(p.Get("ctl"), p.Get("o")) ? .4 : 1;

    /// <summary>rgoK(g) = (G.rgoK &amp;&amp; G.rgoK[g]) || 1.</summary>
    public static double RgoK(State state, string g) =>
        OrD(Js.Truthy(state.G.Get("rgoK")) ? Sub(state.G, "rgoK").Get(g) : null, 1);

    /// <summary>
    /// mobLoss(c,p,w): mobilised conscripts' share of the province's workers cuts the harvest, at least to half.
    /// The prime-age men with their carts and horses cost about 3x their share of the headcount.
    /// </summary>
    public static double MobLoss(JsObject c, JsObject p, double w)
    {
        var mv = c.Get("mob");
        if (!Js.Truthy(mv)) return 1;
        var m = (JsObject)mv!;
        var st = m.Get("st");
        if (!Js.Truthy(st) || Js.StrictEquals(st, 3.0)) return 1;
        var tk = Sub(m, "tk");
        var tv = tk.Get(Js.Str(p.Get("id")));
        if (!Js.Truthy(tv)) return 1;
        var t = (List<object?>)tv!;
        var t0 = Js.Num(t[0]);
        var t1 = Js.Num(t[1]);
        var k = (t0 + t1) / Math.Max(1, w + t0 + t1);
        return Math.Max(.5, 1 - 2.2 * k);
    }

    /// <summary>A_TARGET[s][i]: the 1836 standard of living, by class and tier.</summary>
    private static double ATarget(int s, int i) => Js.Num(((List<object?>)((List<object?>)Tables.Get("A_TARGET"))[s]!)[i]);

    /// <summary>targetDemand(): what people would buy at an 1836 standard of living, goods the owner has open.</summary>
    public static JsObject TargetDemand(State state)
    {
        var t = new JsObject();
        foreach (var g in Tables.List("GK")) t[(string)g!] = 0.0;
        var ptypes = (JsObject)Tables.Get("PTYPES");
        var needs = (List<object?>)Tables.Get("NEEDS");
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o"))) continue;
            var c = (JsObject)state.Nations[(string)p["o"]!]!;
            foreach (var q in (List<object?>)p["pops"]!)
            {
                var qo = (JsObject)q!;
                var s = (int)Js.Num(Sub(ptypes, Js.Str(qo.Get("t"))).Get("s"));
                for (var i = 0; i < 3; i++)
                {
                    var nd = (JsObject)((JsObject)needs[s]!)[Tier[i]]!;
                    foreach (var (g, _) in nd)
                        if (Investment.GoodOk(c, g)) t[g] = Js.Num(t.Get(g)) + Js.Num(nd[g]) * Js.Num(qo.Get("n")) * ATarget(s, i);
                }
            }
        }
        return t;
    }

    /// <summary>seedCash(): every household starts with two years of its tier spending, and a year of income.</summary>
    public static void SeedCash(State state)
    {
        var ptypes = (JsObject)Tables.Get("PTYPES");
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o"))) continue;
            var c = (JsObject)state.Nations[(string)p["o"]!]!;
            if (!Js.Truthy(c.Get("bp"))) c["bp"] = new JsObject();
            var bp = new JsObject();
            foreach (var g in Tables.List("GK")) bp[(string)g!] = state.G.Get("price") is JsObject pr ? pr.Get((string)g!) : JsUndefined.Value;
            foreach (var q in (List<object?>)p["pops"]!)
            {
                var qo = (JsObject)q!;
                var s = (int)Js.Num(Sub(ptypes, Js.Str(qo.Get("t"))).Get("s"));
                double v = 0;
                for (var i = 0; i < 3; i++) v += TierCost(c, s, Tier[i], bp) * ATarget(s, i);
                qo["cash"] = v * Js.Num(qo.Get("n")) * 2;
                qo["inc"] = v * Js.Num(qo.Get("n"));
            }
        }
    }

    /// <summary>
    /// settleLocalGood(rows, available, worldPrice, tariff) (econ.js 400-411): a province takes its own surplus first, then
    /// the nation's pool pays for the rest, capped at what the province can carry. Rows keep JS key order.
    /// </summary>
    public static List<JsObject> SettleLocalGood(List<JsObject> rows, double available, double worldPrice, double tariff)
    {
        var pool = Math.Max(0, available);
        var localTotal = Sum(rows, r => Math.Min(Js.Num(r.Get("supply")), Js.Num(r.Get("demand"))));
        var localRatio = Js.Truthy(localTotal) ? Math.Min(1, pool / localTotal) : 0;
        var orders = rows.Select(r =>
        {
            var o = Spread(r);
            var freight = Js.Num(r.Get("freight"));
            var local = Math.Min(Js.Num(r.Get("supply")), Js.Num(r.Get("demand"))) * localRatio;
            var landed = worldPrice * (1 + tariff + freight);
            var wanted = Math.Min(Js.Num(r.Get("demand")) - local, Js.Num(r.Get("capacity"))) / (1 + tariff + freight);
            o["local"] = local;
            o["landed"] = landed;
            o["wanted"] = wanted;
            return o;
        }).ToList();
        var requested = Sum(orders, r => Js.Num(r.Get("wanted")));
        var ratio = Js.Truthy(requested) ? Math.Min(1, Math.Max(0, pool - localTotal * localRatio) / requested) : 0;
        return orders.Select(r =>
        {
            var o = Spread(r);
            var local = Js.Num(r.Get("local"));
            var demand = Js.Num(r.Get("demand"));
            var delivered = Js.Num(r.Get("wanted")) * ratio;
            o["delivered"] = delivered;
            o["received"] = local + delivered;
            o["fill"] = Js.Truthy(r.Get("demand")) ? (local + delivered) / demand : 1.0;
            return o;
        }).ToList();
    }

    /// <summary>{...r}: a copy with the same keys in the same order.</summary>
    private static JsObject Spread(JsObject r)
    {
        var o = new JsObject();
        foreach (var (k, v) in r) o[k] = v;
        return o;
    }

    /// <summary>
    /// allocateLocalHouseholds(country, provinces, supply, demand) (econ.js 412-428): the pilot goods of every province in the
    /// nation. Mutates the provinces' localMarket by province id, read from the state (the args are copies).
    /// </summary>
    public static void AllocateLocalHouseholds(State state, JsObject country, List<object?> provinces, JsObject supply, JsObject demand)
    {
        foreach (var goodObj in Tables.List("PILOT_GOODS"))
        {
            var good = (string)goodObj!;
            var rows = provinces.Select(pv =>
            {
                var p = (JsObject)pv!;
                var id = Js.Str(p.Get("id"));
                var row = new JsObject();
                row["id"] = id;
                row["supply"] = Js.Num(Sub(supply, id).Get(good));
                row["demand"] = Js.Num(Sub(demand, id).Get(good));
                // A3: the nation's pool reaches only its own controlled provinces (see the JS comment in econ.js).
                row["capacity"] = Js.StrictEquals(p.Get("ctl"), p.Get("o")) ? Js.Num(Sub(demand, id).Get(good)) : 0.0;
                row["freight"] = .12 / (1 + Js.Num(p.Get("rail")));
                return row;
            }).ToList();
            var available = Sum(rows, r => Js.Num(r.Get("demand"))) * Nullish(Sub(country, "fill").Get(good), 1);
            var duties = Js.Num(country.Get("tariff")) * Js.Or0(Sub(country, "impSh").Get(good));
            var result = SettleLocalGood(rows, available, Js.Num(Sub(state.G, "pricePrev").Get(good)), duties);
            var unallocated = Math.Max(0, available - Sum(result, r => Js.Num(r.Get("received"))));
            foreach (var r in result)
            {
                var province = Helpers.P(state, Js.Str(r.Get("id")))!;
                var nationalPrice = Js.Num(Sub(country, "bp").Get(good));
                r["landed"] = nationalPrice * (1 + Js.Num(r.Get("freight")));
                if (!Js.Truthy(province.Get("localMarket"))) province["localMarket"] = new JsObject();
                var market = Sub(province, "localMarket");
                var entry = Spread(r);
                entry["available"] = available;
                entry["unallocated"] = unallocated;
                entry["month"] = Js.Num(state.G.Get("t"));
                entry["purchased"] = 0.0;
                entry["basePaid"] = 0.0;
                entry["freightPaid"] = 0.0;
                market[good] = entry;
            }
        }
    }

    /// <summary>
    /// bilateralOrders(supply, demand, exports, imports) (econ.js 430-452): a commercial agreement reserves part of a
    /// seller's surplus before pool clearing. Changes exports and imports and the two treasuries; returns the receipts.
    /// </summary>
    public static List<object?> BilateralOrders(State state, JsObject supply, JsObject demand, JsObject exports, JsObject imports)
    {
        var receipts = new List<object?>();
        double t = Js.Num(state.G.Get("t"));
        foreach (var (_, bo) in state.Nations)
        {
            var buyer = (JsObject)bo!;
            var route = buyer.Get("commercialRoute");
            if (!Js.Truthy(route)) continue;
            var routeObj = (JsObject)route!;
            if (state.Nations.Get(Js.Str(routeObj.Get("seller"))) is not JsObject seller) continue;
            if (!Js.Truthy(buyer.Get("alive")) || !Js.Truthy(seller.Get("alive"))) continue;
            if (!(supply.Get(Js.Str(buyer.Get("tag"))) is JsObject)) continue;
            if (!(supply.Get(Js.Str(seller.Get("tag"))) is JsObject)) continue;
            if (Js.Num(routeObj.Get("until")) <= t || Investment.AtWarWith(buyer, seller)) continue;
            var depots = Sum(Helpers.ProvsOf(state, Js.Str(buyer.Get("tag"))),
                p => Js.StrictEquals(p.Get("ctl"), buyer.Get("tag")) ? Projects.Bxl(p, "depot") : 0);
            if (!Js.Truthy(depots)) continue;
            var g = Js.Str(routeObj.Get("good"));
            var a = Js.Str(seller.Get("tag"));
            var b = Js.Str(buyer.Get("tag"));
            var sellerAccess = Nullish(seller.Get("access"), 1);
            var buyerAccess = Nullish(buyer.Get("access"), 1);
            var surplus = Math.Max(0, Cell(supply, a, g) * sellerAccess - Cell(demand, a, g) - OrCell(exports, a, g));
            var shortage = Math.Max(0, Cell(demand, b, g) - Cell(supply, b, g) * buyerAccess - OrCell(imports, b, g));
            var price = Js.Num(Sub(state.G, "price").Get(g));
            var serviceRate = price * .05;
            var quantity = Math.Min(Math.Min(Math.Min(surplus, shortage), 20 * depots * buyerAccess),
                Math.Max(0, Js.Num(buyer.Get("tr"))) / Math.Max(serviceRate, 1e-9));
            if (quantity <= 0) continue;
            Sub(exports, a)[g] = OrCell(exports, a, g) + quantity;
            Sub(imports, b)[g] = OrCell(imports, b, g) + quantity;
            var fee = quantity * serviceRate;
            buyer["tr"] = Js.Num(buyer.Get("tr")) - fee;
            seller["tr"] = Js.Num(seller.Get("tr")) + fee;
            var receipt = new JsObject();
            receipt["seller"] = a;
            receipt["buyer"] = b;
            receipt["good"] = g;
            receipt["quantity"] = quantity;
            receipt["value"] = quantity * price;
            receipt["fee"] = fee;
            receipts.Add(receipt);
        }
        return receipts;
    }

    /// <summary>table[tag][g] as a number (undefined becomes NaN, as in JS).</summary>
    private static double Cell(JsObject table, string tag, string g) => Js.Num(Sub(table, tag).Get(g));

    /// <summary>(table[tag][g] || 0).</summary>
    private static double OrCell(JsObject table, string tag, string g) => Js.Or0(Sub(table, tag).Get(g));
}

/// <summary>
/// govDemand, calibrate (src/econ.js lines 351, 358-374; GD9h4 #804). Port first, JS order kept.
/// </summary>
public static class Calibration
{
    static Calibration()
    {
        // govDemand runs once per nation inside econMonth, so the first call of a month can be checked on its own.
        Steps.Ported["govDemand"] = (state, args) =>
        {
            var c = (JsObject)state.Nations[Js.Str(((JsObject)args[0]!).Get("tag"))]!;
            var provinces = ((List<object?>)args[1]!).ConvertAll(x => (JsObject)x!);
            GovDemand(state, c, provinces);
        };
        // calibrate() runs once in newGame, before the warm-up months (src/state.js). Its step check takes the state
        // just before it runs, so the input is exactly what the JS saw (#825).
        Steps.Ported["calibrate"] = (state, _) => Calibrate(state);
    }

    /// <summary>Makes sure the static constructor has registered this file's steps.</summary>
    public static void Register() { }

    /// <summary>FAC_WORK in src/defs.js (not exported as a constant): thousand workers per factory level.</summary>
    public const double FacWork = 10;

    /// <summary>BUILD_RATE in src/econ.js (not exported as a constant).</summary>
    public const double BuildRate = .1;

    /// <summary>govDemand(c, provinces): military demand plus the construction still owed in these provinces.</summary>
    public static JsObject GovDemand(State state, JsObject c, List<JsObject> provinces)
    {
        var d = Military.MilDemand(state, c);
        foreach (var p in provinces)
        {
            if (!Js.Truthy(p.Get("build"))) continue;
            foreach (var bo in (List<object?>)p["build"]!)
            {
                var b = (JsObject)bo!;
                if (!Js.Truthy(b.Get("left")) || MoneyRules.Paused(state, c, b)) continue;
                foreach (var (x, _) in (JsObject)b["left"]!)
                {
                    var q = System.Math.Min(Js.Num(((JsObject)b["left"]!)[x]), Projects.MonthlyOrder(b, x));
                    if (q > 0) d[x] = Js.Or0(d.Get(x)) + q;
                }
            }
        }
        return d;
    }

    /// <summary>calibrate(): the 1836 world in balance. Sets G.artK, G.artW, G.rgoK and each province's artW.</summary>
    public static void Calibrate(State state)
    {
        var g = state.G;
        var goods = Tables.List("GK");
        var artisan = Tables.List("ARTISAN_GOODS");
        var recipe = (JsObject)Tables.Get("RECIPE");
        var rgoOut = (JsObject)Tables.Get("RGO_OUT");
        var terrain = (JsObject)Tables.Get("TERRAIN");
        var mine = (JsSet)Tables.Get("MINE_GOODS");
        var railK = Js.Num(Tables.Get("RAILK"));
        var T = Economy.TargetDemand(state);
        var Sf = new JsObject();
        var Df = new JsObject();
        foreach (var x in goods) { Sf[(string)x!] = 0.0; Df[(string)x!] = 0.0; }
        double A = 0;
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o"))) continue;
            foreach (var fo in (List<object?>)p["factories"]!)
            {
                var f = (JsObject)fo!;
                var r = (JsObject)recipe[Js.Str(f.Get("g"))]!;
                Sf[Js.Str(f.Get("g"))] = Js.Num(Sf.Get(Js.Str(f.Get("g")))) + Js.Num(r.Get("O")) * Js.Num(f.Get("lv"));
                foreach (var (x, _) in (JsObject)r["I"]!)
                    Df[x] = Js.Num(Df.Get(x)) + Js.Num(((JsObject)r["I"]!)[x]) * Js.Num(f.Get("lv"));
            }
            foreach (var qo in (List<object?>)p["pops"]!)
            {
                var q = (JsObject)qo!;
                if (Js.StrictEquals(q.Get("t"), "ART")) A += Js.Num(q.Get("n"));
            }
        }
        var need = new Dictionary<string, double>(System.StringComparer.Ordinal);
        foreach (var ao in artisan)
        {
            var a = (string)ao!;
            need[a] = System.Math.Max(0, Js.Num(T.Get(a)) + Js.Num(Df.Get(a)) - Js.Num(Sf.Get(a)));
        }
        double Need(string k) => need.TryGetValue(k, out var v) ? v : double.NaN;
        double Chain(string gg, string x)
        {
            var ii = (JsObject)((JsObject)recipe[gg]!)["I"]!;
            return Js.Truthy(ii.Get(x)) ? Js.Num(ii.Get(x)) / Js.Num(((JsObject)recipe[gg]!).Get("O")) * 1.1 : 0;
        }
        // JS: need.fabric += A + B (the sum of the two chains is added in one step)
        need["fabric"] = Need("fabric") + (Need("clothes") * Chain("clothes", "fabric") + Need("luxuries") * Chain("luxuries", "fabric"));
        var req = new Dictionary<string, double>(System.StringComparer.Ordinal);
        double R = 0;
        foreach (var ao in artisan)
        {
            var a = (string)ao!;
            req[a] = Need(a) / (Js.Num(((JsObject)recipe[a]!).Get("O")) / FacWork);
            R += req[a];
        }
        g["artK"] = A > 0 ? R / A : .3;
        var artW = new JsObject();
        g["artW"] = artW;
        foreach (var ao in artisan)
        {
            var a = (string)ao!;
            artW[a] = R > 0 ? Helpers.Round(req[a] / R * 1000) / 1000 : 1.0 / artisan.Count;
        }
        var rawD = new JsObject();
        foreach (var (x, _) in rgoOut) rawD[x] = Js.Num(T.Get(x)) + Js.Num(Df.Get(x));
        foreach (var ao in artisan)
        {
            var a = (string)ao!;
            var inputs = (JsObject)((JsObject)recipe[a]!)["I"]!;
            foreach (var (x, _) in inputs)
                if (rawD.Get(x) is double) // JS: if (rawD[x] != null)
                    rawD[x] = Js.Num(rawD.Get(x)) + req[a] * Js.Num(inputs.Get(x)) / FacWork * 1.1;
        }
        var S1 = new JsObject();
        foreach (var (x, _) in rgoOut) S1[x] = 0.0;
        foreach (var p in state.PList)
        {
            if (!Js.Truthy(p.Get("o"))) continue;
            var c = (JsObject)state.Nations[Js.Str(p.Get("o"))]!;
            var n = Investment.Counts(p);
            var fx = 1 + Techs.TechFx(c, "rgo") + railK * Js.Num(p.Get("rail"));
            var fw = Js.Num(n.Get("FAR")) + Js.Num(n.Get("SLA")) + (Js.Truthy(p.Get("mine")) ? 0 : Js.Num(n.Get("LAB")) * .6);
            var farm = p.Get("farm");
            if (Js.Truthy(farm) && fw > 0)
                S1[Js.Str(farm)] = Js.Num(S1.Get(Js.Str(farm))) + Js.Num(rgoOut.Get(Js.Str(farm))) * Js.Num(p.Get("farmCap")) * Js.Pow(fw / Js.Num(p.Get("farmCap")), .7) * Js.Num(((JsObject)terrain[Js.Str(p.Get("t"))]!).Get("farm")) * fx;
            var mn = p.Get("mine");
            if (Js.Truthy(mn) && Js.Num(n.Get("LAB")) > 0)
                S1[Js.Str(mn)] = Js.Num(S1.Get(Js.Str(mn))) + Js.Num(rgoOut.Get(Js.Str(mn))) * Js.Num(p.Get("mineCap")) * Js.Pow(Js.Num(n.Get("LAB")) / Js.Num(p.Get("mineCap")), .7) * fx;
        }
        var rgoK = new JsObject();
        g["rgoK"] = rgoK;
        foreach (var (x, _) in rgoOut)
        {
            var s1 = Js.Num(S1.Get(x));
            var rd = Js.Num(rawD.Get(x));
            rgoK[x] = s1 > 0 && rd > 0 ? Helpers.Clamp(rd / s1, mine.Contains(x) ? .6 : .3, 8) : 1.0;
        }
        foreach (var po in state.PList)
        {
            var copy = new JsObject(); // Object.assign({}, G.artW)
            foreach (var (k, v) in artW) copy[k] = v;
            po["artW"] = copy;
        }
    }
}
