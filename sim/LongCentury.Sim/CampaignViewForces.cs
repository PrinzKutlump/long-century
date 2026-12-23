#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>B606: muster list, mobilisation preview, theatres and seas for the Military page.
/// Reads state.G["th"] and ["ns"] directly: Theatre.Get and GetStation add empty rows.</summary>
internal static class CampaignViewForces
{
    internal static JsObject Build(State state, JsObject country, string tag)
    {
        var armies = ((List<object?>)state.G["armies"]!).Cast<JsObject>()
            .Where(a => Js.StrictEquals(a.Get("o"), tag) && !Js.Truthy(a.Get("reb"))).ToList();
        var names = new JsObject { ["res"] = "The reserve" };
        foreach (var region in Tables.List("REGIONS").Cast<JsObject>()) names[Js.Str(region.Get("id"))] = region.Get("n");
        var hubs = names.Keys.Where(r => r != "res" && Theatre.Hub(state, tag, r) is not null).ToList();
        return new JsObject
        {
            ["muster"] = Muster(state, country, tag),
            ["queue"] = Queue(state, country),
            ["mobPlan"] = Military.MobilizationPreview(state, country),
            ["regionNames"] = names,
            ["destinations"] = hubs.Cast<object?>().ToList(),
            ["rdest"] = country.Get("rdest") as string ?? "",
            ["theatres"] = Theatres(state, tag, armies, names),
            ["seas"] = Seas(state, tag, armies.Where(a => Js.Truthy(a.Get("naval"))).ToList()),
        };
    }

    /// <summary>thSync's rule, without writing it: a brigade with no theatre stands where it is.</summary>
    private static string RegionOf(JsObject army) =>
        army.Get("th") is string th && (th == "res" || ((JsObject)Tables.Get("REGION")).ContainsKey(th))
            ? th : Theatre.RegionOf(Js.Str(army.Get("loc")));

    private static List<object?> Muster(State state, JsObject country, string tag)
    {
        var goods = (JsObject)Tables.Get("GOODS");
        var capital = Js.Str(country.Get("cap"));
        var held = Helpers.ProvsOf(state, tag).Where(p => Js.StrictEquals(p.Get("ctl"), tag)).ToList();
        var result = new List<object?>();
        foreach (var (kind, raw) in (JsObject)Tables.Get("UNITS"))
        {
            var unit = (JsObject)raw!;
            if (Js.Truthy(unit.Get("tech")) && !Js.Truthy(((JsObject)country["tech"]!).Get(Js.Str(unit.Get("tech"))))) continue;
            var land = Js.Truthy(unit.Get("land"));
            var sites = (land ? held.OrderBy(p => Js.Str(p.Get("id")) == capital ? 0 : 1) : held.Where(p => Js.Truthy(p.Get("sea"))))
                .ToList();
            JsObject? site = sites.FirstOrDefault(p =>
                Js.Truthy(Military.RecruitmentCheck(state, country, kind, Js.Str(p.Get("id"))).Get("ok"))) ?? sites.FirstOrDefault();
            var check = site is null
                ? new JsObject { ["ok"] = false, ["txt"] = land ? "No controlled province." : "Requires a controlled coastal province." }
                : Military.RecruitmentCheck(state, country, kind, Js.Str(site.Get("id")));
            var cost = ((JsObject)unit["cost"]!).Select(pair =>
                $"{Js.Str(pair.Value)} {Js.Str(((JsObject)goods[pair.Key]!).Get("n")).ToLowerInvariant()}");
            result.Add(new JsObject
            {
                ["unit"] = kind, ["name"] = unit.Get("n"), ["naval"] = !land,
                ["province"] = site?.Get("id"), ["site"] = site?.Get("n"), ["cost"] = string.Join(", ", cost),
                ["ok"] = Js.Truthy(check.Get("ok")), ["why"] = check.Get("txt") ?? check.Get("why") ?? "",
            });
        }

        return result;
    }

    private static List<object?> Queue(State state, JsObject country)
    {
        var units = (JsObject)Tables.Get("UNITS");
        var result = new List<object?>();
        if (country.Get("recq") is not List<object?> queue) return result;
        foreach (var order in queue.OfType<JsObject>())
            result.Add(new JsObject
            {
                ["name"] = ((JsObject)units[Js.Str(order.Get("k"))]!).Get("n"),
                ["province"] = Helpers.P(state, Js.Str(order.Get("pid")))?.Get("n"),
                ["left"] = ((JsObject)order["left"]!).Sum(pair => Js.Num(pair.Value)),
            });
        return result;
    }

    private static List<object?> Theatres(State state, string tag, List<JsObject> armies, JsObject names)
    {
        var orders = (state.G.Get("th") as JsObject)?.Get(tag) as JsObject;
        var war = Theatre.Foes(state, tag).Any();
        var rows = new List<(bool Front, int Count, JsObject Row)>();
        foreach (var region in names.Keys)
        {
            var here = armies.Where(a => !Js.Truthy(a.Get("naval")) && RegionOf(a) == region).ToList();
            var fronts = war && region != "res" ? Theatre.Fronts(state, tag, region) : [];
            var units = here.SelectMany(a => ((List<object?>)a["u"]!).Cast<JsObject>()).ToList();
            if (units.Count == 0 && fronts.Count == 0) continue;
            var order = orders?.Get(region) as JsObject;
            var stance = order?.Get("st") as string ?? "hold";
            var hub = region == "res" ? null : Theatre.Hub(state, tag, region);
            var row = new JsObject
            {
                ["id"] = region, ["name"] = names.Get(region),
                ["inf"] = (double)units.Count(u => Js.Str(u.Get("k")) is not ("cav" or "art")),
                ["cav"] = (double)units.Count(u => Js.Str(u.Get("k")) == "cav"),
                ["art"] = (double)units.Count(u => Js.Str(u.Get("k")) == "art"),
                ["morale"] = units.Count == 0 ? 0 : units.Average(u => Js.Or0(u.Get("org"))),
                ["dug"] = units.Count == 0 ? 0 : here.Sum(a => Js.Or0(a.Get("dig")) * ((List<object?>)a["u"]!).Count) / units.Count,
                ["hub"] = hub is null ? "" : Helpers.P(state, hub)!.Get("n"),
                ["facing"] = fronts.Cast<JsObject>().Take(3).Select(f => names.Get(Js.Str(f.Get("r")))).ToList(),
                ["st"] = stance, ["ob"] = order?.Get("ob") as string ?? "",
                ["it"] = order is null ? 1.0 : Js.Num(order.Get("it")),
                ["pr"] = order is null ? 1.0 : Js.Num(order.Get("pr")),
                ["objectives"] = region != "res" && stance is "attack" or "probe" or "fall"
                    ? Theatre.Objectives(state, tag, region, stance) : new List<object?>(),
                ["needsOrders"] = war && fronts.Count > 0 && units.Count > 0 && !Js.Truthy(order?.Get("set")),
            };
            rows.Add((fronts.Count > 0, region == "res" ? -1 : units.Count, row));
        }

        return rows.OrderByDescending(r => r.Count >= 0).ThenByDescending(r => r.Front).ThenByDescending(r => r.Count)
            .Select(r => (object?)r.Row).ToList();
    }

    private static JsObject Seas(State state, string tag, List<JsObject> fleets)
    {
        var table = (JsObject)Tables.Get("SEAREG");
        var seaOf = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (id, raw) in table)
            foreach (var province in (List<object?>)((JsObject)raw!)["p"]!)
                seaOf[Js.Str(province)] = id;
        var foes = Theatre.Foes(state, tag).Select(t => Js.Str(t)).ToHashSet();
        var stations = (state.G.Get("ns") as JsObject)?.Get(tag) as JsObject;
        var warships = fleets.Where(a => ((List<object?>)a["u"]!).Cast<JsObject>().Any(Military.IsWarship)).ToList();
        string SeaOf(JsObject army) => army.Get("sr") as string is { Length: > 0 } sr ? sr : seaOf.GetValueOrDefault(Js.Str(army.Get("loc")), "");
        var shown = warships.Select(SeaOf).ToHashSet();
        if (stations is not null)
            foreach (var (id, raw) in stations)
                if (raw is JsObject station && Js.Str(station.Get("m")) != "port") shown.Add(id);
        var coasts = state.PList.Where(p => Js.Truthy(p.Get("sea")) && foes.Contains(Js.Str(p.Get("o"))) &&
            Js.StrictEquals(p.Get("ctl"), p.Get("o"))).ToList();
        foreach (var coast in coasts) shown.Add(seaOf.GetValueOrDefault(Js.Str(coast.Get("id")), ""));

        var enemyFleets = ((List<object?>)state.G["armies"]!).Cast<JsObject>().Where(a => Js.Truthy(a.Get("naval")) &&
            !Js.Truthy(a.Get("reb")) && ((List<object?>)a["path"]!).Count == 0 && War.Hostile(state, tag, Js.Str(a.Get("o"))) &&
            ((List<object?>)a["u"]!).Cast<JsObject>().Any(Military.IsWarship)).ToList();
        var rows = new List<object?>();
        foreach (var id in shown.Where(id => table.Get(id) is JsObject))
        {
            var mine = warships.Where(a => SeaOf(a) == id).ToList();
            var station = stations?.Get(id) as JsObject;
            var regions = Tables.List("REGIONS").Cast<JsObject>().Where(r => ((List<object?>)r["p"]!)
                .Select(p => Js.Str(p)).Any(p => seaOf.GetValueOrDefault(p) == id && Js.Truthy(Helpers.P(state, p)!.Get("sea"))));
            rows.Add(new JsObject
            {
                ["id"] = id, ["name"] = ((JsObject)table[id]!).Get("n"),
                ["here"] = (double)mine.Where(a => ((List<object?>)a["path"]!).Count == 0).Sum(a => ((List<object?>)a["u"]!).Count),
                ["sailing"] = (double)mine.Where(a => ((List<object?>)a["path"]!).Count > 0).Sum(a => ((List<object?>)a["u"]!).Count),
                ["enemy"] = (double)enemyFleets.Where(a => SeaOf(a) == id).Sum(a => ((List<object?>)a["u"]!).Count),
                ["m"] = station?.Get("m") as string ?? "port", ["tg"] = station?.Get("tg") as string ?? "",
                ["enemies"] = coasts.Where(p => seaOf.GetValueOrDefault(Js.Str(p.Get("id"))) == id)
                    .Select(p => Js.Str(p.Get("o"))).Distinct().Cast<object?>().ToList(),
                ["coasts"] = regions.Select(r => (object?)new List<object?> { r.Get("id"), r.Get("n") }).ToList(),
            });
        }

        var all = table.Select(pair => (object?)new List<object?> { pair.Key, ((JsObject)pair.Value!).Get("n") }).ToList();
        return new JsObject { ["rows"] = rows, ["all"] = all };
    }
}
