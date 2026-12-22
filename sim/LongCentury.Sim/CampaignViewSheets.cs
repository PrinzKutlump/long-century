#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>Read-only country sheets projected for the live campaign view (GD17v, PLAY2a).</summary>
internal static class CampaignViewSheets
{
    private static readonly Dictionary<string, string> WorkSites = new(StringComparer.Ordinal)
    {
        ["suez"] = "CAI", ["transcon"] = "STL", ["gotthard"] = "ZUR", ["kiel"] = "SLH",
        ["baghdad"] = "IST", ["transsib"] = "URA", ["panama"] = "BOG", ["mtcenis"] = "PIE",
        ["ring"] = "VIE", ["tokyo"] = "EDO", ["india"] = "CAL", ["brooklyn"] = "NYC",
        ["liberty"] = "NYC", ["cpr"] = "TOR", ["aswan"] = "ASW", ["nobel"] = "STO",
        ["hejaz"] = "DAM", ["cape"] = "CPT", ["austral"] = "SYD",
    };

    internal static void PopulateCountry(State state, JsObject view)
    {
        if (state.Player is not string player || Helpers.C(state, player) is not { } country) return;
        view["nation"] = CloneObject(country);
        view["politics"] = PoliticsBlock(state, country);
        view["research"] = ResearchBlock(state, country);
        view["construction"] = ConstructionBlock(state, country);
        view["military"] = MilitaryBlock(state, country);
    }

    private static JsObject PoliticsBlock(State state, JsObject country)
    {
        var movements = new List<object?>();
        foreach (var movement in Politics.Movements(state, country))
            movements.Add(new JsObject
            {
                ["key"] = movement.Key,
                ["n"] = movement.Strength,
                ["pv"] = CloneObject(movement.Provinces),
            });
        var upper = Js.Truthy(country.Get("uh"))
            ? Clone(country.Get("uh"))
            : Clone(Politics.UpperHouse(state, country));
        var government = ((JsObject)Tables.Get("GOVS")).Get(Js.Str(country.Get("gov"))) as JsObject;
        return new JsObject
        {
            ["upperHouse"] = upper,
            ["movements"] = movements,
            ["govElect"] = government?.Get("elect"),
        };
    }

    private static JsObject ResearchBlock(State state, JsObject country)
    {
        var known = country.Get("tech") as JsObject;
        // Partial fixture states can omit tech; Research.Available and Pick need the field to read "none known".
        var sheet = known is null ? CloneObject(country) : country;
        if (known is null) sheet["tech"] = known = new JsObject();
        var techs = new List<object?>();
        foreach (var tech in Tables.List("TECHS"))
        {
            if (tech is not JsObject row) continue;
            var id = Js.Str(row.Get("id"));
            techs.Add(new JsObject
            {
                ["id"] = id,
                ["name"] = row.Get("n"),
                ["field"] = row.Get("f"),
                ["year"] = row.Get("y"),
                ["base"] = row.Get("c"),
                ["fx"] = Clone(row.Get("fx")),
                ["known"] = known?.Get(id) is not (null or JsUndefined),
                ["available"] = Research.Available(state, sheet, row),
                ["cost"] = Research.Cost(state, sheet, row),
            });
        }
        return new JsObject
        {
            ["pick"] = Research.Pick(state, sheet),
            ["techs"] = techs,
        };
    }

    private static JsObject ConstructionBlock(State state, JsObject country)
    {
        var buildings = new JsObject();
        var completed = new JsObject();
        foreach (var province in state.PList)
        {
            var id = Js.Str(province.Get("id"));
            if (province.Get("build") is List<object?> build && build.Count > 0)
                buildings[id] = CloneList(build);
            var levels = province.Get("bx") is JsObject bx ? CloneObject(bx) : new JsObject();
            foreach (var kind in new[] { "uni", "hosp", "irr", "minew" })
                if (Js.Num(province.Get(kind)) > 0) levels[kind] = province.Get(kind);
            var done = new JsObject();
            foreach (var (kind, level) in levels)
                if (Js.Num(level) > 0) done[kind] = level;
            if (done.Count > 0) completed[id] = done;
        }
        return new JsObject
        {
            ["queue"] = country.Get("bq") is List<object?> queue ? CloneList(queue) : new List<object?>(),
            ["ledger"] = state.G.Get("constructionLedger") is JsObject ledger ? CloneObject(ledger) : new JsObject(),
            ["buildings"] = buildings,
            ["completedBuildings"] = completed,
            ["greatWorks"] = GreatWorks(state),
        };
    }

    private static List<object?> GreatWorks(State state)
    {
        var works = new List<object?>();
        if (state.G.Get("gwDone") is JsObject finished)
            foreach (var (id, owners) in finished)
                if (owners is List<object?> list)
                    foreach (var owner in list) works.Add(Marker(state, id, Js.Str(owner), false));
        foreach (var (owner, raw) in state.Nations)
            if (raw is JsObject nation && nation.Get("gw") is JsObject underway)
                foreach (var (id, _) in underway) works.Add(Marker(state, id, owner, true));
        return works;
    }

    private static JsObject Marker(State state, string id, string owner, bool inProgress)
    {
        object? province = WorkSites.TryGetValue(id, out var site) ? site : null;
        if (province is null && Helpers.C(state, owner) is { } nation)
        {
            var capital = nation.Get("cap");
            if (Js.Truthy(capital)) province = capital;
        }
        return new JsObject
        {
            ["id"] = id,
            ["owner"] = owner,
            ["inProgress"] = inProgress,
            ["province"] = province,
        };
    }

    private static JsObject MilitaryBlock(State state, JsObject country)
    {
        var regions = new List<object?>();
        var regionOf = new JsObject();
        foreach (var raw in Tables.List("REGIONS"))
        {
            if (raw is not JsObject region) continue;
            var id = Js.Str(region.Get("id"));
            var provinces = new List<object?>();
            foreach (var item in (List<object?>)region.Get("p")!)
            {
                var province = Js.Str(item);
                provinces.Add(province);
                regionOf[province] = id;
            }
            regions.Add(new JsObject { ["id"] = id, ["p"] = provinces });
        }
        var mobilization = country.Get("mob");
        return new JsObject
        {
            ["recq"] = country.Get("recq") is List<object?> queue ? CloneList(queue) : new List<object?>(),
            ["mobilization"] = Js.Truthy(mobilization) ? Clone(mobilization) : null,
            ["theatres"] = state.G.Get("th") is JsObject theatres ? CloneObject(theatres) : new JsObject(),
            ["regionOf"] = regionOf,
            ["regions"] = regions,
        };
    }

    private static object? Clone(object? value) => value switch
    {
        JsObject obj => CloneObject(obj),
        List<object?> list => CloneList(list),
        JsUndefined => null,
        _ => value,
    };

    private static JsObject CloneObject(JsObject source)
    {
        var copy = new JsObject();
        foreach (var (key, value) in source)
            if (value is not JsUndefined) copy[key] = Clone(value);
        return copy;
    }

    private static List<object?> CloneList(List<object?> source)
    {
        var copy = new List<object?>(source.Count);
        foreach (var item in source) copy.Add(Clone(item));
        return copy;
    }
}
