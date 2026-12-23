#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// B609: what the old Works, Economy and Research pages worked out on the spot (src/ui3.js pgEco, src/ui4.js
/// pgTech, src/ui9.js wbEval). Built only when one of those menus is open, and it leaves the state as it found it.
/// </summary>
public static class MenuViews
{
    public static JsObject? Build(State state, string page)
    {
        if (state.Player is not string player || Helpers.C(state, player) is not { } country) return null;
        // bldVal caches the fleet count on the nation; a screen must not change what is saved or hashed.
        var had = country.ContainsKey("_fl");
        var fleet = country.Get("_fl");
        try
        {
            var view = page switch
            {
                "works" => Works(state, country),
                "eco" => Economy(state, country),
                "research" => ResearchExtras(state, country),
                _ => null,
            };
            if (view != null) view["country"] = player;
            return view;
        }
        finally
        {
            if (had) country["_fl"] = fleet;
            else country.Remove("_fl");
        }
    }

    private static JsObject Table(string name) => (JsObject)Tables.Get(name);

    private static string Name(string table, string key) =>
        Table(table).Get(key) is JsObject row ? Js.Str(row.Get("n")) : key;

    private static bool Holds(JsObject c, JsObject p) =>
        Js.StrictEquals(p.Get("o"), c.Get("tag")) && Js.StrictEquals(p.Get("ctl"), p.Get("o"))
        && !Js.Truthy(p.Get("waste"));

    private static IEnumerable<JsObject> Items(object? list) =>
        (list as List<object?>)?.OfType<JsObject>() ?? Enumerable.Empty<JsObject>();

    private static string ProvinceName(State state, object? id) =>
        id is string key && Helpers.P(state, key) is { } p ? Js.Str(p.Get("n")) : Js.Str(id);

    // ---- Works ----

    private static JsObject Works(State state, JsObject c)
    {
        var tag = Js.Str(c.Get("tag"));
        var mine = Helpers.ProvsOf(state, tag);
        var queue = Items(c.Get("bq")).ToList();
        var bld = Table("BLD");
        var keys = new List<string> { "rail" };
        keys.AddRange(bld.Keys);
        var slots = Buildings.BuildSlots(state, c);
        var active = Buildings.BldActive(state, c);
        var railMax = Buildings.RailMax(c);

        var counts = keys.ToDictionary(k => k, _ => 0.0);
        var provinces = new List<object?>();
        foreach (var p in mine.Where(p => !Js.Truthy(p.Get("waste")))
            .OrderBy(p => Js.Str(p.Get("n")), StringComparer.Ordinal))
        {
            var cells = new JsObject();
            foreach (var k in keys)
            {
                var cell = k == "rail" ? RailCell(state, c, p, railMax) : BuildingCell(state, c, p, k, queue);
                if (Js.Str(cell.Get("st")) == "can") counts[k]++;
                cells[k] = cell;
            }
            provinces.Add(new JsObject { ["id"] = p.Get("id"), ["n"] = p.Get("n"), ["cells"] = cells });
        }

        var kinds = new List<object?>();
        foreach (var k in keys)
        {
            var row = k == "rail" ? null : (JsObject)bld[k]!;
            var group = row == null ? "rail" : Js.Str(row.Get("grp"));
            var text = row == null ? "Faster marches and more output from the province it runs through."
                : Js.Str(row.Get("d")).Split(". ")[0].TrimEnd('.') + ".";
            kinds.Add(new JsObject
            {
                ["k"] = k, ["n"] = row == null ? "Railway" : row.Get("n"), ["grp"] = group, ["d"] = text,
                ["max"] = row == null ? railMax : Js.Num(row.Get("max")), ["count"] = counts[k],
                ["months"] = row == null ? Helpers.Round(1 / Projects.BuildRate) : Projects.Or(row.Get("m"), 10),
            });
        }

        double spend = 0;
        var prices = (JsObject)state.G["price"]!;
        foreach (var p in mine)
            foreach (var b in Items(p.Get("build")))
            {
                var cost = Projects.CostOf(b);
                if (b.Get("left") is not JsObject left) continue;
                foreach (var (good, amount) in left)
                {
                    if (!cost.ContainsKey(good)) continue;
                    spend += Math.Min(Math.Max(0, Js.Num(amount)), Projects.MonthlyOrder(b, good))
                        * Js.Or0(prices.Get(good));
                }
            }

        return new JsObject
        {
            ["treasury"] = c.Get("tr"), ["spend"] = spend, ["slots"] = slots, ["active"] = active,
            ["waiting"] = (double)queue.Count, ["capital"] = c.Get("cap"), ["kinds"] = kinds,
            ["provinces"] = provinces, ["orders"] = Orders(state, c, mine, queue), ["great"] = Great(state, c),
        };
    }

    private static JsObject Cell(double level, double max) => new()
    {
        ["lv"] = level, ["max"] = max, ["st"] = "need", ["txt"] = "", ["cost"] = 0.0,
    };

    private static JsObject RailCell(State state, JsObject c, JsObject p, double max)
    {
        var cell = Cell(Js.Num(p.Get("rail")), max);
        var materials = Projects.RailCost();
        cell["C"] = materials;
        cell["cost"] = Buildings.BldMoney(state, materials);
        var building = Items(p.Get("build")).FirstOrDefault(x => Js.StrictEquals(x.Get("k"), "rail"));
        if (building != null) return Underway(cell, building);
        var can = Buildings.RailCan(c, p);
        if (Js.Truthy(can.Get("ok"))) { cell["st"] = "can"; cell["txt"] = "can build"; }
        else if (max > 0 && Js.Num(p.Get("rail")) >= max) { cell["st"] = "max"; cell["txt"] = "at maximum"; }
        else cell["txt"] = can.Get("why");
        return cell;
    }

    private static JsObject BuildingCell(State state, JsObject c, JsObject p, string k, List<JsObject> queue)
    {
        var row = (JsObject)Table("BLD")[k]!;
        var level = Buildings.Level(p, k);
        var max = Js.Num(row.Get("max"));
        var cell = Cell(level, max);
        var unfit = Buildings.OkWhy(p, k);
        if (unfit != null && level == 0) { cell["st"] = "na"; cell["txt"] = unfit; return cell; }
        var building = Items(p.Get("build")).FirstOrDefault(x =>
            Js.StrictEquals(x.Get("k"), "bld") && Js.StrictEquals(x.Get("b"), k));
        if (building != null) return Underway(cell, building);
        var place = queue.FindIndex(o => Js.StrictEquals(o.Get("p"), p.Get("id")) && Js.StrictEquals(o.Get("b"), k));
        if (place >= 0) { cell["st"] = "queued"; cell["txt"] = "queued #" + (place + 1); return cell; }
        if (level >= max) { cell["st"] = "max"; cell["txt"] = "at maximum"; return cell; }
        var can = Buildings.BldCan(state, c, p, k);
        var materials = Buildings.BldCost(p, k);
        cell["C"] = materials;
        cell["cost"] = Buildings.BldMoney(state, materials);
        if (!Js.Truthy(can.Get("ok"))) { cell["txt"] = can.Get("why"); return cell; }
        var pay = Buildings.BldPay(state, c, p, k);
        cell["st"] = "can";
        cell["txt"] = "can build";
        cell["val"] = pay.Get("val");
        cell["net"] = pay.Get("net");
        cell["yrs"] = Js.Num(pay.Get("net")) > 0 ? pay.Get("yrs") : null;
        cell["why"] = pay.Get("why");
        return cell;
    }

    private static double Progress(JsObject project)
    {
        var cost = Projects.CostOf(project);
        double total = 0, left = 0;
        var remaining = project.Get("left") as JsObject;
        foreach (var (good, amount) in cost)
        {
            total += Js.Num(amount);
            left += Math.Max(0, Js.Or0(remaining?.Get(good)));
        }
        return total > 0 ? Math.Clamp(1 - left / total, 0, 1) : 0;
    }

    private static JsObject Underway(JsObject cell, JsObject project)
    {
        var done = Progress(project);
        cell["st"] = "building";
        cell["pct"] = done;
        cell["txt"] = "building " + Helpers.Round(done * 100) + "%";
        return cell;
    }

    private static string ProjectName(JsObject b) => Js.Str(b.Get("k")) switch
    {
        "bld" => Name("BLD", Js.Str(b.Get("b"))),
        "rail" => "Railway",
        "fac" => Name("GOODS", Js.Str(b.Get("g"))) + " works",
        "upg" => Name("GOODS", Js.Str(b.Get("g"))) + " works, new methods",
        _ => "Project",
    };

    private static string ProjectKind(JsObject b) => Js.Str(b.Get("k")) switch
    {
        "bld" => Js.Str(b.Get("b")),
        "rail" => "rail",
        _ => "works",
    };

    private static JsObject Orders(State state, JsObject c, List<JsObject> mine, List<JsObject> queue)
    {
        var tag = c.Get("tag");
        var ledger = state.G.Get("constructionLedger") as JsObject ?? new JsObject();
        var going = new List<object?>();
        foreach (var p in mine)
            foreach (var b in Items(p.Get("build")))
            {
                if (Js.StrictEquals(b.Get("k"), "upg")) continue;
                var done = Progress(b);
                var months = Js.StrictEquals(b.Get("k"), "bld")
                    ? Projects.Or(((JsObject)Table("BLD")[Js.Str(b.Get("b"))]!).Get("m"), 10) : 1 / Projects.BuildRate;
                var account = b.Get("ledgerId") is { } id ? ledger.Get(Js.Str(id)) as JsObject : null;
                going.Add(new JsObject
                {
                    ["k"] = ProjectKind(b), ["nm"] = ProjectName(b), ["p"] = p.Get("id"), ["pn"] = p.Get("n"),
                    ["pr"] = done, ["left"] = Math.Max(1, Math.Ceiling((1 - done) * months - 1e-9)),
                    ["paid"] = Js.Or0(account != null ? account.Get("paid") : b.Get("paid")),
                    ["late"] = b.Get("lastProgress") is JsObject last && Js.Truthy(last.Get("delayed")),
                });
            }

        var waiting = new List<object?>();
        for (var i = 0; i < queue.Count; i++)
        {
            var kind = Js.Str(queue[i].Get("b"));
            waiting.Add(new JsObject
            {
                ["id"] = queue[i].Get("id"), ["k"] = kind, ["nm"] = Name("BLD", kind), ["p"] = queue[i].Get("p"),
                ["pn"] = ProvinceName(state, queue[i].Get("p")), ["i"] = (double)i, ["n"] = (double)queue.Count,
            });
        }

        var finished = new List<object?>();
        foreach (var w in Items(c.Get("completedWorks")).Where(w => Js.Num(w.Get("t")) >= state.T - 12).Reverse())
        {
            var kind = Js.Str(w.Get("kind"));
            var account = ledger.Select(x => x.Value).OfType<JsObject>().FirstOrDefault(a => w.Get("orderId") != null
                && Js.StrictEquals(a.Get("orderId"), w.Get("orderId"))
                && Js.StrictEquals(a.Get("province"), w.Get("province"))
                && Js.StrictEquals(a.Get("owner"), tag) && Js.StrictEquals(a.Get("status"), "Completed"));
            var known = Table("BLD").ContainsKey(kind);
            finished.Add(new JsObject
            {
                ["k"] = known || kind == "rail" ? kind : "works",
                ["nm"] = known ? Name("BLD", kind) : kind == "rail" ? "Railway"
                    : w.Get("good") is string good ? Name("GOODS", good) + " works" : "Project",
                ["p"] = w.Get("province"), ["pn"] = ProvinceName(state, w.Get("province")),
                ["paid"] = Js.Or0(account != null ? account.Get("paid") : w.Get("paid")),
                ["date"] = Helpers.DateStr((int)Js.Num(w.Get("t"))),
            });
        }
        return new JsObject { ["going"] = going, ["wait"] = waiting, ["done"] = finished };
    }

    private static List<object?> Great(State state, JsObject c)
    {
        var rows = new List<object?>();
        var year = Helpers.YearOf(state.T);
        foreach (var w in Tables.List("GW").OfType<JsObject>())
        {
            var status = Buildings.GwState(state, c, w);
            var from = Js.Num(w.Get("y"));
            if (status == "done") continue;
            if (Js.Truthy(w.Get("fair")) ? from > Math.Floor(year / 10.0) * 10 : status == "date" && from > year + 15)
                continue;
            var work = (c.Get("gw") as JsObject)?.Get(Js.Str(w.Get("id"))) as JsObject;
            rows.Add(new JsObject
            {
                ["id"] = w.Get("id"), ["n"] = w.Get("n"), ["d"] = w.Get("d"), ["cost"] = w.Get("cost"),
                ["months"] = w.Get("m"), ["year"] = from, ["first"] = Js.Truthy(w.Get("uniq")), ["st"] = status,
                ["left"] = work?.Get("left"),
            });
        }
        return rows;
    }

    // ---- Economy ----

    private static JsObject Economy(State state, JsObject c)
    {
        var tag = Js.Str(c.Get("tag"));
        var stat = c.Get("stat") as JsObject ?? new JsObject();
        var workers = stat.Get("N") as JsObject ?? new JsObject();
        var mine = Helpers.ProvsOf(state, tag);
        var types = Table("PTYPES");
        double people = 0, life = 0, everyday = 0;
        var levels = new Dictionary<string, double>(StringComparer.Ordinal);
        var projects = new List<object?>();
        var households = new List<object?>();
        foreach (var p in mine)
        {
            foreach (var pop in Items(p.Get("pops")))
            {
                if (types.Get(Js.Str(pop.Get("t"))) is not JsObject type || Js.Num(type.Get("s")) != 0) continue;
                var n = Js.Num(pop.Get("n"));
                people += n;
                life += Js.Or0(pop.Get("ld")) * n;
                everyday += Js.Or0(pop.Get("ed")) * n;
            }
            foreach (var f in Items(p.Get("factories")))
                if (Js.Num(f.Get("lv")) > 0)
                    levels[Js.Str(f.Get("g"))] = levels.GetValueOrDefault(Js.Str(f.Get("g"))) + Js.Num(f.Get("lv"));
            foreach (var b in Items(p.Get("build")))
                projects.Add(new JsObject { ["nm"] = ProjectName(b), ["pn"] = p.Get("n"), ["pr"] = Progress(b) });
            var house = Society.Households(p);
            house["n"] = p.Get("n");
            households.Add(house);
        }

        var factories = new List<object?>();
        foreach (var (good, total) in levels.OrderByDescending(x => x.Value))
            factories.Add(new JsObject
                { ["n"] = Name("GOODS", good), ["lv"] = total, ["margin"] = Investment.FacMargin(state, c, good) });

        var prices = (JsObject)state.G["price"]!;
        var previous = state.G.Get("pricePrev") as JsObject;
        var shares = c.Get("impSh") as JsObject;
        var fill = c.Get("fill") as JsObject;
        var market = new List<object?>();
        foreach (var good in Tables.List("GK").OfType<string>())
        {
            if (!Investment.GoodOk(c, good)) continue;
            var basis = Js.Num(((JsObject)Table("GOODS")[good]!).Get("p"));
            market.Add(new JsObject
            {
                ["g"] = good, ["n"] = Name("GOODS", good), ["price"] = prices.Get(good),
                ["against"] = Js.Num(prices.Get(good)) / basis,
                ["change"] = Js.Num(prices.Get(good)) / Projects.Or(previous?.Get(good), Js.Num(prices.Get(good))) - 1,
                ["imported"] = Js.Or0(shares?.Get(good)),
                ["short"] = fill?.Get(good) is double share && share < .95,
            });
        }

        var history = state.G.Get("hist") as JsObject;
        var own = (history?.Get("n") as JsObject)?.Get(tag) as JsObject;
        var sphere = c.Get("sphere") is string lead && Helpers.C(state, lead) is { } leader
            ? "We are in the sphere of " + Js.Str(leader.Get("n")) + ": its goods reach us first and pay no tariff."
            : "Spheres of the Great Powers trade among themselves without tariffs.";
        return new JsObject
        {
            ["income"] = Js.Or0(stat.Get("gdp")) * 12, ["invest"] = Js.Or0(c.Get("inv")),
            ["imports"] = Js.Or0(stat.Get("imp")), ["exports"] = Js.Or0(stat.Get("exp")),
            ["workers"] = Js.Or0(workers.Get("CRA")), ["immigrants"] = Js.Or0(stat.Get("immig")),
            ["life"] = people > 0 ? life / people : 1, ["everyday"] = people > 0 ? everyday / people : 0,
            ["interest"] = Js.Or0(stat.Get("interest")), ["debtChange"] = Js.Or0(stat.Get("debtChange")),
            ["dividendsIn"] = Js.Or0(stat.Get("dividendsIn")), ["dividendsOut"] = Js.Or0(stat.Get("dividendsOut")),
            ["debt"] = Js.Or0(c.Get("debt")), ["treasury"] = c.Get("tr"),
            ["policy"] = c.Get("importPolicy") is string policy ? policy : "balanced",
            ["slots"] = Buildings.BuildSlots(state, c), ["projects"] = projects, ["factories"] = factories,
            ["market"] = market, ["bought"] = TradeRows(state, c.Get("_tIm")), ["sold"] = TradeRows(state, c.Get("_tEx")),
            ["traded"] = c.Get("_tIm") is JsObject, ["sphere"] = sphere, ["households"] = households,
            ["incomeHistory"] = CampaignViewSheets.Clone(own?.Get("inc")) ?? new List<object?>(),
            ["priceHistory"] = CampaignViewSheets.Clone(history?.Get("pr")) ?? new JsObject(),
        };
    }

    /// <summary>tradeRows (src/ui3.js): the seven biggest flows of the month, by value.</summary>
    private static List<object?> TradeRows(State state, object? flows)
    {
        if (flows is not JsObject goods) return new List<object?>();
        var prices = (JsObject)state.G["price"]!;
        return goods.Select(row =>
            {
                var pair = row.Value as List<object?>;
                var price = Js.Or0(prices.Get(row.Key));
                return (Good: row.Key, Value: pair == null ? 0 : Js.Or0(pair[0]) * price,
                    Sphere: pair == null || pair.Count < 2 ? 0 : Js.Or0(pair[1]) * price);
            })
            .OrderByDescending(row => row.Value).Take(7)
            .Select(row => (object?)new JsObject
            {
                ["n"] = Name("GOODS", row.Good), ["value"] = row.Value, ["sphere"] = row.Sphere > row.Value * .05,
            }).ToList();
    }

    // ---- Research ----

    private static JsObject ResearchExtras(State state, JsObject c)
    {
        var rows = new List<object?>();
        var builds = Js.Num(((JsObject)Table("ECON")[Js.Str(c.Get("econ"))]!).Get("build")) > 0;
        foreach (var p in Helpers.ProvsOf(state, Js.Str(c.Get("tag"))))
        {
            if (!builds || !Holds(c, p)) continue;
            var list = p.Get("factories") as List<object?> ?? new List<object?>();
            for (var i = 0; i < list.Count && rows.Count < 6; i++)
            {
                if (list[i] is not JsObject f || !Js.StrictEquals(f.Get("own"), "state") || !Projects.UpgCan(c, p, f))
                    continue;
                var good = Js.Str(f.Get("g"));
                var method = Projects.Or(f.Get("m"), 0);
                var names = (List<object?>)Projects.MethOf(good)["n"]!;
                rows.Add(new JsObject
                {
                    ["p"] = p.Get("id"), ["i"] = (double)i, ["n"] = Name("GOODS", good), ["pn"] = p.Get("n"),
                    ["method"] = method < names.Count ? names[(int)method] : "", ["cost"] = Projects.UpgCost(f),
                    ["gain"] = .2 / (1 + .2 * method),
                });
            }
        }
        return new JsObject { ["adoption"] = rows };
    }
}
