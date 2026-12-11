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
    private static double Stratum(JsObject q) => N(Obj(Table("PTYPES"), S(q, "t")), "s");
    private static double Levels(JsObject p) => Helpers.Sum(List(p, "factories").Cast<JsObject>(), f => N(f, "lv"));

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
        foreach (var key in ideology.Select(pair => pair.Key).ToArray())
            ideology[key] = N(ideology, key) * (1 - weight) + Z(Obj(source, "id"), key) * weight;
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
        var source = Pops(p).Where(q => S(q, "t") == from && (minLiteracy == 0 || N(q, "lit") >= minLiteracy)).ToArray();
        var total = Helpers.Sum(source, q => N(q, "n"));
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

    public static double Literacy(State s, JsObject country)
    {
        double total = 0, people = 0;
        foreach (var p in Helpers.ProvsOf(s, S(country, "tag")))
        foreach (var q in Pops(p))
        {
            total += N(q, "lit") * N(q, "n");
            people += N(q, "n");
        }
        return Js.Truthy(people) ? total / people : 0;
    }

    private static JsObject Ideology(State s, JsObject c, JsObject q)
    {
        var stratum = Stratum(q);
        var type = S(q, "t");
        var year = Helpers.YearOf(s.T);
        var accepted = Investment.Accepted(c, q.Get("c"));
        var w = new JsObject { ["REA"] = .2, ["CON"] = .4, ["LIB"] = .15, ["SOC"] = 0.0, ["ANL"] = 0.0, ["COM"] = 0.0, ["FAS"] = 0.0 };
        void Add(string key, double amount) => w[key] = N(w, key) + amount;
        if (stratum == 2)
        {
            Add("CON", .3);
            Add("REA", .15);
            if (type == "CAP") Add("LIB", .4);
        }
        if (stratum == 1)
        {
            Add("LIB", .3 * N(q, "lit"));
            Add("CON", .1);
        }
        if (stratum == 0)
        {
            Add("REA", (1 - N(q, "lit")) * .3);
            Add("CON", .2);
        }
        if (!accepted)
        {
            Add("LIB", .3);
            Add("CON", -.15);
        }
        if (S(c, "ideo") == "REA" && N(q, "con") > 4) Add("LIB", .2);
        var pain = (1 - N(q, "ld")) + (1 - N(q, "ed")) * .4;
        if (year >= 1848)
        {
            Add("SOC", (stratum == 0 ? .25 : .08) * (N(q, "con") / 5) + (type == "CRA" ? .2 : 0) + pain * .3 * (stratum == 0 ? 1 : 0));
            Add("ANL", stratum == 1 ? .05 * (N(q, "con") / 5) : 0);
        }
        if (year >= 1875 && stratum == 0)
            Add("COM", (N(q, "con") / 10) * (N(q, "mil") / 6) * (type is "CRA" or "LAB" ? .6 : .25));
        if (year >= 1905) Add("FAS", (N(q, "mil") / 10) * (stratum == 1 ? .35 : .15) + (N(c, "we") > 40 ? .1 : 0));
        if (Js.StrictEquals(c.Get("civ"), 0.0) && year < 1880)
        {
            w["SOC"] = N(w, "SOC") * .2;
            w["COM"] = N(w, "COM") * .1;
            w["LIB"] = N(w, "LIB") * .5;
        }
        var keys = Tables.List("IK").Cast<string>();
        double total = 0;
        foreach (var key in keys)
        {
            w[key] = Math.Max(0, N(w, key));
            total += N(w, key);
        }
        foreach (var key in keys) w[key] = N(w, key) / total;
        return w;
    }

    public static void Month(State s)
    {
        foreach (var (tag, value) in s.Nations)
        {
            var c = (JsObject)value!;
            if (!Has(c, "alive")) continue;
            var reforms = Obj(c, "reforms");
            Obj(c, "stat")["lit"] = Literacy(s, c);
            var growth = (Has(c, "civ") ? .0003 : .00012) + Techs.TechFx(c, "growth") + Z(reforms, "health") * .00004;
            var military = Techs.TechFx(c, "mil");
            var satisfaction = (N(reforms, "vote") + N(reforms, "press") + N(reforms, "meet") + N(reforms, "unions") + N(reforms, "parties")) * .12;
            satisfaction += (Z(reforms, "wage") + Z(reforms, "hours") + Z(reforms, "safety") + Z(reforms, "unemp")
                + Z(reforms, "pension") + Z(reforms, "health")) * .06;
            foreach (var p in Helpers.ProvsOf(s, tag))
            {
                GrowProvince(s, c, p, reforms, growth, military, satisfaction);
                Jobs(s, c, p);
            }
            if (N(reforms, "slavery") >= 2)
                foreach (var p in Helpers.ProvsOf(s, tag))
                foreach (var q in Pops(p).Where(x => S(x, "t") == "SLA").ToArray())
                    MoveTo(p, q, "FAR", N(q, "n") * .3);
            if (s.T % 3 == 0) Migrate(s, c);
        }
        if (s.T % 3 == 0) Emigrate(s);
        foreach (var p in s.PList)
        {
            var groups = Pops(p).Where(q => N(q, "n") >= .05).ToArray();
            p["pops"] = groups.Cast<object?>().ToList();
            p["pop"] = Helpers.Sum(groups, q => N(q, "n"));
        }
    }

    public static double InfluenzaGrowthPenalty(State s, JsObject p) =>
        s.T < Z(s.G, "influenzaUntil") ? .0014 / (1 + .35 * Z(p, "hosp")) : 0;

    private static void GrowProvince(State s, JsObject c, JsObject p, JsObject rf, double growth, double military, double satisfaction)
    {
        var bx = p.Get("bx") as JsObject;
        var court = Z(bx, "court");
        if (Js.Truthy(court) && N(p, "un") > 0) p["un"] = Math.Max(0, N(p, "un") - 2 * court);
        var flu = InfluenzaGrowthPenalty(s, p);
        var clergy = Z(Investment.Counts(p), "CLE") / Math.Max(1, N(p, "pop"));
        var silo = Z(bx, "silo");
        var water = Z(bx, "water");
        var police = Z(bx, "police");
        var worship = Z(bx, "worship");
        var press = Z(bx, "press");
        var hospital = Z(p, "hosp");
        var education = N(Obj(c, "sp"), "edu");
        var litTarget = Helpers.Clamp(N(c, "lit") + (education - .5) * .15 + Z(rf, "school") * .1 + Techs.TechFx(c, "lit") * .45
            + Math.Min(1.3, clergy / .02) * .08 + Z(p, "uni") * .05 + Z(bx, "school") * .03, 0, .97) / .9;
        var frontier = ((JsSet)Tables.Get("FRONTIER_C")).Contains(S(c, "tag")) || FrontierProvinces.Contains(S(p, "id"));
        if (frontier)
        {
            var baseline = Has(p, "_pop0") ? N(p, "_pop0") : N(p, "pop");
            p["_pop0"] = baseline;
            if (N(p, "pop") < baseline * 8) p["farmCap"] = N(p, "farmCap") * 1.0016;
        }

        var pressLaw = N(rf, "press");
        var warExhaustion = N(c, "we");
        var unemployment = N(p, "un") / 100;
        var modernEducation = c.Get("modRef") is List<object?> reforms && reforms.Contains("d1");
        foreach (var q in Pops(p))
        {
            var type = S(q, "t");
            var stratum = Stratum(q);
            var acc = Investment.Accepted(c, q.Get("c")) ? 0 : 1;
            var ld = N(q, "ld");
            if (Js.Truthy(silo) && ld < .8) ld = Math.Min(.8, ld + .12 * silo);
            var frontierGrowth = frontier && N(p, "pop") < (Has(p, "_pop0") ? N(p, "_pop0") : N(p, "pop")) * 8 ? .0014 : 0;
            var g = growth + hospital * .00015 + water * .0002 + (ld - .85) * .002 - (ld < .6 ? (.6 - ld) * .01 : 0) + frontierGrowth;
            g -= flu;
            if (type == "SLA") g -= .0003;
            q["n"] = N(q, "n") * (1 + Helpers.Clamp(g, -.006, .0025));
            var literacy = Math.Min(.98, litTarget * N(Table("LITM"), type) * (acc == 1 ? .7 : 1));
            q["lit"] = N(q, "lit") + (literacy - N(q, "lit")) * .004 * (modernEducation ? 1.5 : 1);
            var consciousness = Helpers.Clamp(N(q, "lit") * 6 + (pressLaw == 2 ? 1 : pressLaw == 0 ? -.5 : 0)
                + (1 - N(q, "ed")) * 1.5 * (stratum > 0 ? 1 : 0) + acc * 1.5 + (warExhaustion > 30 ? 1 : 0) + press * .6 + police * .1, 0, 10);
            q["con"] = N(q, "con") + (consciousness - N(q, "con")) * .03;
            var mismatch = 1 - Z(Obj(q, "id"), S(c, "ideo"));
            var citizenship = S(c, "cit") switch { "culture" => 2.5, "limited" => 1.2, _ => .4 };
            var militancy = Helpers.Clamp((1 - ld) * 7 + (1 - N(q, "ed")) * (stratum == 0 ? .8 : 1.6) + warExhaustion / 25
                + acc * citizenship + mismatch * 1.2 + N(q, "con") * .15 - satisfaction + military * 3 + unemployment * 2
                + (type == "SLA" ? 2 : 0) - hospital * .4 - water * .2 - police * .35 - worship * (acc == 1 ? .15 : .3), 0, 10);
            q["mil"] = N(q, "mil") + (militancy - N(q, "mil")) * .04;
            var id = S(p, "id");
            if (id.Length < 2 || (s.T + id[1]) % 4 != 0) continue;
            var target = Ideology(s, c, q);
            var current = Obj(q, "id");
            foreach (var key in Tables.List("IK").Cast<string>())
                current[key] = Turn.HouseholdPrecision(N(current, key) * .94 + N(target, key) * .06);
        }
    }

    public static void Jobs(State s, JsObject c, JsObject p)
    {
        var n = Investment.Counts(p);
        var pop = Math.Max(1, N(p, "pop"));
        var civilized = Has(c, "civ");
        var policy = Obj(c, "sp");
        double craft = 0, clerks = 0;
        foreach (var f in List(p, "factories").Cast<JsObject>())
        {
            craft += N(f, "lv") * FactoryWork * .9;
            clerks += N(f, "lv") * FactoryWork * .1;
        }
        var workers = N(n, "CRA");
        var clerkCount = N(n, "CLK");
        var mine = Has(p, "mine");
        if (Js.StrictEquals(p.Get("ctl"), p.Get("o")))
        {
            var vacancies = craft - workers;
            if (vacancies > 0)
            {
                Shift(p, "FAR", "CRA", vacancies * .08);
                var remaining = craft - N(Investment.Counts(p), "CRA");
                if (PerHead(p, "ART") < PerHead(p, "CRA")) Shift(p, "ART", "CRA", remaining * .04);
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
                if (PerHead(p, "ART") < PerHead(p, "CRA")) Shift(p, "ART", "CRA", (craft - workers) * .04);
            }
            else if (workers > craft * 1.08) Shift(p, "CRA", mine ? "LAB" : "FAR", (workers - craft) * .05);
            if (clerkCount < clerks) Shift(p, "ART", "CLK", (clerks - clerkCount) * .08, .2);
            else if (clerkCount > clerks * 1.2) Shift(p, "CLK", "ART", (clerkCount - clerks) * .05);
        }

        var labour = N(n, "LAB");
        if (mine)
        {
            var good = S(p, "mine");
            var farmerIncome = PerHead(p, "FAR");
            var mineIncome = PerHead(p, "LAB");
            var price = N(Obj(s.G, "price"), good) / N(Obj(Table("GOODS"), good), "p");
            if (mineIncome > farmerIncome * 1.12 && price > .85) Shift(p, "FAR", "LAB", N(n, "FAR") * .008);
            else if (farmerIncome > mineIncome * 1.12 || price < .7)
                Shift(p, "LAB", "FAR", labour * (price < .7 ? .012 : .003));
            var capacity = N(p, "mineCap");
            if (labour > capacity) p["mineCap"] = capacity + (labour - capacity) * .02;
            else if (labour < capacity * .9) p["mineCap"] = capacity - (capacity - labour) * .01;
        }
        else if (labour > pop * .03) Shift(p, "LAB", "FAR", labour * .01);

        var artisanIncome = PerHead(p, "ART");
        var farmIncome = PerHead(p, "FAR");
        if (artisanIncome > farmIncome * 2.2 && N(n, "ART") < pop * .12) Shift(p, "FAR", "ART", N(n, "FAR") * .0008);
        else if (artisanIncome < farmIncome * 1.1) Shift(p, "ART", "FAR", N(n, "ART") * .006);
        var clergy = pop * (civilized ? .02 : .012) * (.5 + .5 * N(policy, "edu"));
        if (N(n, "CLE") < clergy) Shift(p, "FAR", "CLE", (clergy - N(n, "CLE")) * .01, .15);
        else if (N(n, "CLE") > clergy * 1.15) Shift(p, "CLE", "ART", (N(n, "CLE") - clergy) * .02);
        var bureaucrats = pop * (civilized ? .011 : .007) * (.5 + .5 * N(policy, "adm"));
        if (N(n, "BUR") < bureaucrats) Shift(p, "ART", "BUR", (bureaucrats - N(n, "BUR")) * .01, .25);
        else if (N(n, "BUR") > bureaucrats * 1.15) Shift(p, "BUR", "ART", (N(n, "BUR") - bureaucrats) * .02);
        var capitalists = pop * (civilized ? .004 + Levels(p) * .0004 : .001);
        if (N(n, "CAP") < capitalists && N(Obj(Table("ECON"), S(c, "econ")), "cap") > 0)
            Shift(p, "ART", "CAP", (capitalists - N(n, "CAP")) * .01, .3);
        var soldiers = Z(c, "_men") * 1.08 * N(p, "pop") / Math.Max(1, Z(Obj(c, "stat"), "pop"));
        if (N(n, "SOL") < soldiers) Shift(p, "FAR", "SOL", (soldiers - N(n, "SOL")) * .2);
        else if (N(n, "SOL") > soldiers * 1.1) Shift(p, "SOL", "FAR", (N(n, "SOL") - soldiers) * .2);
        var officers = soldiers * .06;
        if (N(n, "OFF") < officers) Shift(p, "ART", "OFF", (officers - N(n, "OFF")) * .05, .2);
    }

    private static bool CanMigrate(JsObject group) =>
        Stratum(group) == 0 && S(group, "t") is not ("SOL" or "SLA");

    public static void Migrate(State s, JsObject country)
    {
        var tag = S(country, "tag");
        var eligible = Helpers.ProvsOf(s, tag).Where(p => List(p, "pops").Count > 0 && Js.StrictEquals(p.Get("ctl"), p.Get("o"))).ToArray();
        foreach (var p in eligible)
        {
            var score = (PerHead(p, "FAR") + PerHead(p, "CRA") * .5) * 1.25;
            JsObject? best = null;
            foreach (var id in World.Map.Adj[S(p, "id")])
            {
                if (Helpers.P(s, id) is not JsObject candidate || candidate.Get("o") as string != tag || List(candidate, "pops").Count == 0) continue;
                var value = PerHead(candidate, "FAR") + PerHead(candidate, "CRA") * .5
                    + (Levels(candidate) * FactoryWork > N(Investment.Counts(candidate), "CRA") ? score * .2 : 0);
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
                var dest = FindOrCreatePop(best, q, type == "LAB" && !Has(best, "mine") ? "FAR" : type);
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
        var n = Investment.Counts(p);
        var capacity = Levels(p) * FactoryWork;
        return new JsObject
        {
            ["population"] = Helpers.Sum(Pops(p), q => N(q, "n")),
            ["subsistence"] = N(n, "FAR"),
            ["craft"] = N(n, "CRA"),
            ["clerks"] = N(n, "CLK"),
            ["craftVacancies"] = Math.Max(0, capacity * .9 - N(n, "CRA")),
            ["clerkVacancies"] = Math.Max(0, capacity * .1 - N(n, "CLK")),
            ["qualifiedArtisans"] = Helpers.Sum(Pops(p), q => S(q, "t") == "ART" && N(q, "lit") >= ClerkLiteracy ? N(q, "n") : 0),
            ["income"] = Helpers.Sum(Pops(p), q => Z(q, "inc")),
            ["tax"] = Helpers.Sum(Pops(p), q => Z(q, "_tax")),
            ["spending"] = Helpers.Sum(Pops(p), q => Z(q, "_spent")),
        };
    }
}
