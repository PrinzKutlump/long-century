#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>Household, workforce, culture and migration functions from src/society.js.</summary>
public static class Society
{
    private const double FactoryWork = 10;
    private const double ClerkLiteracy = .25;
    private static readonly HashSet<string> FrontierProvinces = new(StringComparer.Ordinal)
    {
        "SYD", "TOR", "QUE", "CPT", "NZL", "WAU", "OMS", "IRK", "ORE", "PLN", "ORG", "RUP", "PAT", "SFO", "CHH",
    };
    private static readonly string[] Flows = ["inc", "_tax", "_spent"];
    private static string S(JsObject o, string k) => Js.Str(o.Get(k));
    private static double N(JsObject o, string k) => Js.Num(o.Get(k));
    private static double Z(JsObject? o, string k) => Js.Or0(o?.Get(k));
    private static bool Has(JsObject o, string k) => Js.Truthy(o.Get(k));
    private static JsObject Obj(JsObject o, string k) => (JsObject)o.Get(k)!;
    private static List<object?> List(JsObject o, string k) => (List<object?>)o.Get(k)!;
    private static IEnumerable<JsObject> Pops(JsObject p) => List(p, "pops").Cast<JsObject>();
    private static JsObject Table(string name) => (JsObject)Tables.Get(name);
    private static readonly string[] Ideologies = Tables.List("IK").Cast<string>().ToArray();
    private static readonly string[] PopTypes = Tables.List("PTK").Cast<string>().ToArray();
    private static readonly Dictionary<string, int> PopTypeIndex = PopTypes
        .Select((type, index) => (type, index)).ToDictionary(x => x.type, x => x.index, StringComparer.Ordinal);
    private static readonly int TypeCra = Array.IndexOf(PopTypes, "CRA"), TypeClk = Array.IndexOf(PopTypes, "CLK");
    private static readonly int TypeLab = Array.IndexOf(PopTypes, "LAB"), TypeFar = Array.IndexOf(PopTypes, "FAR");
    private static readonly int TypeArt = Array.IndexOf(PopTypes, "ART"), TypeCle = Array.IndexOf(PopTypes, "CLE");
    private static readonly int TypeBur = Array.IndexOf(PopTypes, "BUR"), TypeCap = Array.IndexOf(PopTypes, "CAP");
    private static readonly int TypeSol = Array.IndexOf(PopTypes, "SOL"), TypeOff = Array.IndexOf(PopTypes, "OFF");
    private static readonly Dictionary<string, (double Stratum, double Lit)> Facts = BuildFacts();
    private static double Stratum(JsObject q) => Facts[S(q, "t")].Stratum;
    private static double Levels(JsObject p) => Helpers.Sum(List(p, "factories").Cast<JsObject>(), f => N(f, "lv"));

    private static Dictionary<string, (double Stratum, double Lit)> BuildFacts()
    {
        var map = new Dictionary<string, (double Stratum, double Lit)>(StringComparer.Ordinal);
        var lit = (JsObject)Tables.Get("LITM");
        foreach (var (type, row) in (JsObject)Tables.Get("PTYPES"))
            map[type] = (N((JsObject)row!, "s"), Js.Num(lit.Get(type)));
        return map;
    }

    public static void AcceptCultures(State s)
    {
        foreach (var (tag, value) in s.Nations)
        {
            var c = (JsObject)value!;
            if (!Has(c, "alive") || !Has(c, "civ")) continue;
            var cap = S(c, "cap");
            var seen = new HashSet<string>(StringComparer.Ordinal) { cap };
            var ordered = new List<string> { cap };
            var stack = new Stack<string>();
            stack.Push(cap);
            while (stack.TryPop(out var id))
            {
                if (!World.Map.Adj.TryGetValue(id, out var adjacent)) continue;
                foreach (var next in adjacent)
                {
                    if (Helpers.P(s, next)?.Get("o") as string != tag || !seen.Add(next)) continue;
                    ordered.Add(next);
                    stack.Push(next);
                }
            }

            var counts = new JsObject();
            double total = 0;
            foreach (var id in ordered)
            {
                if (Helpers.P(s, id) is not JsObject p || p.Get("o") as string != tag) continue;
                foreach (var q in Pops(p))
                {
                    var culture = S(q, "c");
                    counts[culture] = Z(counts, culture) + N(q, "n");
                    total += N(q, "n");
                }
            }
            if (total <= 0) continue;
            string? best = null;
            double bestShare = 0;
            foreach (var (culture, number) in counts)
            {
                var share = Js.Num(number) / total;
                if (Investment.Accepted(c, culture) || share < .06 || share <= bestShare) continue;
                best = culture;
                bestShare = share;
            }
            if (best == null) continue;
            List(c, "acc").Add(best);
            if (tag == s.Player)
                Money.Msg(s, "politics", "Your government now treats the " + best + " people as full citizens; they are a sizeable part of the nation.");
        }
    }

    internal static JsObject FindOrCreatePop(JsObject p, JsObject source, string type, bool copyLivingConditions = false)
    {
        var culture = S(source, "c");
        var existing = Pops(p).FirstOrDefault(q => S(q, "t") == type && S(q, "c") == culture);
        if (existing != null) return existing;
        var ideology = new JsObject();
        foreach (var (key, value) in Obj(source, "id")) ideology[key] = value;
        var lit = N(source, "lit");
        var group = new JsObject
        {
            ["t"] = type, ["c"] = culture, ["n"] = 0.0, ["lit"] = lit, ["mil"] = 1.0,
            ["con"] = Helpers.Clamp(lit * 4, 0, 10), ["cash"] = 0.0, ["inc"] = 0.0,
            ["ld"] = 1.0, ["ed"] = .5, ["xd"] = .1, ["job"] = 1.0, ["id"] = ideology,
        };
        if (copyLivingConditions)
            foreach (var key in new[] { "mil", "con", "ld", "ed", "xd" }) group[key] = source.Get(key);
        List(p, "pops").Add(group);
        return group;
    }

    public static double MoveTo(JsObject province, JsObject source, string type, double amount)
    {
        amount = Math.Min(amount, N(source, "n") * .3);
        if (amount < .05) return 0;
        var target = FindOrCreatePop(province, source, type, copyLivingConditions: true);
        var weight = amount / (N(target, "n") + amount);
        foreach (var key in new[] { "lit", "mil", "con" }) target[key] = N(target, key) * (1 - weight) + N(source, key) * weight;
        var ideology = Obj(target, "id");
        var sourceIdeology = Obj(source, "id");
        foreach (var key in ideology.Keys)
            ideology[key] = N(ideology, key) * (1 - weight) + Z(sourceIdeology, key) * weight;
        var share = amount / N(source, "n");
        var cash = N(source, "cash") * share;
        target["cash"] = N(target, "cash") + cash;
        source["cash"] = N(source, "cash") - cash;
        foreach (var key in Flows)
        {
            var transfer = Z(source, key) * share;
            target[key] = Z(target, key) + transfer;
            source[key] = Z(source, key) - transfer;
        }
        target["n"] = N(target, "n") + amount;
        source["n"] = N(source, "n") - amount;
        return amount;
    }

    private static void Shift(JsObject p, string from, string to, double amount, double minLiteracy = 0)
    {
        if (amount <= 0) return;
        var source = new List<JsObject>();
        double total = 0;
        foreach (var q in Pops(p))
        {
            if (S(q, "t") != from || (minLiteracy != 0 && N(q, "lit") < minLiteracy)) continue;
            source.Add(q);
            total += N(q, "n");
        }
        if (total <= 0) return;
        amount = Math.Min(amount, total * .04);
        foreach (var q in source) MoveTo(p, q, to, amount * N(q, "n") / total);
    }

    private static double PerHead(JsObject p, string type)
    {
        double income = 0, people = 0;
        foreach (var q in Pops(p))
        {
            if (S(q, "t") != type) continue;
            income += N(q, "inc");
            people += N(q, "n");
        }
        return people > 0 ? income / people : 0;
    }

    private static double[] PopCounts(JsObject p)
    {
        var counts = new double[PopTypes.Length];
        foreach (var group in PopGroups.Of(p)) counts[PopTypeIndex[group.Type]] += group.Size;
        return counts;
    }

    private static double CountType(JsObject p, string type) =>
        PopGroups.ByType(p).TryGetValue(type, out var total) ? total : 0;

    private static (double First, double Second) PerHead2(JsObject p, string first, string second)
    {
        double firstIncome = 0, firstPeople = 0, secondIncome = 0, secondPeople = 0;
        foreach (var q in Pops(p))
        {
            var type = S(q, "t");
            if (type == first)
            {
                firstIncome += N(q, "inc");
                firstPeople += N(q, "n");
            }
            else if (type == second)
            {
                secondIncome += N(q, "inc");
                secondPeople += N(q, "n");
            }
        }
        return (firstPeople > 0 ? firstIncome / firstPeople : 0, secondPeople > 0 ? secondIncome / secondPeople : 0);
    }

    public static double Literacy(State s, JsObject country) =>
        Literacy(Helpers.ProvsOf(s, S(country, "tag")));

    private static double Literacy(List<JsObject> provs)
    {
        double total = 0, people = 0;
        foreach (var p in provs)
        foreach (var q in Pops(p))
        {
            total += N(q, "lit") * N(q, "n");
            people += N(q, "n");
        }
        return Js.Truthy(people) ? total / people : 0;
    }

    private static readonly int Rea = Array.IndexOf(Ideologies, "REA");
    private static readonly int Con = Array.IndexOf(Ideologies, "CON");
    private static readonly int Lib = Array.IndexOf(Ideologies, "LIB");
    private static readonly int Soc = Array.IndexOf(Ideologies, "SOC");
    private static readonly int Anl = Array.IndexOf(Ideologies, "ANL");
    private static readonly int Com = Array.IndexOf(Ideologies, "COM");
    private static readonly int Fas = Array.IndexOf(Ideologies, "FAS");

    /// <summary>ideoTarget: the target ideology shares, in IK order (src/society.js line 19).</summary>
    private static double[] Ideology(State s, JsObject c, string type, double stratum, bool accepted,
        double lit, double con, double mil, double ed, double ld)
    {
        var year = Helpers.YearOf(s.T);
        var w = new double[Ideologies.Length];
        w[Rea] = .2;
        w[Con] = .4;
        w[Lib] = .15;
        void Add(int key, double amount) => w[key] += amount;
        if (stratum == 2)
        {
            Add(Con, .3);
            Add(Rea, .15);
            if (type is "CAP") Add(Lib, .4);
        }
        if (stratum == 1)
        {
            Add(Lib, .3 * lit);
            Add(Con, .1);
        }
        if (stratum == 0)
        {
            Add(Rea, (1 - lit) * .3);
            Add(Con, .2);
        }
        if (!accepted)
        {
            Add(Lib, .3);
            Add(Con, -.15);
        }
        if (S(c, "ideo") is "REA" && con > 4) Add(Lib, .2);
        var pain = (1 - ld) + (1 - ed) * .4;
        if (year >= 1848)
        {
            Add(Soc, (stratum == 0 ? .25 : .08) * (con / 5) + (type is "CRA" ? .2 : 0) + pain * .3 * (stratum == 0 ? 1 : 0));
            Add(Anl, stratum == 1 ? .05 * (con / 5) : 0);
        }
        if (year >= 1875 && stratum == 0)
            Add(Com, (con / 10) * (mil / 6) * (type is "CRA" or "LAB" ? .6 : .25));
        if (year >= 1905) Add(Fas, (mil / 10) * (stratum == 1 ? .35 : .15) + (N(c, "we") > 40 ? .1 : 0));
        if (Js.StrictEquals(c.Get("civ"), 0.0) && year < 1880)
        {
            w[Soc] *= .2;
            w[Com] *= .1;
            w[Lib] *= .5;
        }
        double total = 0;
        for (var i = 0; i < w.Length; i++)
        {
            w[i] = Math.Max(0, w[i]);
            total += w[i];
        }
        for (var i = 0; i < w.Length; i++) w[i] /= total;
        return w;
    }

    public static void Month(State s)
    {
        foreach (var (tag, value) in s.Nations)
        {
            var c = (JsObject)value!;
            if (!Has(c, "alive")) continue;
            var reforms = Obj(c, "reforms");
            var provs = Helpers.ProvsOf(s, tag);
            Obj(c, "stat")["lit"] = Literacy(provs);
            var growth = (Has(c, "civ") ? .0003 : .00012) + Techs.TechFx(c, "growth") + Z(reforms, "health") * .00004;
            var military = Techs.TechFx(c, "mil");
            var satisfaction = (N(reforms, "vote") + N(reforms, "press") + N(reforms, "meet") + N(reforms, "unions") + N(reforms, "parties")) * .12;
            satisfaction += (Z(reforms, "wage") + Z(reforms, "hours") + Z(reforms, "safety") + Z(reforms, "unemp")
                + Z(reforms, "pension") + Z(reforms, "health")) * .06;
            var frontierCountry = ((JsSet)Tables.Get("FRONTIER_C")).Contains(tag);
            var acceptedCultures = new HashSet<string>(StringComparer.Ordinal) { S(c, "cul") };
            foreach (var culture in List(c, "acc"))
                if (culture is string name) acceptedCultures.Add(name);
            foreach (var p in provs)
            {
                GrowProvince(s, c, p, reforms, growth, military, satisfaction, frontierCountry, acceptedCultures);
                Jobs(s, c, p);
            }
            if (N(reforms, "slavery") >= 2)
                foreach (var p in provs)
                foreach (var q in Pops(p).Where(x => S(x, "t") is "SLA").ToArray())
                    MoveTo(p, q, "FAR", N(q, "n") * .3);
            if (s.T % 3 == 0) Migrate(s, c);
        }
        if (s.T % 3 == 0) Emigrate(s);
        foreach (var p in s.PList)
        {
            var groups = new List<object?>();
            double people = 0;
            foreach (var q in Pops(p))
            {
                var amount = N(q, "n");
                if (amount < .05) continue;
                groups.Add(q);
                people += amount;
            }
            p["pops"] = groups;
            p["pop"] = people;
        }
    }

    public static double InfluenzaGrowthPenalty(State s, JsObject p) =>
        s.T < Z(s.G, "influenzaUntil") ? .0014 / (1 + .35 * Z(p, "hosp")) : 0;

    private static void GrowProvince(State s, JsObject c, JsObject p, JsObject rf, double growth, double military,
        double satisfaction, bool frontierCountry, HashSet<string> acceptedCultures)
    {
        var bx = p.Get("bx") as JsObject;
        var court = Z(bx, "court");
        if (Js.Truthy(court) && N(p, "un") > 0) p["un"] = Math.Max(0, N(p, "un") - 2 * court);
        var flu = InfluenzaGrowthPenalty(s, p);
        var clergy = CountType(p, "CLE") / Math.Max(1, N(p, "pop"));
        var silo = Z(bx, "silo");
        var water = Z(bx, "water");
        var police = Z(bx, "police");
        var worship = Z(bx, "worship");
        var press = Z(bx, "press");
        var hospital = Z(p, "hosp");
        var education = N(MoneyRules.Spending(s, c), "edu");
        var litTarget = Helpers.Clamp(N(c, "lit") + (education - .5) * .15 + Z(rf, "school") * .1 + Techs.TechFx(c, "lit") * .45
            + Math.Min(1.3, clergy / .02) * .08 + Z(p, "uni") * .05 + Z(bx, "school") * .03, 0, .97) / .9;
        var frontier = frontierCountry || FrontierProvinces.Contains(S(p, "id"));
        var baseline = Has(p, "_pop0") ? N(p, "_pop0") : N(p, "pop");
        if (frontier)
        {
            p["_pop0"] = baseline;
            if (N(p, "pop") < baseline * 8) p["farmCap"] = N(p, "farmCap") * 1.0016;
        }

        var pressLaw = N(rf, "press");
        var warExhaustion = N(c, "we");
        var unemployment = N(p, "un") / 100;
        var modernEducation = c.Get("modRef") is List<object?> reforms && reforms.Contains("d1");
        var regime = S(c, "ideo");
        var citizenship = S(c, "cit") switch { "culture" => 2.5, "limited" => 1.2, _ => .4 };
        var id = S(p, "id");
        var idCycle = id.Length >= 2 && (s.T + id[1]) % 4 == 0;
        foreach (var q in Pops(p))
        {
            var type = S(q, "t");
            var facts = Facts[type];
            var stratum = facts.Stratum;
            var acc = acceptedCultures.Contains(S(q, "c")) ? 0 : 1;
            var ldRaw = N(q, "ld");
            var ld = ldRaw;
            if (Js.Truthy(silo) && ld < .8) ld = Math.Min(.8, ld + .12 * silo);
            var frontierGrowth = frontier && N(p, "pop") < baseline * 8 ? .0014 : 0;
            var g = growth + hospital * .00015 + water * .0002 + (ld - .85) * .002 - (ld < .6 ? (.6 - ld) * .01 : 0) + frontierGrowth;
            g -= flu;
            if (type is "SLA") g -= .0003;
            q["n"] = N(q, "n") * (1 + Helpers.Clamp(g, -.006, .0025));
            var litBefore = N(q, "lit");
            var literacy = Math.Min(.98, litTarget * facts.Lit * (acc == 1 ? .7 : 1));
            var litAfter = litBefore + (literacy - litBefore) * .004 * (modernEducation ? 1.5 : 1);
            q["lit"] = litAfter;
            var ed = N(q, "ed");
            var consciousness = Helpers.Clamp(litAfter * 6 + (pressLaw == 2 ? 1 : pressLaw == 0 ? -.5 : 0)
                + (1 - ed) * 1.5 * (stratum > 0 ? 1 : 0) + acc * 1.5 + (warExhaustion > 30 ? 1 : 0) + press * .6 + police * .1, 0, 10);
            var conBefore = N(q, "con");
            var conAfter = conBefore + (consciousness - conBefore) * .03;
            q["con"] = conAfter;
            var current = Obj(q, "id");
            var mismatch = 1 - Z(current, regime);
            var militancy = Helpers.Clamp((1 - ld) * 7 + (1 - ed) * (stratum == 0 ? .8 : 1.6) + warExhaustion / 25
                + acc * citizenship + mismatch * 1.2 + conAfter * .15 - satisfaction + military * 3 + unemployment * 2
                + (type is "SLA" ? 2 : 0) - hospital * .4 - water * .2 - police * .35 - worship * (acc == 1 ? .15 : .3) + MoneyRules.TaxAnger(c, type, stratum), 0, 10);
            var milBefore = N(q, "mil");
            var milAfter = milBefore + (militancy - milBefore) * .04;
            q["mil"] = milAfter;
            if (!idCycle) continue;
            var target = Ideology(s, c, type, stratum, acc == 0, litAfter, conAfter, milAfter, ed, ldRaw);
            for (var i = 0; i < Ideologies.Length; i++)
            {
                var key = Ideologies[i];
                current[key] = Turn.HouseholdPrecision(N(current, key) * .94 + target[i] * .06);
            }
        }
    }

    public static void Jobs(State s, JsObject c, JsObject p)
    {
        var n = PopCounts(p);
        var pop = Math.Max(1, N(p, "pop"));
        var civilized = Has(c, "civ");
        var policy = MoneyRules.Spending(s, c);
        double craft = 0, clerks = 0, levels = 0;
        foreach (var item in List(p, "factories"))
        {
            var factoryLevel = N((JsObject)item!, "lv");
            levels += factoryLevel;
            craft += factoryLevel * FactoryWork * .9;
            clerks += factoryLevel * FactoryWork * .1;
        }
        var workers = n[TypeCra];
        var clerkCount = n[TypeClk];
        var mine = Has(p, "mine");
        if (Js.StrictEquals(p.Get("ctl"), p.Get("o")))
        {
            var vacancies = craft - workers;
            if (vacancies > 0)
            {
                Shift(p, "FAR", "CRA", vacancies * .08);
                var remaining = craft - CountType(p, "CRA");
                var (artisanPay, craftPay) = PerHead2(p, "ART", "CRA");
                if (artisanPay < craftPay) Shift(p, "ART", "CRA", remaining * .04);
            }
            else Shift(p, "CRA", mine ? "LAB" : "FAR", -vacancies * .05);
            if (clerks > clerkCount) Shift(p, "ART", "CLK", (clerks - clerkCount) * .08, ClerkLiteracy);
            else Shift(p, "CLK", "ART", (clerkCount - clerks) * .05);
        }
        else
        {
            if (workers < craft * .98)
            {
                Shift(p, "FAR", "CRA", (craft - workers) * .08);
                var (artisanPay, craftPay) = PerHead2(p, "ART", "CRA");
                if (artisanPay < craftPay) Shift(p, "ART", "CRA", (craft - workers) * .04);
            }
            else if (workers > craft * 1.08) Shift(p, "CRA", mine ? "LAB" : "FAR", (workers - craft) * .05);
            if (clerkCount < clerks) Shift(p, "ART", "CLK", (clerks - clerkCount) * .08, .2);
            else if (clerkCount > clerks * 1.2) Shift(p, "CLK", "ART", (clerkCount - clerks) * .05);
        }

        var labour = n[TypeLab];
        if (mine)
        {
            var good = S(p, "mine");
            var (farmerIncome, mineIncome) = PerHead2(p, "FAR", "LAB");
            var price = N(Obj(s.G, "price"), good) / N(Obj(Table("GOODS"), good), "p");
            if (mineIncome > farmerIncome * 1.12 && price > .85) Shift(p, "FAR", "LAB", n[TypeFar] * .008);
            else if (farmerIncome > mineIncome * 1.12 || price < .7)
                Shift(p, "LAB", "FAR", labour * (price < .7 ? .012 : .003));
            var capacity = N(p, "mineCap");
            if (labour > capacity) p["mineCap"] = capacity + (labour - capacity) * .02;
            else if (labour < capacity * .9) p["mineCap"] = capacity - (capacity - labour) * .01;
        }
        else if (labour > pop * .03) Shift(p, "LAB", "FAR", labour * .01);

        var (artisanIncome, farmIncome) = PerHead2(p, "ART", "FAR");
        if (artisanIncome > farmIncome * 2.2 && n[TypeArt] < pop * .12) Shift(p, "FAR", "ART", n[TypeFar] * .0008);
        else if (artisanIncome < farmIncome * 1.1) Shift(p, "ART", "FAR", n[TypeArt] * .006);
        var clergy = pop * (civilized ? .02 : .012) * (.5 + .5 * N(policy, "edu"));
        if (n[TypeCle] < clergy) Shift(p, "FAR", "CLE", (clergy - n[TypeCle]) * .01, .15);
        else if (n[TypeCle] > clergy * 1.15) Shift(p, "CLE", "ART", (n[TypeCle] - clergy) * .02);
        var bureaucrats = pop * (civilized ? .011 : .007) * (.5 + .5 * N(policy, "adm"));
        if (n[TypeBur] < bureaucrats) Shift(p, "ART", "BUR", (bureaucrats - n[TypeBur]) * .01, .25);
        else if (n[TypeBur] > bureaucrats * 1.15) Shift(p, "BUR", "ART", (n[TypeBur] - bureaucrats) * .02);
        var capitalists = pop * (civilized ? .004 + levels * .0004 : .001);
        if (n[TypeCap] < capitalists && N(Obj(Table("ECON"), S(c, "econ")), "cap") > 0)
            Shift(p, "ART", "CAP", (capitalists - n[TypeCap]) * .01, .3);
        var soldiers = Z(c, "_men") * 1.08 * N(p, "pop") / Math.Max(1, Z(Obj(c, "stat"), "pop"));
        if (n[TypeSol] < soldiers) Shift(p, "FAR", "SOL", (soldiers - n[TypeSol]) * .2);
        else if (n[TypeSol] > soldiers * 1.1) Shift(p, "SOL", "FAR", (n[TypeSol] - soldiers) * .2);
        var officers = soldiers * .06;
        if (n[TypeOff] < officers) Shift(p, "ART", "OFF", (officers - n[TypeOff]) * .05, .2);
    }

    private static bool CanMigrate(JsObject group) =>
        Stratum(group) == 0 && S(group, "t") is not ("SOL" or "SLA");

    public static void Migrate(State s, JsObject country)
    {
        var tag = S(country, "tag");
        var eligible = Helpers.ProvsOf(s, tag).Where(p => List(p, "pops").Count > 0 && Js.StrictEquals(p.Get("ctl"), p.Get("o"))).ToArray();
        foreach (var p in eligible)
        {
            var (farmPay, craftPay) = PerHead2(p, "FAR", "CRA");
            var score = (farmPay + craftPay * .5) * 1.25;
            JsObject? best = null;
            foreach (var id in World.Map.Adj[S(p, "id")])
            {
                if (Helpers.P(s, id) is not JsObject candidate || candidate.Get("o") as string != tag || List(candidate, "pops").Count == 0) continue;
                var (candidateFarm, candidateCraft) = PerHead2(candidate, "FAR", "CRA");
                var value = candidateFarm + candidateCraft * .5
                    + (Levels(candidate) * FactoryWork > CountType(candidate, "CRA") ? score * .2 : 0);
                if (value <= score) continue;
                score = value;
                best = candidate;
            }
            if (best == null) continue;
            foreach (var q in Pops(p))
            {
                if (!CanMigrate(q)) continue;
                var amount = N(q, "n") * .002;
                if (amount < .05) continue;
                var type = S(q, "t");
                var dest = FindOrCreatePop(best, q, type is "LAB" && !Has(best, "mine") ? "FAR" : type);
                dest["n"] = N(dest, "n") + amount;
                q["n"] = N(q, "n") - amount;
            }
        }
    }

    public static void Emigrate(State s)
    {
        var destinations = new List<JsObject>();
        var hosts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in Tables.List("EMIG_DEST").Cast<List<object?>>())
        {
            var tag = (string)row[0]!;
            hosts.Add(tag);
            if (Helpers.C(s, tag) is not JsObject country || !Has(country, "alive")) continue;
            foreach (var id in ((List<object?>)row[1]!).Cast<string>())
                if (Helpers.P(s, id) is JsObject p && p.Get("o") as string == tag) destinations.Add(p);
        }
        if (destinations.Count == 0) return;
        if (s.G.Get("gwDone") is JsObject done && Has(done, "liberty") && Helpers.P(s, "NYC") is JsObject nyc && Has(nyc, "o"))
            for (var i = 0; i < 4; i++) destinations.Add(nyc);

        var departures = new List<(JsObject Province, JsObject Group, double Amount)>();
        foreach (var p in s.PList)
        {
            if (!Has(p, "o") || hosts.Contains(S(p, "o"))) continue;
            var c = Helpers.C(s, S(p, "o"))!;
            foreach (var q in Pops(p))
            {
                if (!CanMigrate(q)) continue;
                var ld = N(q, "ld");
                var ed = N(q, "ed");
                var push = (ld < .75 ? (.75 - ld) * 2 : 0) + (ed < .35 ? (.35 - ed) * 1.2 : 0)
                    + (Investment.Accepted(c, q.Get("c")) ? 0 : .3) + N(q, "mil") / 20;
                if (push < .15) continue;
                var rate = .0009 * push * (Has(c, "civ") ? 1 : .25) * (Helpers.YearOf(s.T) > 1880 ? 1.6 : 1);
                var amount = N(q, "n") * rate;
                if (amount < .1) continue;
                q["n"] = N(q, "n") - amount;
                departures.Add((p, q, amount));
            }
        }
        foreach (var (p, q, amount) in departures)
        {
            var d = Helpers.Pick(s, destinations);
            var type = List(d, "factories").Count > 0 && Helpers.Rng(s) < .4 ? "CRA" : "FAR";
            var dest = FindOrCreatePop(d, q, type);
            dest["n"] = N(dest, "n") + amount;
            p["emigrantFlow"] = Z(p, "emigrantFlow") + amount;
            d["immigrantFlow"] = Z(d, "immigrantFlow") + amount;
            var stat = Obj(Helpers.C(s, S(d, "o"))!, "stat");
            stat["immig"] = Z(stat, "immig") + amount;
        }
    }

    public static JsObject Households(JsObject p)
    {
        var n = PopCounts(p);
        var capacity = Levels(p) * FactoryWork;
        return new JsObject
        {
            ["population"] = Helpers.Sum(Pops(p), q => N(q, "n")),
            ["subsistence"] = n[TypeFar],
            ["craft"] = n[TypeCra],
            ["clerks"] = n[TypeClk],
            ["craftVacancies"] = Math.Max(0, capacity * .9 - n[TypeCra]),
            ["clerkVacancies"] = Math.Max(0, capacity * .1 - n[TypeClk]),
            ["qualifiedArtisans"] = Helpers.Sum(Pops(p), q => S(q, "t") is "ART" && N(q, "lit") >= ClerkLiteracy ? N(q, "n") : 0),
            ["income"] = Helpers.Sum(Pops(p), q => Z(q, "inc")),
            ["tax"] = Helpers.Sum(Pops(p), q => Z(q, "_tax")),
            ["spending"] = Helpers.Sum(Pops(p), q => Z(q, "_spent")),
        };
    }
}
