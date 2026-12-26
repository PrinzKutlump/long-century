#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>Great works: gwState, startGW, gwMonth and their helpers (src/build.js 174-195).</summary>
public static partial class Buildings
{
    private static readonly Lazy<Dictionary<string, string>> NationTagsByName = new(() =>
    {
        var world = (JsObject)Tables.Get("WORLD");
        var tags = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in ((List<object?>)world["nats"]!).Cast<JsObject>())
            tags[Js.Str(row.Get("n"))] = Js.Str(row.Get("tag"));
        return tags;
    });

    private static string NationTag(string name) => NationTagsByName.Value[name];

    /// <summary>gwState(c,w): done, building, date, cond or ok (src/build.js 174).</summary>
    public static string GwState(State state, JsObject c, JsObject w)
    {
        var id = Js.Str(w.Get("id"));
        var done = state.G.Get("gwDone") as JsObject;
        if (done?.Get(id) is List<object?> list &&
            (Js.Truthy(w.Get("uniq")) || list.Any(x => Js.StrictEquals(x, c.Get("tag"))))) return "done";
        if ((c.Get("gw") as JsObject)?.ContainsKey(id) == true) return "building";
        if (Helpers.YearOf(state.T) < Js.Num(w.Get("y"))) return "date";
        return GwOk(state, c, id) ? "ok" : "cond";
    }

    /// <summary>startGW(c,id): begin a great work (src/build.js 175).</summary>
    public static JsObject GwStart(State state, JsObject c, string id)
    {
        var w = GwRow(id);
        var st = GwState(state, c, w);
        if (st != "ok")
            return new JsObject
            {
                ["ok"] = false,
                ["txt"] = st switch
                {
                    "done" => "Already built.",
                    "date" => "Not before " + Js.Str(w.Get("y")) + ".",
                    "building" => "Already under way.",
                    _ => "We do not meet the conditions.",
                },
            };
        if (c.Get("gw") is not JsObject works)
        {
            works = new JsObject();
            c["gw"] = works;
        }
        var months = Js.Num(w.Get("m"));
        works[id] = new JsObject { ["left"] = months, ["pay"] = Js.Num(w.Get("cost")) / months };
        return new JsObject
            { ["ok"] = true, ["txt"] = Js.Str(w.Get("n")) + ": work begins. " + Js.Str(months) + " months." };
    }

    private static readonly string[] SuezPowers = { NationTag("United Kingdom"), NationTag("France") };

    private static JsObject GwRow(string id) =>
        Tables.List("GW").OfType<JsObject>().First(w => Js.StrictEquals(w.Get("id"), id));

    private static bool GwOk(State state, JsObject c, string id)
    {
        var tag = Js.Str(c.Get("tag"));
        var civ = Js.Truthy(c.Get("civ"));
        bool Tech(string t) => Js.Truthy((c.Get("tech") as JsObject)?.Get(t));
        bool Own(string pid) => Js.StrictEquals(Helpers.P(state, pid)?.Get("o"), tag);
        bool Any(params string[] ids) => ids.Any(Own);
        bool All(params string[] ids) => ids.All(Own);
        bool Free() => Diplomacy.IsGreatPower(state, tag) || !Js.Truthy(c.Get("ai"));
        switch (id)
        {
            case "exhib": return civ && CapPop(state, c) > 2000 && Free();
            case "telegraph": return civ && Any("LON", "NYC", "QUE");
            case "suez": return civ && SuezEligible(state, tag);
            case "transcon": return civ && Own("STL") && Any("SFO", "ORG", "PLN");
            case "capital": return civ;
            case "metro": return civ && CapPop(state, c) > 4000;
            case "gotthard": return civ && Any("ZUR", "PIE", "LOM");
            case "kiel": return civ && Own("SLH");
            case "eiffel": return civ && CapPop(state, c) > 3000 && Free();
            case "baghdad": return civ && All("IST", "BAG");
            case "transsib": return civ && All("URA", "OMS", "IRK");
            case "panama": return civ && PanamaEligible(state, tag);
            case "univ": return true;
            case "mtcenis": return civ && Tech("rail1") && Any("PIE", "LYO");
            case "ring": return civ && Tech("realism") && Own("VIE");
            case "tokyo": return civ && Tech("rail1") && Own("EDO");
            case "india": return civ && Tech("rail1") && All("CAL", "DEL", "BOM");
            case "brooklyn": return civ && Tech("bessemer") && Own("NYC");
            case "liberty": return civ && Tech("bessemer") && Own("NYC");
            case "cpr": return civ && Tech("rail2") && All("TOR", "RUP", "ORG");
            case "aswan": return civ && Tech("bessemer") && Own("ASW");
            case "nobel": return civ && Tech("darwin") && Own("STO");
            case "hejaz": return civ && Tech("rail3") && All("DAM", "MEC");
            case "cape":
                return civ && Tech("rail3") &&
                    GwOwn(state, tag, "CPT", "TRV", "KEN", "KHA", "ASW", "CAI").Count() == 6;
            case "austral": return civ && Tech("rail3") && All("SYD", "WAU");
            case "natbank": return civ && Tech("central");
            default:
                return id.StartsWith("fair", StringComparison.Ordinal) && civ && CapPop(state, c) > 2000 &&
                    !GwHost(state, tag) && Free();
        }
    }

    private static bool SuezEligible(State state, string tag)
    {
        var owner = Helpers.P(state, "CAI")?.Get("o");
        if (!Js.Truthy(owner)) return false;
        if (Js.StrictEquals(owner, tag)) return true;
        var nation = state.Nations.Get(Js.Str(owner)) as JsObject;
        if (nation != null && Js.StrictEquals(nation.Get("sphere"), tag)) return true;
        return SuezPowers.Contains(tag) && nation != null &&
            Js.Or0((nation.Get("rel") as JsObject)?.Get(tag)) > -20;
    }

    private static bool PanamaEligible(State state, string tag)
    {
        var bog = Helpers.P(state, "BOG")?.Get("o");
        if (Js.StrictEquals(bog, tag) || Js.StrictEquals(Helpers.P(state, "GUA")?.Get("o"), tag)) return true;
        if (!Js.Truthy(bog)) return false;
        var nation = state.Nations.Get(Js.Str(bog)) as JsObject;
        return nation != null && Js.StrictEquals(nation.Get("sphere"), tag);
    }

    private static double CapPop(State state, JsObject c) =>
        Js.Num(Helpers.P(state, Js.Str(c.Get("cap")))?.Get("pop"));

    private static IEnumerable<string> GwOwn(State state, string tag, params string[] ids) =>
        ids.Where(id =>
        {
            var owner = Helpers.P(state, id)?.Get("o");
            if (!Js.Truthy(owner)) return false;
            if (Js.StrictEquals(owner, tag)) return true;
            var nation = state.Nations.Get(Js.Str(owner)) as JsObject;
            return nation != null && Js.StrictEquals(nation.Get("sphere"), tag);
        });

    private static bool GwHost(State state, string tag)
    {
        if (state.G.Get("gwDone") is not JsObject done) return false;
        foreach (var (id, entry) in done)
            if (id.StartsWith("fair", StringComparison.Ordinal) && entry is List<object?> list &&
                list.Any(x => Js.StrictEquals(x, tag))) return true;
        return false;
    }

    /// <summary>gwMonth(): pay, complete and choose great works (src/build.js 177-193).</summary>
    public static void GwMonth(State state)
    {
        foreach (var (_, row) in state.Nations)
        {
            var c = (JsObject)row!;
            if (!Js.Truthy(c.Get("alive"))) continue;
            if (c.Get("gwx") is not JsObject) c["gwx"] = new JsObject();
            if ((c.Get("_bx") as JsObject)?.Get("pres") is object bonus && Js.Truthy(bonus))
                c["pres"] = Js.Num(c.Get("pres")) + Js.Num(bonus);
            BqMonth(state, c);
            var tag = Js.Str(c.Get("tag"));
            if (state.G.Get("canal") is JsObject canal)
            {
                if (Js.StrictEquals(canal.Get("suez"), tag)) c["tr"] = Js.Num(c.Get("tr")) + 3000;
                if (Js.StrictEquals(canal.Get("panama"), tag)) c["tr"] = Js.Num(c.Get("tr")) + 4000;
            }
            if (c.Get("gw") is JsObject works)
                foreach (var id in works.Select(pair => pair.Key).ToList())
                {
                    var w = GwRow(id);
                    var work = (JsObject)works[id]!;
                    var done = state.G.Get("gwDone") as JsObject;
                    if (Js.Truthy(w.Get("uniq")) && done?.Get(id) is List<object?>)
                    {
                        works.Remove(id);
                        if (Js.StrictEquals(c.Get("tag"), state.G.Get("player")))
                            Money.Msg(state, "economy", "Another nation finished " + Js.Str(w.Get("n")) +
                                " first; our works are abandoned.");
                        continue;
                    }
                    var share = Math.Min(MoneyRules.SpendShare(state, c), Js.Num(work.Get("left"))); // broke: half the payment buys half a month of work, never more than is left
                    var pay = Js.Num(work.Get("pay")) * share;
                    if (Js.Num(c.Get("tr")) < pay) continue;
                    c["tr"] = Js.Num(c.Get("tr")) - pay;
                    work["left"] = Js.Num(work.Get("left")) - share;
                    if (Js.Num(work.Get("left")) > 0) continue;
                    c["projectDoneAt"] = state.G.Get("t");
                    works.Remove(id);
                    if (state.G.Get("gwDone") is not JsObject allDone)
                    {
                        allDone = new JsObject();
                        state.G["gwDone"] = allDone;
                    }
                    var owners = allDone.Get(id) as List<object?>;
                    var first = owners == null || owners.Count == 0;
                    if (owners == null)
                    {
                        owners = new List<object?>();
                        allDone[id] = owners;
                    }
                    owners.Add(tag);
                    GwFx(state, c, id);
                    if (Js.Truthy(w.Get("first")) && first)
                        c["pres"] = Js.Num(c.Get("pres")) + Js.Num(w.Get("first"));
                    var text = Js.Str(c.Get("n")) + " completes " + Js.Str(w.Get("n")) + ".";
                    Money.Msg(state, "economy", text);
                    ((List<object?>)state.G["log"]!).Insert(0, new JsObject { ["t"] = state.G.Get("t"), ["txt"] = text });
                }
            if (!Js.Truthy(c.Get("ai")) || state.T % 12 != (int)tag[0] % 12 || !Js.Truthy(c.Get("civ")) || MoneyRules.Broke(state, c)) continue;
            var stat = c.Get("stat") as JsObject;
            var inc = Js.Truthy(stat?.Get("inc")) ? Js.Num(stat!.Get("inc")) : 1;
            if (Js.Num(c.Get("tr")) <= inc * 6 || ((c.Get("gw") as JsObject)?.Count ?? 0) >= 1) continue;
            var pick = Tables.List("GW").OfType<JsObject>()
                .Where(w => GwState(state, c, w) == "ok" &&
                    Js.Num(w.Get("cost")) < Js.Num(c.Get("tr")) * 1.5 + inc * Js.Num(w.Get("m")) * .15)
                .OrderByDescending(w => Js.Num(w.Get("cost"))).FirstOrDefault();
            if (pick != null) GwStart(state, c, Js.Str(pick.Get("id")));
        }
    }

    private static void GwFx(State state, JsObject c, string id)
    {
        var tag = Js.Str(c.Get("tag"));
        void Pres(double n) => c["pres"] = Js.Num(c.Get("pres")) + n;
        void Gwx(string key, double n)
        {
            if (c.Get("gwx") is not JsObject g)
            {
                g = new JsObject();
                c["gwx"] = g;
            }
            g[key] = Js.Or0(g.Get(key)) + n;
        }
        void Rail(string[] ids, double n)
        {
            foreach (var pid in ids)
            {
                var p = Helpers.P(state, pid);
                if (p != null && Js.StrictEquals(p.Get("o"), c.Get("tag")))
                    p["rail"] = Js.Num(p.Get("rail")) + n;
            }
        }
        void Canal(string which)
        {
            if (state.G.Get("canal") is not JsObject canal)
            {
                canal = new JsObject();
                state.G["canal"] = canal;
            }
            canal[which] = tag;
        }
        JsObject P(string pid) => Helpers.P(state, pid)!;
        switch (id)
        {
            case "exhib": Pres(15); Gwx("research", .1); break;
            case "telegraph": Pres(10); Gwx("admin", .05); break;
            case "suez":
                Pres(25);
                AddLane(state, "CAI", "YEM", 1);
                AddLane(state, "CAI", "BOM", 2);
                AddLane(state, "CAI", "MUS", 2);
                Canal("suez");
                break;
            case "transcon": Rail(new[] { "STL", "PLN", "SFO", "ORG", "CIN" }, 2); Pres(10); break;
            case "capital":
            {
                var cap = P(Js.Str(c.Get("cap")));
                cap["hosp"] = Projects.Or(cap.Get("hosp"), 0) + 1;
                cap["un"] = Js.Max(0, Js.Num(cap.Get("un")) - 20);
                Pres(8);
                break;
            }
            case "metro":
            {
                var metro = P(Js.Str(c.Get("cap")));
                metro["rail"] = Js.Num(metro.Get("rail")) + 1;
                Gwx("capfac", .1);
                Pres(5);
                break;
            }
            case "gotthard": Rail(new[] { "ZUR", "PIE", "LOM", "STU" }, 2); Pres(8); break;
            case "kiel": AddLane(state, "SLH", "HNV", 1); AddLane(state, "SLH", "LON", 1); Pres(8); break;
            case "eiffel": Pres(20); break;
            case "baghdad": Rail(new[] { "IST", "ANK", "ERZ", "BAG", "SMY" }, 2); Pres(10); break;
            case "transsib": Rail(new[] { "URA", "OMS", "IRK", "KAZ" }, 2); Pres(15); break;
            case "panama":
                Pres(30);
                AddLane(state, "JAM", "LIM", 2);
                AddLane(state, "JAM", "SFO", 3);
                AddLane(state, "JAM", "SCL", 3);
                Canal("panama");
                break;
            case "univ":
                Gwx("research", .15);
                P(Js.Str(c.Get("cap")))["uni"] = Projects.Or(P(Js.Str(c.Get("cap"))).Get("uni"), 0) + 1;
                break;
            case "mtcenis": Rail(new[] { "PIE", "LYO" }, 2); Pres(8); break;
            case "ring":
            {
                var vie = P("VIE");
                vie["un"] = Js.Max(0, Js.Num(vie.Get("un")) - 25);
                vie["hosp"] = Projects.Or(vie.Get("hosp"), 0) + 1;
                Gwx("admin", .03);
                Pres(8);
                break;
            }
            case "tokyo": Rail(new[] { "EDO" }, 2); Rail(new[] { "OSA" }, 1); Pres(5); break;
            case "india":
                Rail(new[] { "CAL", "DEL", "BOM", "MDR" }, 2);
                Rail(new[] { "NAG", "HYD" }, 1);
                Pres(10);
                break;
            case "brooklyn": Rail(new[] { "NYC" }, 1); Pres(6); break;
            case "liberty": Pres(10); break;
            case "cpr":
                Rail(new[] { "TOR", "RUP", "ORG" }, 2);
                Rail(new[] { "QUE" }, 1);
                P("RUP")["farmCap"] = Js.Num(P("RUP").Get("farmCap")) * 1.08;
                Pres(12);
                break;
            case "aswan":
            {
                var aswan = P("ASW");
                aswan["irr"] = Js.Min(3, Projects.Or(aswan.Get("irr"), 0) + 2);
                aswan["farmCap"] = Js.Num(aswan.Get("farmCap")) * 1.1;
                var cairo = Helpers.P(state, "CAI");
                if (cairo != null && Js.StrictEquals(cairo.Get("o"), c.Get("tag")))
                    cairo["irr"] = Js.Min(3, Projects.Or(cairo.Get("irr"), 0) + 1);
                Pres(8);
                break;
            }
            case "nobel": Gwx("research", .1); Pres(15); break;
            case "hejaz": Rail(new[] { "DAM", "MEC" }, 2); Projects.BxUp(P("MEC"), "depot"); Pres(8); break;
            case "cape": Rail(new[] { "CPT", "TRV", "KEN", "KHA", "ASW", "CAI" }, 2); Pres(20); break;
            case "austral": Rail(new[] { "SYD", "WAU" }, 2); Pres(6); break;
            case "natbank": Gwx("tax", .04); Gwx("inv", .1); Pres(4); break;
            default:
                if (id.StartsWith("fair", StringComparison.Ordinal))
                {
                    Pres(12);
                    Gwx("research", .03);
                }
                break;
        }
    }
}
