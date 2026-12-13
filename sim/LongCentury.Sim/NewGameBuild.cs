#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>NG1 (B261): the new-game helpers genPops, mkPop, startForces, spreadForces, ensureExt and baseIdeo.</summary>
public static class NewGameBuild
{
    private static readonly Dictionary<string, (int Mow, int Frig, int Clip)> Navies = new()
    {
        ["GBR"] = (24, 30, 20), ["FRA"] = (12, 16, 10), ["RUS"] = (10, 10, 6), ["USA"] = (4, 10, 8),
        ["SPA"] = (4, 8, 6), ["NED"] = (3, 8, 8), ["OTT"] = (6, 8, 4), ["EGY"] = (4, 6, 3),
        ["SWE"] = (3, 4, 2), ["DEN"] = (3, 4, 2), ["AUS"] = (2, 4, 2), ["SAR"] = (2, 4, 2),
        ["POR"] = (1, 4, 3), ["BRA"] = (1, 4, 2), ["PRU"] = (0, 3, 2), ["SIC"] = (1, 3, 2),
        ["GRE"] = (0, 2, 1), ["MEX"] = (0, 2, 1), ["CHL"] = (0, 2, 1), ["ARG"] = (0, 2, 1),
        ["JAP"] = (0, 1, 1), ["CHI"] = (0, 2, 2),
    };

    private static readonly Dictionary<string, (string Loc, int Inf, int Cav, int Art)[]> Extras = new()
    {
        ["GBR"] = [("CAL", 12, 3, 2), ("QUE", 2, 0, 0), ("CPT", 1, 0, 0)],
        ["RUS"] = [("WAR", 8, 3, 2), ("TIF", 5, 2, 0)],
        ["FRA"] = [("ALG", 4, 1, 0)],
        ["OTT"] = [("SOF", 5, 2, 1), ("BAG", 2, 1, 0)],
        ["AUS"] = [("LOM", 6, 2, 2)],
        ["NED"] = [("JAV", 3, 0, 0)],
        ["SPA"] = [("HAV", 2, 0, 0), ("MNL", 1, 0, 0)],
    };

    /// <summary>mkPop(t,c,n,lit,ideo): one household group with the initial figures.</summary>
    public static JsObject MkPop(string t, string c, double n, double lit, JsObject ideo) => new()
    {
        ["t"] = t, ["c"] = c, ["n"] = n, ["lit"] = lit, ["mil"] = 1.0,
        ["con"] = Helpers.Clamp(lit * 4, 0, 10), ["cash"] = 0.0, ["inc"] = 0.0, ["ld"] = 1.0,
        ["ed"] = .5, ["xd"] = .1, ["job"] = 1.0, ["id"] = ideo,
    };

    /// <summary>baseIdeo(cn,stratum): the starting ideology weights for one stratum.</summary>
    public static JsObject BaseIdeo(JsObject cn, int stratum)
    {
        var w = new JsObject
        {
            ["REA"] = .25, ["CON"] = .45, ["LIB"] = .2, ["SOC"] = 0.0,
            ["ANL"] = 0.0, ["COM"] = 0.0, ["FAS"] = 0.0,
        };
        var ruling = Js.Str(cn.Get("ideo"));
        w[ruling] = Js.Num(w.Get(ruling)) + .25;
        if (stratum == 2)
        {
            w["REA"] = Js.Num(w.Get("REA")) + .1;
            w["CON"] = Js.Num(w.Get("CON")) + .1;
        }
        if (stratum == 1 && Js.Truthy(cn.Get("civ"))) w["LIB"] = Js.Num(w.Get("LIB")) + .1;
        if (!Js.Truthy(cn.Get("civ")))
        {
            w["REA"] = Js.Num(w.Get("REA")) + .3;
            w["LIB"] = Js.Num(w.Get("LIB")) * .3;
        }
        var keys = Tables.List("IK").Cast<string>().ToList();
        var total = keys.Sum(k => Js.Num(w.Get(k)));
        foreach (var key in keys) w[key] = Helpers.R2(Js.Num(w.Get(key)) / total);
        return w;
    }

    /// <summary>genPops(p,cn): the province's starting households, factories and caps.</summary>
    public static void GenPops(JsObject p, JsObject cn)
    {
        var fac = WorldFac(Js.Str(p.Get("id")));
        var civ = Js.Truthy(cn.Get("civ"));
        var lv = fac.Sum(entry => Js.Num(entry.Value));
        var sh = new JsObject
        {
            ["ARI"] = civ ? .011 : .015, ["CAP"] = civ ? .003 + lv * .0006 : .001,
            ["CLE"] = civ ? .012 : .014, ["BUR"] = civ ? .008 : .006, ["OFF"] = .002,
            ["ART"] = civ ? .06 : .05, ["LAB"] = Js.Truthy(p.Get("mine")) ? (civ ? .08 : .05) : .03,
            ["SOL"] = .01,
        };
        var pop = Js.Num(p.Get("pop"));
        var cra = Math.Min(pop * .3, lv * Calibration.FacWork * .9);
        var clk = Math.Min(pop * .04, lv * Calibration.FacWork * .1);
        var share = sh.Sum(entry => Js.Num(entry.Value));
        var far = Math.Max(.1, 1 - share - (cra + clk) / Math.Max(1, pop));
        var groups = new List<(string Cul, double Frac)> { (Js.Str(p.Get("c")), 1 - Js.Num(p.Get("mp"))) };
        if (Js.Truthy(p.Get("mc"))) groups.Add((Js.Str(p.Get("mc")), Js.Num(p.Get("mp"))));
        var slave = Js.Str(p.Get("f")).Contains('S') && Js.Num(((JsObject)cn["reforms"]!).Get("slavery")) == 0;
        var pops = new List<object?>();
        p["pops"] = pops;
        var lit = Js.Num(cn.Get("lit"));
        var home = Js.Str(cn.Get("cul"));
        var accepted = ((List<object?>)cn["acc"]!).Cast<string>().ToHashSet(StringComparer.Ordinal);
        void Add(string type, string group, double n)
        {
            if (n < .5) return;
            var scale = group == home || accepted.Contains(group) ? 1 : .6;
            var rate = lit * Js.Num(((JsObject)Tables.Get("LITM")!)[type]!) * scale;
            var stratum = (int)Js.Num(((JsObject)((JsObject)Tables.Get("PTYPES")!)[type]!)["s"]);
            pops.Add(MkPop(type, group, n, Helpers.Clamp(rate, 0, .98), BaseIdeo(cn, stratum)));
        }
        foreach (var (group, frac) in groups)
        {
            if (slave && group != Js.Str(p.Get("c")) && group.Contains("afro"))
            {
                Add("SLA", group, pop * frac * .9);
                Add("FAR", group, pop * frac * .1);
                continue;
            }
            foreach (var (type, value) in sh) Add(type, group, pop * frac * Js.Num(value));
            Add("CRA", group, cra * frac);
            Add("CLK", group, clk * frac);
            Add("FAR", group, pop * frac * far);
        }
        var factories = new List<object?>();
        foreach (var (good, level) in fac)
            factories.Add(new JsObject
            {
                ["g"] = good, ["lv"] = Js.Num(level), ["own"] = "cap",
                ["cash"] = Js.Num(Tables.Get("FAC_IN")) * Js.Num(level) * 2, ["staff"] = 1.0, ["loss"] = 0.0,
            });
        p["factories"] = factories;
        var farms = pops.OfType<JsObject>().Where(q => Js.Str(q.Get("t")) is "FAR" or "SLA").Sum(q => Js.Num(q.Get("n")));
        var labour = pops.OfType<JsObject>().Where(q => Js.StrictEquals(q.Get("t"), "LAB")).Sum(q => Js.Num(q.Get("n")));
        p["farmCap"] = Math.Max(1, farms) * 1.05;
        p["mineCap"] = Math.Max(1, labour) * 1.1;
    }

    /// <summary>ensureExt(g): the Phase 1-4 defaults under G.ext and every nation and province.</summary>
    public static JsObject EnsureExt(JsObject g)
    {
        var ext = g.Get("ext") as JsObject ?? new JsObject();
        g["ext"] = ext;
        if (ext.Get("rev") is null or JsUndefined) ext["rev"] = 1.0;
        var rules = ext.Get("rules") as JsObject ?? new JsObject();
        ext["rules"] = rules;
        foreach (var key in new[] { "econ2", "society2", "techTrade2", "war2" })
            if (rules.Get(key) is not bool) rules[key] = false;
        foreach (var (_, value) in (JsObject)g["c"]!)
        {
            var country = (JsObject)value!;
            if (country.Get("ext") is not JsObject) country["ext"] = new JsObject();
        }
        foreach (var value in (List<object?>)g["plist"]!)
        {
            var province = (JsObject)value!;
            if (province.Get("ext") is not JsObject) province["ext"] = new JsObject();
        }
        return g;
    }

    private static readonly Dictionary<string, string[]> RailsAtStart = new(StringComparer.Ordinal)
    {
        ["GBR"] = ["LON", "MID", "SCO"],
    };

    /// <summary>newGame(player,seed) (src/state.js:141): the world, the starters and the warm-up months.</summary>
    public static State NewGame(int seed, string? player = "SWI")
    {
        var g = new JsObject
        {
            ["v"] = 1.0, ["t"] = 0.0, ["seed"] = (double)seed, ["player"] = player,
            ["c"] = new JsObject(), ["prov"] = new JsObject(), ["plist"] = new List<object?>(),
            ["armies"] = new List<object?>(), ["wars"] = new List<object?>(),
            ["price"] = new JsObject(), ["pricePrev"] = new JsObject(),
            ["log"] = new List<object?>(), ["msgs"] = new List<object?>(), ["cbs"] = new List<object?>(),
            ["ev"] = new JsObject(), ["gp"] = new List<object?>(), ["stats"] = new JsObject(),
        };
        var state = new State(g);
        var world = (JsObject)Tables.Data["WORLD"]!;
        foreach (var spec in ((List<object?>)world["nats"]!).Cast<JsObject>())
            state.Nations[Js.Str(spec.Get("tag"))] = Events.MkNation(state, spec);
        BuildProvinces(state, world);
        state.RebuildPList();
        g["plist"] = state.PList.Cast<object?>().ToList();
        RailsAndForts(state);
        Prices(state);
        NewGameStart.StartingRelations(state);
        foreach (var (_, value) in state.Nations) StartForces(state, (JsObject)value!);
        foreach (var (_, value) in state.Nations) SpreadForces(state, (JsObject)value!);
        foreach (var (_, value) in state.Nations) Military.StartLeaders(state, (JsObject)value!);
        NewGameStart.StartingAlliances(state);
        NewGameStart.MexicoTexasWar(state);
        if (!string.IsNullOrEmpty(player) && Helpers.C(state, player) is { } seat) seat["ai"] = false;
        Calibration.Calibrate(state);
        Economy.SeedCash(state);
        for (var i = 0; i < 4; i++) EconCore.Month(state, warm: true);
        Prices(state);
        for (var round = 0; round < 3; round++)
        {
            EconCore.Month(state, warm: true);
            AdjustTaxes(state);
        }
        for (var i = 0; i < 2; i++) EconCore.Month(state, warm: true);
        Finish(state);
        return state;
    }

    private static void BuildProvinces(State state, JsObject world)
    {
        foreach (var w in ((List<object?>)world["provs"]!).Cast<JsObject>())
        {
            var id = Js.Str(w.Get("id"));
            var owner = w.Get("o");
            var flags = Js.Str(w.Get("f"));
            var province = new JsObject
            {
                ["id"] = w.Get("id"), ["n"] = w.Get("n"), ["o"] = owner, ["ctl"] = owner,
                ["x"] = w.Get("x"), ["y"] = w.Get("y"), ["t"] = w.Get("t"),
                ["farm"] = w.Get("farm"), ["mine"] = w.Get("mine"), ["pop"] = w.Get("pop"),
                ["c"] = w.Get("c"), ["mc"] = w.Get("mc"), ["mp"] = w.Get("mp"), ["f"] = w.Get("f"),
                ["sea"] = w.Get("sea"), ["rail"] = 0.0, ["fort"] = 0.0,
                ["port"] = Js.Truthy(w.Get("sea")) ? 1.0 : 0.0,
                ["core"] = Js.Truthy(owner) ? new List<object?> { owner } : new List<object?>(),
                ["un"] = 0.0, ["occ"] = 0.0, ["build"] = new List<object?>(), ["rebels"] = 0.0,
                ["col"] = flags.Contains('U') ? 0.0 : 1.0, ["waste"] = flags.Contains('W'),
            };
            ((JsObject)state.G["prov"]!)[id] = province;
            if (Js.Truthy(owner) && Helpers.C(state, Js.Str(owner)) is { } country) GenPops(province, country);
            else UnownedPops(province, w);
        }
    }

    private static void UnownedPops(JsObject province, JsObject w)
    {
        province["pops"] = new List<object?>();
        var pop = Js.Num(w.Get("pop"));
        var culture = Js.Str(w.Get("c"));
        if (!Js.Truthy(province.Get("waste")) && pop > 0)
        {
            var pops = (List<object?>)province["pops"]!;
            pops.Add(MkPop("FAR", culture, pop * .93, .02, FarmersIdeo(.6, .4)));
            pops.Add(MkPop("LAB", culture, pop * .05, .02, FarmersIdeo(.6, .4)));
            pops.Add(MkPop("ARI", culture, pop * .02, .05, FarmersIdeo(.7, .3)));
        }
        province["factories"] = new List<object?>();
        province["farmCap"] = pop;
        province["mineCap"] = pop * .05;
    }

    private static JsObject FarmersIdeo(double reactionary, double conservative) => new()
    {
        ["REA"] = reactionary, ["CON"] = conservative, ["LIB"] = 0.0,
        ["SOC"] = 0.0, ["ANL"] = 0.0, ["COM"] = 0.0, ["FAS"] = 0.0,
    };

    private static void RailsAndForts(State state)
    {
        foreach (var province in state.PList)
        {
            var id = Js.Str(province.Get("id"));
            var owner = province.Get("o");
            if (Js.Truthy(owner) && Helpers.C(state, Js.Str(owner)) is { } country)
            {
                var factories = WorldFac(id).Count > 0;
                if (Js.Truthy(country.Get("civ")) && (factories || Js.Num(province.Get("pop")) > 4000))
                    province["rail"] = factories ? 1.0 : 0.0;
                if (RailsAtStart.TryGetValue(Js.Str(owner), out var rails) && rails.Contains(id))
                    province["rail"] = 1.0;
                province["fort"] = Js.StrictEquals(id, country.Get("cap")) ? 2.0
                    : Js.StrictEquals(province.Get("t"), "m") ? 1.0 : 0.0;
            }
            else
            {
                province["fort"] = Js.StrictEquals(province.Get("t"), "m") ? 1.0 : 0.0;
            }
        }
    }

    private static void Prices(State state)
    {
        var goods = (JsObject)Tables.Get("GOODS");
        var price = (JsObject)state.G["price"]!;
        var previous = (JsObject)state.G["pricePrev"]!;
        foreach (var key in Tables.List("GK"))
        {
            var id = Js.Str(key);
            var value = Js.Num(((JsObject)goods[id]!).Get("p"));
            price[id] = value;
            previous[id] = value;
        }
    }

    private static void AdjustTaxes(State state)
    {
        foreach (var (_, value) in state.Nations)
        {
            var country = (JsObject)value!;
            var stats = (JsObject)country["stat"]!;
            var income = Js.Or0(stats.Get("taxes")) + Js.Or0(stats.Get("tariffs"));
            var spending = Js.Or0(stats.Get("pay")) + Js.Or0(stats.Get("gov"));
            if (!(income > 0)) continue;
            var scale = Helpers.Clamp(spending * 1.03 / income, .2, 3);
            var taxes = (List<object?>)country["tax"]!;
            for (var i = 0; i < taxes.Count; i++)
                taxes[i] = Helpers.Clamp(Js.Num(taxes[i]) * scale, .02, .8);
        }
    }

    private static void Finish(State state)
    {
        foreach (var (_, value) in state.Nations)
        {
            var country = (JsObject)value!;
            var stats = (JsObject)country["stat"]!;
            country["tr"] = Math.Max(50, Js.Or0(stats.Get("taxes")) * 3);
            country["inv"] = 0.0;
            country["debt"] = 0.0;
            stats["lit"] = LitOf(state, country);
        }
        Diplomacy.RankPowers(state);
        EnsureExt(state.G);
    }

    private static double LitOf(State state, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        double weighted = 0, total = 0;
        foreach (var province in state.PList)
        {
            if (!Js.StrictEquals(province.Get("o"), tag)) continue;
            foreach (var pop in ((List<object?>)province["pops"]!).OfType<JsObject>())
            {
                weighted += Js.Num(pop.Get("lit")) * Js.Num(pop.Get("n"));
                total += Js.Num(pop.Get("n"));
            }
        }
        return total != 0 ? weighted / total : 0;
    }

    /// <summary>startForces(c): the starting land, fleet and historical extra armies.</summary>
    public static void StartForces(State state, JsObject c)
    {
        var tag = Js.Str(c.Get("tag"));
        var cap = Js.Str(c.Get("cap"));
        var civ = Js.Truthy(c.Get("civ"));
        var b = Math.Max(1, Helpers.Round(Helpers.PopOf(state, tag) * (civ ? .0045 : .0022) / 3));
        var nb = Math.Min(b, civ ? 60 : 40);
        var inf = Math.Max(1, Helpers.Round(nb * .7));
        var cav = Helpers.Round(nb * .18);
        var art = Math.Max(0, nb - inf - cav);
        MkArmy(state, tag, cap, [("inf", (int)inf), ("cav", (int)cav), ("art", (int)art)], false);
        if (Navies.TryGetValue(tag, out var navy) && Js.Truthy(Helpers.P(state, cap)?.Get("sea")))
            MkArmy(state, tag, cap, [("mow", navy.Mow), ("frig", navy.Frig), ("clip", navy.Clip)], true);
        if (Extras.TryGetValue(tag, out var extras))
            foreach (var (loc, i, cv, a) in extras) MkArmy(state, tag, loc, [("inf", i), ("cav", cv), ("art", a)], false);
    }

    /// <summary>spreadForces(c): spread the nation's land army over its own provinces by supply.</summary>
    public static void SpreadForces(State state, JsObject c)
    {
        var tag = Js.Str(c.Get("tag"));
        var cap = Js.Str(c.Get("cap"));
        var armies = (List<object?>)state.G["armies"]!;
        var mine = armies.OfType<JsObject>().Where(a => Js.StrictEquals(a.Get("o"), tag) &&
            !Js.Truthy(a.Get("naval")) && !Js.Truthy(a.Get("reb")) && ((List<object?>)a["u"]!).Count > 0).ToList();
        if (mine.Count == 0) return;
        var prs = state.PList.Where(p => Js.StrictEquals(p.Get("o"), tag) && Js.StrictEquals(p.Get("ctl"), tag) &&
                !Js.Truthy(p.Get("waste")))
            .Select(p => (P: p, L: Military.SupplyLimit(p)))
            .Select(x => (P: x.P, L: x.L, Sc: (Js.StrictEquals(x.P.Get("id"), cap) ? 1e6 : 0) + x.L * 4 +
                Js.Num(x.P.Get("pop")) / 800 - Dist(state, cap, Js.Str(x.P.Get("id"))) / 40 +
                (World.Map.Adj[Js.Str(x.P.Get("id"))].Any(v => Helpers.P(state, v) is { } q &&
                    Js.Truthy(q.Get("o")) && !Js.StrictEquals(q.Get("o"), tag)) ? 3 : 0)))
            .OrderByDescending(x => x.Sc).ToList();
        if (prs.Count == 0) return;
        var room = prs.ToDictionary(x => Js.Str(x.P.Get("id")), x => x.L, StringComparer.Ordinal);
        var pool = new List<object?>();
        foreach (var army in mine)
        {
            var loc = Js.Str(army.Get("loc"));
            var units = (List<object?>)army["u"]!;
            if (Js.StrictEquals(loc, cap) || !room.ContainsKey(loc) || room[loc] <= 0)
            {
                pool.AddRange(units);
                units.Clear();
            }
            else
            {
                var keep = (int)Math.Min(units.Count, room[loc]);
                pool.AddRange(units.Skip(keep));
                units.RemoveRange(keep, units.Count - keep);
                room[loc] -= keep;
            }
        }
        var counts = pool.OfType<JsObject>().GroupBy(u => Js.Str(u.Get("k"))).ToDictionary(g => g.Key, g => g.Count());
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        var order = pool.OfType<JsObject>().Select(u =>
        {
            var kind = Js.Str(u.Get("k"));
            seen[kind] = seen.GetValueOrDefault(kind) + 1;
            return (Key: (double)seen[kind] / counts[kind], Unit: u);
        }).OrderBy(x => x.Key).Select(x => x.Unit).ToList();
        var quota = new Dictionary<string, int>(StringComparer.Ordinal);
        var left = order.Count;
        if (left <= room.Values.Sum())
        {
            foreach (var x in prs)
            {
                var n = (int)Math.Min(room[Js.Str(x.P.Get("id"))], left);
                quota[Js.Str(x.P.Get("id"))] = n;
                left -= n;
            }
        }
        else
        {
            var total = prs.Sum(x => x.L);
            var placed = 0;
            foreach (var x in prs)
            {
                var n = (int)Math.Floor(order.Count * x.L / total);
                quota[Js.Str(x.P.Get("id"))] = n;
                placed += n;
            }
            foreach (var x in prs)
            {
                if (placed >= order.Count) break;
                var id = Js.Str(x.P.Get("id"));
                quota[id]++;
                placed++;
            }
            foreach (var x in prs)
            {
                var id = Js.Str(x.P.Get("id"));
                var kept = armies.OfType<JsObject>().Where(a => Js.StrictEquals(a.Get("o"), tag) &&
                    Js.StrictEquals(a.Get("loc"), id) && !Js.Truthy(a.Get("naval")) &&
                    ((List<object?>)a["u"]!).Count > 0).Sum(a => ((List<object?>)a["u"]!).Count);
                quota[id] = Math.Max(0, quota[id] - kept);
            }
        }
        var index = 0;
        foreach (var x in prs)
        {
            var id = Js.Str(x.P.Get("id"));
            var n = quota.GetValueOrDefault(id);
            if (n <= 0) continue;
            var army = ArmyAt(armies, tag, id);
            if (army is null)
            {
                army = Military.NewArmy(state, tag, id, false);
                armies.Add(army);
            }
            ((List<object?>)army["u"]!).AddRange(order.Skip(index).Take(n));
            index += n;
        }
        if (index < order.Count)
        {
            var id = Js.Str(prs[0].P.Get("id"));
            var army = ArmyAt(armies, tag, id);
            if (army is null)
            {
                army = Military.NewArmy(state, tag, id, false);
                armies.Add(army);
            }
            ((List<object?>)army["u"]!).AddRange(order.Skip(index));
        }
        state.G["armies"] = armies.Where(a => ((List<object?>)((JsObject)a!)["u"]!).Count > 0).ToList();
    }

    private static void MkArmy(State state, string tag, string loc, (string Kind, int Count)[] comp, bool naval)
    {
        var army = Military.NewArmy(state, tag, loc, naval);
        var units = (List<object?>)army["u"]!;
        foreach (var (kind, count) in comp)
            for (var i = 0; i < count; i++) units.Add(new JsObject { ["k"] = kind, ["str"] = 1.0, ["org"] = 1.0 });
        ((List<object?>)state.G["armies"]!).Add(army);
    }

    private static JsObject? ArmyAt(List<object?> armies, string tag, string loc) =>
        armies.OfType<JsObject>().FirstOrDefault(a => Js.StrictEquals(a.Get("o"), tag) &&
            Js.StrictEquals(a.Get("loc"), loc) && !Js.Truthy(a.Get("naval")) && !Js.Truthy(a.Get("reb")));

    private static double Dist(State state, string a, string b) =>
        World.Hypot(Js.Num(Helpers.P(state, a)!.Get("x")) - Js.Num(Helpers.P(state, b)!.Get("x")),
            Js.Num(Helpers.P(state, a)!.Get("y")) - Js.Num(Helpers.P(state, b)!.Get("y")));

    private static JsObject WorldFac(string id) =>
        ((JsObject)Tables.Data["WORLD"]!)["fac"] is JsObject fac && fac.Get(id) is JsObject row ? row : new JsObject();
}

