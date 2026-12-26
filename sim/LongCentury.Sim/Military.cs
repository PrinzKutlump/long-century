#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// milDemand(c) (src/mil.js; GD9h4 #804): what the nation's armies and recruiting orders need each month, by good.
/// Also sets c._men, the men under arms as the JS does. Port first: every JS term and its order is kept.
/// </summary>
public static partial class Military
{
    static double Num(object? v) => Js.Num(v);

    // Leader name tables from src/mil.js (SURN and CULG).

    private static readonly Dictionary<string, string[]> LeaderSurnames = new()
    {
        ["en"] = "Wellesley Hastings Napier Havelock Raglan Gordon Cardigan Campbell Wolseley Roberts Stirling Seymour Cathcart Pakenham Lawrence Haig Grant Sherman Lee Scott".Split(' '),
        ["fr"] = "Soult Bugeaud Canrobert MacMahon Pelissier Bazaine Cavaignac Faidherbe Chanzy Gallieni Joffre Foch Niel Randon Changarnier Trochu".Split(' '),
        ["de"] = "Moltke Roon Steinmetz Manteuffel Goeben Blumenthal Radetzky Hess Benedek Schlieffen Hindenburg Falkenhayn Werder Haeseler Kluck Bulow".Split(' '),
        ["it"] = "Cialdini Lamarmora Garibaldi Durando Cadorna Diaz Medici Pelloux Baratieri Bava Cucchi Pepe Ricotti Cosenz Menabrea".Split(' '),
        ["ib"] = "Narvaez Prim Espartero Serrano Concha Santa-Anna Bolivar Sucre Paez Bulnes Urquiza Rosas Caxias Osorio Saldanha Sa-da-Bandeira Zaragoza Bustamante".Split(' '),
        ["nl"] = "Chasse Van-den-Bosch Saxe-Weimar De-Kock Pretorius Joubert Botha De-Wet Cronje Smits Van-Heutsz Diepenbrock".Split(' '),
        ["nd"] = "Wrangel Bildt Hamilton Dankvart Gerlach Krogh Lunding Hegermann Steinmann Tersmeden Posse Baner".Split(' '),
        ["ru"] = "Paskevich Gorchakov Menshikov Skobelev Kutuzov Totleben Dragomirov Kuropatkin Brusilov Milyutin Gurko Radetzky-Rus Muravyov Yermolov Tolstoy Rennenkampf".Split(' '),
        ["bk"] = "Putnik Mishic Stepanovic Kolokotronis Karaiskakis Grivas Averescu Davila Kalafatovic Petrovic Kallergis Mackenzie".Split(' '),
        ["tk"] = "Osman-Pasha Omer-Pasha Mukhtar Reshid Hasan-Pasha Abdulkerim Ghazi Suleyman Fuad Hafiz Nazim Izzet".Split(' '),
        ["ar"] = "Ibrahim Abdelkader Urabi Sharif Zubayr Khalid Mansur Tahir Rashid Hamdan Said Qasim Nasr Idris".Split(' '),
        ["pe"] = "Abbas-Mirza Amir-Kabir Dost-Mohammad Akbar-Khan Sher-Ali Ayub Hasan-Khan Mahmud Naser Ismail Zaman Farrukh".Split(' '),
        ["in"] = "Singh Ranjit-Singh Hari-Singh Sher-Singh Jang-Bahadur Rana Thapa Talpur Mir-Nasir Dhillon Attariwala Gulab".Split(' '),
        ["ja"] = "Saigo Oyama Nogi Kuroki Yamagata Oku Togo Terauchi Kawakami Katsura Nozu Takashima".Split(' '),
        ["ea"] = "Zeng Zuo Li Hongzhang Feng Liu Yi Hong Seo Choe Nguyen-Tri Tran-Hung Tuong Hoang Dung Han".Split(' '),
        ["sa"] = "Chakri Bunnag Bandula Maha-Nawrahta Nanda Kyaw Thibaw Sihapate Wisut Phraya Bodin Mongkut".Split(' '),
        ["af"] = "Tewodros Menelik Ras-Alula Shaka Cetshwayo Dingane Moshoeshoe Usman Rabih Samori Toussaint Radama Mkwawa Lobengula".Split(' '),
        ["x"] = "Aldous Bernard Carew Dumont Esposito Falk Garland Hartmann Ivanov Jansen Kovac Lindqvist Marsh Novak Okafor Pereira".Split(' '),
    };

    private static readonly Dictionary<string, string> LeaderCultures = new()
    {
        ["english"] = "en",
        ["american"] = "en",
        ["scottish"] = "en",
        ["french"] = "fr",
        ["belgian"] = "fr",
        ["german"] = "de",
        ["swiss"] = "de",
        ["italian"] = "it",
        ["spanish"] = "ib",
        ["portuguese"] = "ib",
        ["mexican"] = "ib",
        ["andean"] = "ib",
        ["colombian"] = "ib",
        ["chilean"] = "ib",
        ["platinean"] = "ib",
        ["brazilian"] = "ib",
        ["centroamerican"] = "ib",
        ["guarani"] = "ib",
        ["dutch"] = "nl",
        ["boer"] = "nl",
        ["swedish"] = "nd",
        ["danish"] = "nd",
        ["norwegian"] = "nd",
        ["russian"] = "ru",
        ["belarusian"] = "ru",
        ["ukrainian"] = "ru",
        ["southslav"] = "bk",
        ["romanian"] = "bk",
        ["greek"] = "bk",
        ["turkish"] = "tk",
        ["turkestani"] = "tk",
        ["arab"] = "ar",
        ["egyptian"] = "ar",
        ["maghrebi"] = "ar",
        ["persian"] = "pe",
        ["afghan"] = "pe",
        ["punjabi"] = "in",
        ["sindhi"] = "in",
        ["nepali"] = "in",
        ["japanese"] = "ja",
        ["han"] = "ea",
        ["manchu"] = "ea",
        ["korean"] = "ea",
        ["vietnamese"] = "ea",
        ["thai"] = "sa",
        ["burmese"] = "sa",
        ["amhara"] = "af",
        ["nguni"] = "af",
        ["hausa"] = "af",
        ["malagasy"] = "af",
        ["afrocaribbean"] = "af",
        ["swahili"] = "af",
    };

    /// <summary>Adds q to d[g] when the good is open to the nation and q is positive.</summary>
    private static void Add(JsObject c, JsObject d, string g, double q)
    {
        if (Investment.GoodOk(c, g) && q > 0) d[g] = Js.Or0(d.Get(g)) + q;
    }

    /// <summary>milDemand(c): army supplies and repairs, recruit orders, then the monthly average over 12 months.</summary>
    public static JsObject MilDemand(State state, JsObject c)
    {
        var d = new JsObject();
        var units = (JsObject)Tables.Get("UNITS");
        var men = Num(Tables.Get(NationTags.MenTable));
        var total = 0.0;
        var war = ((List<object?>)c["war"]!).Count > 0;
        var sp = MoneyRules.Spending(state, c);
        foreach (var ao in (List<object?>)state.G["armies"]!)
        {
            var a = (JsObject)ao!;
            if (!Js.StrictEquals(a.Get("o"), c.Get("tag")) || Js.Truthy(a.Get("reb"))) continue;
            foreach (var uo in (List<object?>)a["u"]!)
            {
                var u = (JsObject)uo!;
                var uk = (JsObject)units[Js.Str(u.Get("k"))]!;
                if (uk.Get("sup") is JsObject sup)
                    foreach (var (g, _) in sup)
                        Add(c, d, g, Num(sup[g]) * (war ? 1.6 : .6) * (.5 + .5 * Num(sp.Get("mil"))) * (Js.Truthy(uk.Get("land")) ? 12 : 6));
                if (Js.Truthy(uk.Get("land")) && !Js.Truthy(u.Get("mob"))) total += men * Num(u.Get("str"));
                if (Num(u.Get("str")) < 1 && uk.Get("cost") is JsObject cost)
                    foreach (var (g, _) in cost)
                        Add(c, d, g, Num(cost[g]) * System.Math.Min(.15, 1 - Num(u.Get("str"))) * 1.2);
            }
        }
        if (Js.Truthy(c.Get("recq")))
            foreach (var ro in (List<object?>)c["recq"]!)
            {
                var r = (JsObject)ro!;
                var rk = (JsObject)units[Js.Str(r.Get("k"))]!;
                if (r.Get("left") is JsObject left)
                    foreach (var (g, _) in left)
                        Add(c, d, g, System.Math.Min(Num(left[g]), Num(((JsObject)rk["cost"]!)[g]) * .6 + .01) * 12);
            }
        c["_men"] = total;
        foreach (var (g, _) in d) d[g] = Num(d[g]) / 12;
        return d;
    }
    public static JsObject RecruitmentCheck(State state, JsObject country, string kind, string provinceId)
    {
        var units = (JsObject)Tables.Get("UNITS")!;
        if (units[kind] is not JsObject unit) return RecruitmentResult(false, "Unknown unit.");
        var tech = unit.Get("tech");
        if (Js.Truthy(tech) && !Js.Truthy(((JsObject)country["tech"]!).Get(Js.Str(tech))))
            return RecruitmentResult(false, "We lack the technology.");

        var site = Helpers.P(state, provinceId);
        var tag = country.Get("tag");
        if (site is null || !Js.StrictEquals(site.Get("o"), tag) || !Js.StrictEquals(site.Get("ctl"), tag))
            return RecruitmentResult(false, "Requires a province under our control.");

        if (Js.Truthy(unit.Get("land")))
        {
            var soldiers = ((JsObject)country["stat"]!)["N"] as JsObject;
            var pool = Js.Or0(soldiers?.Get(NationTags.SolPop));
            var queuedLand = 0;
            if (country["recq"] is List<object?> queue)
                foreach (var item in queue)
                {
                    var order = (JsObject)item!;
                    var queuedUnit = (JsObject)units[Js.Str(order.Get("k"))]!;
                    if (Js.Truthy(queuedUnit.Get("land"))) queuedLand++;
                }

            var men = Js.Or0(country.Get("_men")) + Num(Tables.Get(NationTags.MenTable)) * (queuedLand + 1);
            if (pool < men * .85)
                return RecruitmentResult(false, $"Not enough soldiers: the conscription pool is {Js.Str(Helpers.Round(pool))}k men.");
        }
        else
        {
            if (!Js.Truthy(site.Get("sea"))) return RecruitmentResult(false, "Ships need a port of our own.");
            if ((kind is "iron" or "cru" or "bb") && Js.Or0(site.Get("port")) < 2)
                return RecruitmentResult(false, "This ship needs a naval base of level 2.");
            if (kind == "bb" && Projects.Bxl(site, "dock") < 1)
                return RecruitmentResult(false, "Dreadnoughts need a dry dock.");
        }

        return new JsObject { ["ok"] = true };
    }

    public static JsObject Recruit(State state, JsObject country, string kind, string provinceId)
    {
        var check = RecruitmentCheck(state, country, kind, provinceId);
        if (!Js.Truthy(check.Get("ok"))) return check;

        var units = (JsObject)Tables.Get("UNITS")!;
        var unit = (JsObject)units[kind]!;
        var site = Helpers.P(state, provinceId)!;
        if (country["recq"] is not List<object?> queue)
        {
            queue = new List<object?>();
            country["recq"] = queue;
        }

        var arsenal = Projects.Bxl(site, "arsenal");
        var left = new JsObject();
        foreach (var (good, cost) in (JsObject)unit["cost"]!)
            left[good] = arsenal != 0 ? Num(cost) * (1 - .1 * arsenal) : cost;

        queue.Add(new JsObject { ["k"] = kind, ["pid"] = provinceId, ["left"] = left, ["ar"] = arsenal });
        return RecruitmentResult(true, $"{Js.Str(unit.Get("n"))} ordered at {Js.Str(site.Get("n"))}.");
    }

    public static void RecruitTick(State state, JsObject country)
    {
        if (country["recq"] is not List<object?> queue || queue.Count == 0) return;
        var units = (JsObject)Tables.Get("UNITS")!;
        var fill = country["fill"] as JsObject;
        var tag = Js.Str(country.Get("tag"));
        foreach (var order in queue.Cast<JsObject>())
        {
            var kind = Js.Str(order.Get("k"));
            var unit = (JsObject)units[kind]!;
            var costs = (JsObject)unit["cost"]!;
            var left = (JsObject)order["left"]!;
            var remaining = 0.0;
            foreach (var good in left.Keys.ToArray())
            {
                var monthly = Num(costs.Get(good)) * .6 * (1 + .2 * Js.Or0(order.Get("ar"))) + .01;
                var fraction = fill?[good];
                var supplied = Math.Min(Num(left.Get(good)), monthly) * (fraction is null ? 1 : Num(fraction));
                var owed = Math.Max(0, Num(left.Get(good)) - supplied);
                left[good] = owed;
                remaining += owed;
            }

            if (remaining >= .05) continue;
            var site = Js.Str(order.Get("pid"));
            var location = Js.StrictEquals(Helpers.P(state, site)!.Get("o"), tag) ? site : Js.Str(country.Get("cap"));
            var naval = !Js.Truthy(unit.Get("land"));
            var army = StationaryArmy(state, tag, location, naval);
            var recruit = new JsObject { ["k"] = kind, ["str"] = .6, ["org"] = .5 };
            ((List<object?>)army["u"]!).Add(recruit);
            Theatre.DispatchRecruit(state, country, army, recruit, unit);
            order["done"] = 1.0;
        }

        country["recq"] = queue.Where(item => !Js.Truthy(((JsObject)item!).Get("done"))).ToList();
    }

    private static JsObject StationaryArmy(State state, string tag, string location, bool naval)
    {
        var armies = (List<object?>)state.G["armies"]!;
        var army = armies.Cast<JsObject>().FirstOrDefault(candidate =>
            Js.StrictEquals(candidate.Get("o"), tag) && Js.StrictEquals(candidate.Get("loc"), location) &&
            Js.Truthy(candidate.Get("naval")) == naval && ((List<object?>)candidate["path"]!).Count == 0 &&
            !Js.Truthy(candidate.Get("reb")));
        if (army is not null) return army;
        army = NewArmy(state, tag, location, naval);
        armies.Add(army);
        return army;
    }

    internal static JsObject NewArmy(State state, string tag, string location, bool naval) => new()
    {
        ["id"] = "a" + Js.Str(state.Uid++), ["o"] = tag, ["loc"] = location,
        ["u"] = new List<object?>(), ["naval"] = naval, ["dest"] = null,
        ["path"] = new List<object?>(), ["eta"] = 0.0, ["siege"] = 0.0, ["gen"] = null,
    };

    // Historical fleet targets from aiRecruit in the frozen reference.
    private static readonly Dictionary<string, int> FleetTargets = new() { [NationTags.Of("United Kingdom")] = 60 };

    public static void AiRecruit(State state, JsObject country)
    {
        var stat = (JsObject)country["stat"]!;
        var pop = Js.Truthy(stat.Get("pop")) ? Num(stat.Get("pop")) : 1;
        var income = Js.Truthy(stat.Get("inc")) ? Num(stat.Get("inc")) : 1;
        var war = ((List<object?>)country["war"]!).Count > 0;
        var civilized = Js.Truthy(country.Get("civ"));
        var threat = Js.Or0(country.Get("rivalStr"));
        var spending = Num(MoneyRules.Spending(state, country).Get("mil"));
        var target = Math.Min(pop * (civilized ? .006 : .003) * (war ? 1.8 : 1),
            Math.Max(pop * .002, threat * 1.1 / 12)) * (.6 + .6 * spending);
        var queue = country["recq"] as List<object?> ?? new();
        if (queue.Count >= 3 || Num(country.Get("tr")) < income * (war ? .5 : 2)) return;

        var tag = Js.Str(country.Get("tag"));
        var cap = Js.Str(country.Get("cap"));
        var capital = Helpers.P(state, cap)!;
        var tech = (JsObject)country["tech"]!;
        bool HasTech(string key) => Js.Truthy(tech.Get(key));
        var greatPower = state.G["gp"] is List<object?> powers && powers.Contains(tag);
        var armies = ((List<object?>)state.G["armies"]!).Cast<JsObject>().ToArray();

        if (civilized)
        {
            var request = country["trWant"] as JsObject;
            var port = request is not null ? request["p"] as string :
                greatPower && Js.Truthy(capital.Get("sea")) ? BestRecruitmentBase(state, tag, capital) : null;
            var capacity = request is not null ? Num(request.Get("n")) : 12;
            country["trWant"] = null;
            var province = port is null ? null : Helpers.P(state, port);
            if (province is not null && Js.StrictEquals(province.Get("o"), tag) && Js.Truthy(province.Get("sea")) &&
                PortCapacity(armies, tag, port!) + 3 * QueuedTransports(queue, port!) < capacity &&
                (request is not null || Helpers.Rng(state) < .3))
            {
                Recruit(state, country, HasTech("steamer") ? "steam" : "clip", port!);
                return;
            }
        }

        if (Js.Or0(country.Get("_men")) + Num(Tables.Get(NationTags.MenTable)) < target &&
            LandUnits(state, country) < Helpers.ProvsOf(state, tag).Sum(SupplyLimit) * .85)
        {
            var kind = HasTech("breech") && Helpers.Rng(state) < .25 ? "art" :
                Helpers.Rng(state) < .15 ? "cav" : HasTech("mg") && Helpers.Rng(state) < .2 ? "mg" : "inf";
            Recruit(state, country, kind, cap);
        }

        if (!civilized || !Js.Truthy(capital.Get("sea")) || war || Helpers.Rng(state) >= .04) return;
        var ships = armies.Where(army => Js.StrictEquals(army.Get("o"), tag) && Js.Truthy(army.Get("naval")))
            .Sum(army => ((List<object?>)army["u"]!).Count);
        if (ships >= FleetTargets.GetValueOrDefault(tag, greatPower ? 20 : 4)) return;
        var ship = HasTech("dread") && Projects.Bxl(capital, "dock") > 0 ? "bb" :
            HasTech("cruiser") ? "cru" : HasTech("ironclad") ? "iron" : Helpers.Rng(state) < .7 ? "frig" : "clip";
        Recruit(state, country, ship, cap);
    }

    private static string? BestRecruitmentBase(State state, string tag, JsObject capital)
    {
        string? best = null;
        var bestScore = -1e9;
        foreach (var province in state.PList)
        {
            var id = Js.Str(province.Get("id"));
            if (!Js.Truthy(province.Get("sea")) || !Js.StrictEquals(province.Get("o"), tag) ||
                !Js.StrictEquals(province.Get("ctl"), tag) || World.Map.SeaAdj[id].Count == 0) continue;
            var distance = World.Hypot(Num(province.Get("x")) - Num(capital.Get("x")), Num(province.Get("y")) - Num(capital.Get("y")));
            var score = Js.Or0(province.Get("port")) * 40 - distance / 6 + (province == capital ? 60 : 0);
            if (score <= bestScore) continue;
            best = id;
            bestScore = score;
        }

        return best;
    }

    private static double PortCapacity(IEnumerable<JsObject> armies, string tag, string port, JsObject? skip = null)
    {
        var units = (JsObject)Tables.Get("UNITS")!;
        var own = armies.Where(army => Js.StrictEquals(army.Get("o"), tag)).ToArray();
        var capacity = 0.0;
        foreach (var army in own)
        {
            if (!Js.Truthy(army.Get("naval")) || !Js.StrictEquals(army.Get("loc"), port) ||
                ((List<object?>)army["path"]!).Count != 0) continue;
            foreach (var unit in ((List<object?>)army["u"]!).Cast<JsObject>())
            {
                var kind = (JsObject)units[Js.Str(unit.Get("k"))]!;
                if (Js.Truthy(kind.Get("cap"))) capacity += Num(kind.Get("cap")) * Num(unit.Get("str"));
            }
        }

        foreach (var army in own)
            if (!ReferenceEquals(army, skip) && army["tr"] is JsObject transport && Js.StrictEquals(transport.Get("p"), port))
                capacity -= Num(transport.Get("n"));
        return Js.Or0(capacity);
    }

    private static int QueuedTransports(IEnumerable<object?> queue, string port)
    {
        var units = (JsObject)Tables.Get("UNITS")!;
        return queue.Cast<JsObject>().Count(order => Js.StrictEquals(order.Get("pid"), port) &&
            Js.Truthy(((JsObject)units[Js.Str(order.Get("k"))]!).Get("cap")));
    }

    internal static double SupplyLimit(JsObject province)
    {
        var terrain = (JsObject)((JsObject)Tables.Get("TERRAIN")!)[Js.Str(province.Get("t"))]!;
        var baseLimit = Js.Truthy(terrain.Get("sup")) ? Num(terrain.Get("sup")) : 6;
        return baseLimit + Num(province.Get("rail")) * 3 + Num(province.Get("fort")) * 2 + Projects.Bxl(province, "depot") * 2;
    }

    public static void StartLeaders(State state, JsObject country)
    {
        var leaders = new List<object?>();
        country["leaders"] = leaders;
        country["lead"] = Helpers.Rng(state) * Num(Tables.Get("GEN_AT")) * .5;
        var units = LandUnits(state, country);
        if (units == 0) return;

        var count = System.Math.Min(6, System.Math.Max(1, Helpers.Round(units / 18.0)));
        for (var i = 0; i < count; i++)
            leaders.Add(RollGeneral(state, country));
    }

    public static void LeaderMonth(State state, JsObject country)
    {
        var leaders = LeaderPool(country);
        var tag = country.Get("tag");
        var assigned = ((List<object?>)state.G["armies"]!).Cast<JsObject>()
            .Where(army => Js.StrictEquals(army.Get("o"), tag) &&
                Js.Truthy(army.Get("gen")) && !Js.Truthy(army.Get("reb"))).ToArray();
        var officers = ((JsObject)country["stat"]!)["N"] as JsObject;
        var militarySpending = Num(MoneyRules.Spending(state, country).Get("mil"));
        var threshold = Num(Tables.Get("GEN_AT"));
        var lead = Math.Min(threshold, Js.Or0(country.Get("lead")) +
            Math.Sqrt(Js.Or0(officers?.Get(NationTags.OffPop))) * (.3 + militarySpending) * .25);
        country["lead"] = lead;
        var player = Js.StrictEquals(tag, state.G.Get("player"));
        if (lead >= threshold && leaders.Count + assigned.Length < Math.Min(10, 1 + Math.Ceiling(LandUnits(state, country) / 10.0)))
        {
            country["lead"] = lead - threshold;
            var general = RollGeneral(state, country);
            leaders.Add(general);
            if (player)
            {
                var description = $"attack {general["atk"]}, defense {general["def"]}, marching {general["mv"]}";
                Money.Msg(state, "war", $"A new general has risen in our army: {general["n"]} ({description}).");
            }
        }

        foreach (var general in leaders.Cast<JsObject>().Concat(assigned.Select(army => (JsObject)army["gen"]!)))
            general["age"] = Num(general.Get("age")) + 1.0 / 12;
        foreach (var general in leaders.Cast<JsObject>().ToArray())
            if (LeaderDies(state, general, player)) leaders.Remove(general);
        foreach (var army in assigned)
            if (LeaderDies(state, (JsObject)army["gen"]!, player)) army["gen"] = null;
    }

    private static bool LeaderDies(State state, JsObject general, bool player)
    {
        var age = Num(general.Get("age"));
        if (!(age > 58 && Helpers.Rng(state) < (age - 58) * .004)) return false;
        if (player) Money.Msg(state, "war", $"General {general["n"]} has died of old age.");
        return true;
    }

    public static void AssignAiLeaders(JsObject country, IEnumerable<JsObject> armies)
    {
        var leaders = LeaderPool(country);
        if (leaders.Count == 0) return;
        var eligible = armies.Where(army => !Js.Truthy(army.Get("bt")))
            .OrderByDescending(army => ((List<object?>)army["u"]!).Count).ToArray();
        foreach (var army in eligible)
        {
            if (leaders.Count == 0) break;
            if (((List<object?>)army["u"]!).Count < 3 && army != eligible[0]) continue;
            var best = leaders.Cast<JsObject>().Aggregate((a, b) => LeaderScore(b) > LeaderScore(a) ? b : a);
            if (army["gen"] is JsObject current)
            {
                if (!(LeaderScore(best) > LeaderScore(current) + 1.5)) continue;
                leaders.Add(current);
            }

            leaders.Remove(best);
            army["gen"] = best;
        }
    }

    private static double LeaderScore(JsObject general) =>
        Num(general.Get("atk")) + Num(general.Get("def")) + Num(general.Get("mv")) * .5;

    private static List<object?> LeaderPool(JsObject country)
    {
        var pool = country["leaders"] as List<object?> ?? new List<object?>();
        country["leaders"] = pool;
        return pool;
    }

    private static int LandUnits(State state, JsObject country)
    {
        var count = 0;
        foreach (var item in (List<object?>)state.G["armies"]!)
        {
            var army = (JsObject)item!;
            if (Js.StrictEquals(army.Get("o"), country.Get("tag")) &&
                !Js.Truthy(army.Get("naval")) && !Js.Truthy(army.Get("reb")))
                count += ((List<object?>)army["u"]!).Count;
        }

        return count;
    }

    private static JsObject RollGeneral(State state, JsObject country)
    {
        double Stat() => System.Math.Floor((Helpers.Rng(state) + Helpers.Rng(state)) * 2.5);

        var culture = Js.Str(country.Get("cul"));
        var group = LeaderCultures.GetValueOrDefault(culture, "x");
        var surname = Helpers.Pick(state, LeaderSurnames[group]);
        var id = Js.Or0(state.G.Get("gid")) + 1;
        state.G["gid"] = id;
        var initial = (char)('A' + (int)(Helpers.Rng(state) * 26));
        return new JsObject
        {
            ["id"] = "g" + Js.Str(id),
            ["n"] = initial + ". " + surname.Replace('-', ' '),
            ["atk"] = Stat(),
            ["def"] = Stat(),
            ["mv"] = Stat(),
            ["age"] = 28 + System.Math.Floor(Helpers.Rng(state) * 20),
        };
    }

    private static JsObject RecruitmentResult(bool ok, string text) =>
        new() { ["ok"] = ok, ["txt"] = text };

}
