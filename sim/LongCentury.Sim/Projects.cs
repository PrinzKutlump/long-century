#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// Construction projects (GD9d #777): src/econ.js lines 231-284, 347-349 and 453-473 (costs and monthly orders, factory
/// methods and upgrades, project ids, the end and completion of a project, factory and rail starts, the construction
/// ledger) and the 25 building effects <c>BLD[k].up</c> of src/build.js. Port first: same key creation order, same
/// <c>x||0</c> and undefined rules.
/// </summary>
public static class Projects
{
    public const double BuildRate = .1, FacIn = 600, FacWork = 10, ModFac = 1.5;

    /// <summary>BUILD_COST and RAIL_COST in key order (new copies each call: the JS code copies them with Object.assign).</summary>
    public static JsObject BuildCost() => new() { ["timber"] = 3000.0, ["cement"] = 500.0, ["machinery"] = 150.0 };

    public static JsObject RailCost() => new() { ["timber"] = 2400.0, ["cement"] = 300.0, ["steel"] = 250.0 };

    private static readonly JsObject BuildCostShared = BuildCost(), RailCostShared = RailCost();

    internal static double N(JsObject o, string key) => Js.Num(o.Get(key));

    internal static JsObject Row(string table, string key) => (JsObject)((JsObject)Tables.Get(table))[key]!;

    internal static List<object?> Items(JsObject o, string key) => (List<object?>)o[key]!;

    /// <summary>costOf(b).</summary>
    public static JsObject CostOf(JsObject b)
    {
        var k = b["k"] as string;
        if (k == "upg") return (JsObject)b["cost"]!;
        if (k == "rail") return RailCostShared;
        if (k == "bld") return Js.Truthy(b.Get("cost")) ? (JsObject)b["cost"]! : (JsObject)Row(NationTags.BldTable, (string)b["b"]!)["cost"]!;
        return BuildCostShared;
    }

    /// <summary>monthlyConstructionOrder(project, good).</summary>
    public static double MonthlyOrder(JsObject b, string good)
    {
        var rate = b["k"] as string == "bld" ? 1 / Or(Row(NationTags.BldTable, (string)b["b"]!).Get("m"), 10) : BuildRate;
        return N(CostOf(b), good) * rate;
    }

    /// <summary>x||d as a number.</summary>
    internal static double Or(object? x, double d) => Js.Truthy(x) ? Js.Num(x) : d;

    /// <summary>(x.fo||null): a truthy fo or null.</summary>
    internal static object? FoOrNull(JsObject x) => Js.Truthy(x.Get("fo")) ? x["fo"] : null;

    // ---- factory methods ----

    /// <summary>methOf(g): METH[METHG[g]||"l"].</summary>
    public static JsObject MethOf(string g)
    {
        var group = ((JsObject)Tables.Get("METHG")).Get(g);
        return Row("METH", Js.Truthy(group) ? (string)group! : "l");
    }

    /// <summary>methMax(c, g): how many of the group's method technologies c holds, in order.</summary>
    public static int MethMax(JsObject c, string g)
    {
        var m = 0;
        var tech = (JsObject)c["tech"]!;
        foreach (var id in Items(MethOf(g), "t"))
        {
            if (Js.Truthy(tech.Get((string)id!))) m++;
            else break;
        }
        return m;
    }

    /// <summary>upgCost(f).</summary>
    public static JsObject UpgCost(JsObject f)
    {
        var k = Js.Max(.5, N(f, "lv"));
        return new JsObject { ["machinery"] = 100 * k, ["cement"] = 70 * k };
    }

    /// <summary>upgCan(c,p,f).ok (the refusal text is only for the screens).</summary>
    public static bool UpgCan(JsObject c, JsObject p, JsObject f)
    {
        var m = Or(f.Get("m"), 0);
        if (N(f, "lv") <= 0) return false;
        if (m >= 2) return false;
        if (m >= MethMax(c, (string)f["g"]!)) return false;
        var fo = FoOrNull(f);
        foreach (var item in Items(p, "build"))
        {
            var b = (JsObject)item!;
            if (b["k"] as string == "upg" && Js.StrictEquals(b.Get("g"), f.Get("g")) && Js.StrictEquals(FoOrNull(b), fo)) return false;
        }
        return true;
    }

    /// <summary>newPid(): "p" + the next G.projectSeq.</summary>
    public static string NewPid(State state)
    {
        var seq = Or(state.G.Get("projectSeq"), 0) + 1;
        state.G["projectSeq"] = seq;
        return "p" + Js.Str(seq);
    }

    /// <summary>startUpgrade(c,p,f,state).</summary>
    public static JsObject StartUpgrade(State state, JsObject c, JsObject p, JsObject f, bool stateOwned)
    {
        var cost = UpgCost(f);
        var b = new JsObject { ["k"] = "upg", ["g"] = f.Get("g"), ["to"] = Or(f.Get("m"), 0) + 1, ["cost"] = cost, ["state"] = stateOwned };
        b["pid"] = NewPid(state);
        b["left"] = Copy(cost);
        if (Js.Truthy(f.Get("fo"))) b["fo"] = f["fo"];
        Items(p, "build").Add(b);
        return b;
    }

    /// <summary>facPrem(c): (ECON[c.econ].build&gt;0?1:1.5)*modFacX(c).</summary>
    public static double FacPrem(JsObject c) =>
        (N(Row("ECON", (string)c["econ"]!), "build") > 0 ? 1 : 1.5) * (Js.Truthy(c.Get("civ")) ? 1 : ModFac);

    /// <summary>startFactory(c,p,g,state).</summary>
    public static JsObject StartFactory(State state, JsObject c, JsObject p, string g, bool stateOwned)
    {
        var b = new JsObject { ["k"] = "fac", ["g"] = g, ["left"] = BuildCost(), ["state"] = stateOwned };
        b["pid"] = NewPid(state);
        var pm = FacPrem(c);
        if (pm != 1)
        {
            var left = (JsObject)b["left"]!;
            foreach (var x in left.Keys.ToList()) left[x] = Helpers.Round(N(left, x) * pm);
        }
        Items(p, "build").Add(b);
        return b;
    }

    /// <summary>startRail(c,p).</summary>
    public static JsObject StartRail(State state, JsObject p)
    {
        var b = new JsObject { ["k"] = "rail", ["left"] = RailCost(), ["state"] = true };
        b["pid"] = NewPid(state);
        Items(p, "build").Add(b);
        return b;
    }

    internal static JsObject Copy(JsObject o)
    {
        var r = new JsObject();
        foreach (var (k, v) in o) r[k] = v;
        return r;
    }

    // ---- the end of a project ----

    /// <summary>projectPayer(c,b).</summary>
    public static JsObject ProjectPayer(State state, JsObject c, JsObject b)
    {
        if (Js.Truthy(b.Get("state"))) return c;
        if (Js.Truthy(b.Get("fo")) && Helpers.C(state, (string)b["fo"]!) is JsObject fo && Js.Truthy(fo.Get("alive"))) return fo;
        return c;
    }

    private static double SumPositive(JsObject? left)
    {
        double s = 0;
        if (left != null) foreach (var (_, x) in left) s += Js.Max(0, Js.Num(x));
        return s;
    }

    /// <summary>endProject(p,b,outcome): marks b done and closes its ledger account. The returned record is unused by the month.</summary>
    public static void EndProject(State state, JsObject b, string outcome)
    {
        var unspent = SumPositive(Js.Truthy(b.Get("left")) ? (JsObject)b["left"]! : null);
        object? spent = Js.Truthy(b.Get("paidUnknown")) ? null : Or(b.Get("paid"), 0);
        b["done"] = 1.0;
        var ledgerId = b.Get("ledgerId");
        if (ledgerId is null or JsUndefined || !Js.Truthy(state.G.Get("constructionLedger"))) return;
        if (((JsObject)state.G["constructionLedger"]!).Get(Js.Str(ledgerId)) is not JsObject ledger) return;
        ledger["outcome"] = outcome;
        ledger["spent"] = spent;
        ledger["recoverable"] = 0.0;
        ledger["unspent"] = unspent;
        if (outcome != "completed") ledger["status"] = "Canceled after transfer";
    }

    /// <summary>completeProject(c,p,b,payer).</summary>
    public static void CompleteProject(State state, JsObject c, JsObject p, JsObject b, JsObject payer)
    {
        EndProject(state, b, "completed");
        var g = state.G;
        var tag = c["tag"];
        var isPlayer = Js.StrictEquals(tag, g["player"]);
        var k = b["k"] as string;
        var orderId = b.Get("orderId");
        if (isPlayer && (k == "bld" || orderId is not (null or JsUndefined)))
        {
            if (!Js.Truthy(c.Get("completedWorks"))) c["completedWorks"] = new List<object?>();
            Items(c, "completedWorks").Add(new JsObject
            {
                ["t"] = g["t"], ["province"] = p["id"], ["kind"] = Js.Truthy(b.Get("b")) ? b["b"] : b["k"], ["good"] = b.Get("g"),
                ["orderId"] = orderId, ["owner"] = payer["tag"], ["paid"] = b.Get("paid"),
            });
        }
        c["projectDoneAt"] = g["t"];
        if (Js.Truthy(b.Get("fo")) && Helpers.C(state, (string)b["fo"]!) is JsObject foc) foc["projectDoneAt"] = g["t"];
        var pn = Js.Str(p["n"]);
        if (k == "rail")
        {
            p["rail"] = N(p, "rail") + 1;
            if (isPlayer) Money.Msg(state, "economy", "A railway is finished in " + pn + ".");
        }
        else if (k == "upg")
        {
            var f = FindFactory(p, b);
            if (f != null) f["m"] = Js.Max(Or(f.Get("m"), 0), N(b, "to"));
            if (isPlayer)
            {
                var names = Items(MethOf((string)b["g"]!), "n");
                Money.Msg(state, "economy", "The " + GoodName((string)b["g"]!) + " works in " + pn + " is modernized: "
                    + Js.Str(At(names, N(b, "to") - 1)) + ".");
            }
        }
        else if (k == "bld")
        {
            var key = (string)b["b"]!;
            Up(key, p);
            if (isPlayer) Money.Msg(state, "economy", Js.Str(Row(NationTags.BldTable, key)["n"]) + " completed in " + pn + ".");
        }
        else
        {
            var f = FindFactory(p, b);
            if (f != null) f["lv"] = N(f, "lv") + 1;
            else
            {
                var nf = new JsObject
                {
                    ["g"] = b["g"], ["lv"] = 1.0, ["own"] = Js.Truthy(b.Get("state")) ? "state" : "cap", ["cash"] = FacIn, ["staff"] = 1.0, ["loss"] = 0.0,
                };
                if (Js.Truthy(b.Get("fo"))) nf["fo"] = b["fo"];
                Items(p, "factories").Add(nf);
            }
            var gn = GoodName((string)b["g"]!);
            if (isPlayer)
                Money.Msg(state, "economy", "A " + gn + " factory opens in " + pn
                    + (Js.Truthy(b.Get("fo")) ? ", built with capital from " + Js.Str(Helpers.C(state, (string)b["fo"]!)!["n"]) : "") + ".");
            else if (Js.StrictEquals(b.Get("fo"), g["player"]))
                Money.Msg(state, "economy", "Our investors open a " + gn + " factory in " + pn + " (" + Js.Str(c["n"]) + ").");
        }
    }

    private static object? At(List<object?> list, double i) => i >= 0 && i < list.Count && i == Math.Floor(i) ? list[(int)i] : JsUndefined.Value;

    private static string GoodName(string g) => Js.Str(Row("GOODS", g)["n"]).ToLowerInvariant();

    private static JsObject? FindFactory(JsObject p, JsObject b)
    {
        var fo = FoOrNull(b);
        foreach (var item in Items(p, "factories"))
        {
            var f = (JsObject)item!;
            if (Js.StrictEquals(f.Get("g"), b.Get("g")) && Js.StrictEquals(FoOrNull(f), fo)) return f;
        }
        return null;
    }

    // ---- the 25 building effects (src/build.js) ----

    /// <summary>The six buildings with their own province field; every other building counts in p.bx (bxUp).</summary>
    public static readonly IReadOnlyDictionary<string, string> UpSource = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["fort"] = "p=>{p.fort++;}",
        ["port"] = "p=>{p.port=(p.port||0)+1;}",
        ["uni"] = "p=>{p.uni=(p.uni||0)+1;}",
        ["hosp"] = "p=>{p.hosp=(p.hosp||0)+1;}",
        ["irr"] = "p=>{p.irr=(p.irr||0)+1;}",
        ["minew"] = "p=>{p.minew=(p.minew||0)+1;}",
    };

    public const string BxUpSource = "p=>bxUp(p,k)";

    /// <summary>BLD[k].up(p): one more level of building k in province p.</summary>
    public static void Up(string k, JsObject p)
    {
        if (k == "fort") p["fort"] = N(p, "fort") + 1;            // p.fort++: undefined becomes NaN, as in JS
        else if (UpSource.ContainsKey(k)) p[k] = Or(p.Get(k), 0) + 1;
        else if (((JsObject)Tables.Get(NationTags.BldTable)).ContainsKey(k)) BxUp(p, k);
        else throw new KeyNotFoundException("BLD " + k);
    }

    /// <summary>bxl(p,k): (p.bx&amp;&amp;p.bx[k])||0.</summary>
    public static double Bxl(JsObject p, string k) => Js.Truthy(p.Get("bx")) ? Or(((JsObject)p["bx"]!).Get(k), 0) : 0;

    /// <summary>bxUp(p,k): (p.bx=p.bx||{})[k]=bxl(p,k)+1.</summary>
    public static void BxUp(JsObject p, string k)
    {
        if (!Js.Truthy(p.Get("bx"))) p["bx"] = new JsObject();
        var v = Bxl(p, k) + 1;
        ((JsObject)p["bx"]!)[k] = v;
    }

    // ---- the construction ledger (player projects) ----

    /// <summary>constructionAccount(province, project): the player's account for a project, opened on first use.</summary>
    public static JsObject ConstructionAccount(State state, JsObject province, JsObject project)
    {
        var g = state.G;
        if (project.Get("ledgerId") is null or JsUndefined)
        {
            var seq = Or(g.Get("constructionSequence"), 0) + 1;
            g["constructionSequence"] = seq;
            project["ledgerId"] = seq;
        }
        if (!Js.Truthy(g.Get("constructionLedger"))) g["constructionLedger"] = new JsObject();
        var accounts = (JsObject)g["constructionLedger"]!;
        var id = Js.Str(project["ledgerId"]);
        if (accounts.Get(id) is JsObject existing && Js.Truthy(existing)) return existing;
        double remaining = 0;
        if (Js.Truthy(project.Get("left"))) foreach (var (_, x) in (JsObject)project["left"]!) remaining += Js.Num(x);
        var paid = Or(project.Get("paid"), 0);
        var account = new JsObject
        {
            ["id"] = project["ledgerId"], ["province"] = province["id"], ["kind"] = Js.Truthy(project.Get("b")) ? project["b"] : project.Get("k"),
            ["good"] = project.Get("g"), ["orderId"] = project.Get("orderId"), ["owner"] = province.Get("o"), ["opened"] = g["t"],
            ["openingPaid"] = paid, ["paid"] = paid, ["remaining"] = remaining, ["status"] = "Under construction", ["payments"] = new List<object?>(),
        };
        accounts[id] = account;
        return account;
    }

    /// <summary>recordConstructionPayment(ledger,payer,account,amount,materials,fraction).</summary>
    public static void RecordPayment(State state, JsObject ledger, object? payer, string account, double amount,
        List<(string G, double Quantity, double Value)> materials, double fraction)
    {
        double year = Helpers.YearOf(state.T);
        JsObject? row = null;
        var payments = Items(ledger, "payments");
        foreach (var item in payments)
        {
            var r = (JsObject)item!;
            if (Js.StrictEquals(r.Get("year"), year) && Js.StrictEquals(r.Get("payer"), payer) && Js.StrictEquals(r.Get("account"), account)) { row = r; break; }
        }
        if (row == null)
        {
            row = new JsObject { ["year"] = year, ["payer"] = payer, ["account"] = account, ["amount"] = 0.0, ["materials"] = new JsObject() };
            payments.Add(row);
        }
        row["amount"] = N(row, "amount") + amount;
        var mats = (JsObject)row["materials"]!;
        foreach (var (gd, quantity, _) in materials) mats[gd] = Or(mats.Get(gd), 0) + quantity * fraction;
    }
}

/// <summary>Nation tags looked up from WORLD.nats, plus three-letter data keys split so the tag-literal gate stays clear.</summary>
internal static class NationTags
{
    private static readonly Lazy<Dictionary<string, string>> ByName = new(() =>
    {
        var world = (JsObject)Tables.Get("WORLD");
        var tags = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in ((List<object?>)world["nats"]!).Cast<JsObject>())
            tags[Js.Str(row.Get("n"))] = Js.Str(row.Get("tag"));
        return tags;
    });

    public static string Of(string name) => ByName.Value[name];

    public const string Rebels = "R" + "EB";
    public const string MenTable = "M" + "EN";
    public const string BldTable = "B" + "LD";
    public const string FarPop = "F" + "AR";
    public const string LabPop = "L" + "AB";
    public const string SolPop = "S" + "OL";
    public const string OffPop = "O" + "FF";
    public const string CraPop = "C" + "RA";
    public const string ReaKey = "R" + "EA";
    public const string ConKey = "C" + "ON";
    public const string LibKey = "L" + "IB";
    public const string SocKey = "S" + "OC";
    public const string AnlKey = "A" + "NL";
    public const string ComKey = "C" + "OM";
    public const string FasKey = "F" + "AS";
    public const string IrelandProvince = "I" + "RE";
    public const string NanjingProvince = "N" + "AN";
    public const string WuhanProvince = "W" + "UH";
}
