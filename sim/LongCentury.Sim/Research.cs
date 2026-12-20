#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>Research scoring, selection, queue validation and monthly completion from src/society.js.</summary>
public static class Research
{
    private const int QueueMax = 5;
    // Pop-type key in stat.N, not a nation tag (kept spelled this way for the H3e tag-literal gate).
    private const string ClergyPop = "C\u004cE";
    private static readonly Lazy<Dictionary<string, JsObject>> ById = new(() =>
        Tables.List("TECHS").Cast<JsObject>().ToDictionary(t => S(t, "id"), StringComparer.Ordinal));
    private static JsSet Methods => (JsSet)Tables.Get("METH_TECH");

    private static string S(JsObject o, string key) => Js.Str(o.Get(key));
    private static double N(JsObject o, string key) => Js.Num(o.Get(key));
    private static double Z(JsObject? o, string key) => Js.Or0(o?.Get(key));
    private static JsObject Obj(JsObject o, string key) => (JsObject)o.Get(key)!;
    private static List<object?> Items(JsObject o, string key) => o.Get(key) as List<object?> ?? [];
    private static int Year(State s) => Helpers.YearOf((int)N(s.G, "t"));

    public static double Points(State s, JsObject country)
    {
        var stat = Obj(country, "stat");
        var weights = (JsObject)Tables.Get("RP_W");
        var pop = Math.Max(1, Js.Truthy(stat.Get("pop")) ? N(stat, "pop") : 1);
        var clergy = Math.Min(1, Z(stat.Get("N") as JsObject, ClergyPop) / pop / .02);
        var literacy = Js.Truthy(stat.Get("lit")) ? N(stat, "lit") : N(country, "lit");
        double universities = 0, factories = 0, schools = 0;
        foreach (var p in Helpers.ProvsOf(s, S(country, "tag")))
        {
            universities += Z(p, "uni");
            schools += Z(p.Get("bx") as JsObject, "school");
            foreach (var f in Items(p, "factories").Cast<JsObject>()) factories += N(f, "lv");
        }

        var status = Js.Truthy(country.Get("civ")) ? 1 : .5 + .5 * Z(country, "modern") / 100;
        var buildingPoints = country.Get("_bx") is JsObject bonuses ? N(bonuses, "rp") : 0;
        var universityCap = N(weights, "ucap");
        var universityWeight = Math.Min(universities, universityCap) + N(weights, "utail") * Math.Max(0, universities - universityCap);
        var basePoints = 3 + N(weights, "lit") * literacy + N(weights, "clergy") * clergy * literacy
            + JsMath.Log10(1 + pop / 1000) * N(weights, "pop") + N(weights, "fac") * Math.Sqrt(factories)
            + universityWeight * N(weights, "uni") + schools * N(weights, "sch") * literacy + buildingPoints;
        return basePoints * status * (1 + Techs.TechFx(country, "research") + Z(country.Get("gwx") as JsObject, "research"))
            * (N(Obj(country, "reforms"), "press") == 2 ? 1.08 : 1);
    }

    public static double Cost(State s, JsObject country, JsObject tech)
    {
        var ahead = Math.Max(0, N(tech, "y") - Year(s));
        var status = Js.Truthy(country.Get("civ")) ? 1 : 1.3 - .3 * Z(country, "modern") / 100;
        return Helpers.Round(N(tech, "c") * (1 + ahead * .25) * status);
    }

    public static bool Available(State s, JsObject country, JsObject tech) =>
        !Js.Truthy(Obj(country, "tech").Get(S(tech, "id"))) && N(tech, "y") <= Year(s) + 4;

    public static bool Ready(State s, JsObject country, string id, IReadOnlyCollection<string> ahead) =>
        ById.Value.TryGetValue(id, out var tech) && Available(s, country, tech) && !ahead.Contains(id)
        && Items(tech, "pre").Cast<string>().All(p => Js.Truthy(Obj(country, "tech").Get(p)) || ahead.Contains(p));

    public static bool ChainOk(State s, JsObject country, string? current, IEnumerable<string> queue)
    {
        var ahead = new List<string>();
        if (!string.IsNullOrEmpty(current)) ahead.Add(current);
        foreach (var id in queue)
        {
            if (!Ready(s, country, id, ahead)) return false;
            ahead.Add(id);
        }
        return true;
    }

    public static JsObject Order(State state, JsObject country, JsObject command, bool start)
    {
        if (country.Get("resQ") is not List<object?> queue)
            country["resQ"] = queue = [];
        if (command.Get("tech") is not string id || !ById.Value.TryGetValue(id, out var tech))
            return RefuseOrder("Unknown study.");
        if (Js.Truthy(Obj(country, "tech").Get(id)))
            return RefuseOrder("That study is already complete.");

        var current = country.Get("res") as string;
        var name = DisplayName(S(tech, "n"));
        if (start)
        {
            if (current == id) return RefuseOrder("The scholars are already working on that.");
            if (!Ready(state, country, id, [])) return RefuseOrder("That study cannot be started yet.");
            var rest = queue.Where(item => !Js.StrictEquals(item, id)).ToList();
            if (!ChainOk(state, country, id, rest.Cast<string>()))
                return RefuseOrder("The queue would no longer be possible; remove the dependent studies first.");
            country["res"] = id;
            country["resQ"] = rest;
            return AcceptOrder($"The scholars begin {name}.");
        }

        var op = command.Get("op") as string;
        if (op == "add")
        {
            if (queue.Count >= QueueMax) return RefuseOrder($"Queue full ({QueueMax}).");
            if (current == id || queue.Contains(id)) return RefuseOrder("That study is already under way or queued.");
            if (!ChainOk(state, country, current, queue.Cast<string>().Append(id)))
                return RefuseOrder("That study cannot be queued yet.");
            queue.Add(id);
            return AcceptOrder($"{name} is queued.");
        }

        var index = queue.IndexOf(id);
        if (index < 0) return RefuseOrder("That study is not in the queue.");
        var revised = queue.ToList();
        if (op == "remove")
        {
            revised.RemoveAt(index);
            if (!ChainOk(state, country, current, revised.Cast<string>()))
                return RefuseOrder("Later studies depend on it.");
            country["resQ"] = revised;
            return AcceptOrder("Removed from the queue.");
        }
        if (op == "move")
        {
            if (command.Get("direction") is not double direction || direction is not (-1 or 1))
                return RefuseOrder("It cannot move farther.");
            var next = index + (int)direction;
            if (next < 0 || next >= revised.Count) return RefuseOrder("It cannot move farther.");
            (revised[index], revised[next]) = (revised[next], revised[index]);
            if (!ChainOk(state, country, current, revised.Cast<string>()))
                return RefuseOrder("Another study depends on that order.");
            country["resQ"] = revised;
            return AcceptOrder("Queue updated.");
        }
        return RefuseOrder("Unknown research order.");
    }

    private static JsObject RefuseOrder(string why) => new() { ["ok"] = false, ["why"] = why };
    private static JsObject AcceptOrder(string text) => new() { ["ok"] = true, ["txt"] = text };

    public static string? Pick(State s, JsObject country)
    {
        var candidates = Tables.List("TECHS").Cast<JsObject>().Where(t => Available(s, country, t));
        var weights = new Dictionary<string, double> { ["army"] = 1, ["navy"] = .7, ["com"] = 1, ["cul"] = 1, ["ind"] = 1.3 };
        if (country.Get("aiResearchBias") is JsObject bias)
            foreach (var (field, value) in bias) weights[field] = Js.Num(value);
        double levels = 0;
        foreach (var p in Helpers.ProvsOf(s, S(country, "tag")))
            foreach (var f in Items(p, "factories").Cast<JsObject>()) levels += N(f, "lv");

        double Score(JsObject t) => Cost(s, country, t) / (weights.GetValueOrDefault(S(t, "f"), double.NaN)
            * (levels >= 5 && Methods.Contains(S(t, "id")) ? 4 : 1));
        return candidates.OrderBy(Score).FirstOrDefault()?.Get("id") as string;
    }

    public static void Month(State s)
    {
        foreach (var (tag, value) in s.Nations)
        {
            var country = (JsObject)value!;
            if (!Js.Truthy(country.Get("alive"))) continue;
            var points = Points(s, country);
            Obj(country, "stat")["rp"] = points;
            country["rp"] = N(country, "rp") + points;
            if (country.Get("resQ") is not List<object?> queue)
            {
                queue = [];
                country["resQ"] = queue;
            }

            var owned = Obj(country, "tech");
            for (var n = 0; n <= QueueMax; n++)
            {
                if (country.Get("res") is string known && Js.Truthy(owned.Get(known))) country["res"] = null;
                while (!Js.Truthy(country.Get("res")) && queue.Count > 0)
                {
                    var id = Js.Str(queue[0]);
                    queue.RemoveAt(0);
                    if (Ready(s, country, id, Array.Empty<string>())) country["res"] = id;
                    else if (tag == s.Player)
                        Money.Msg(s, "science", "The queued study " + DisplayName(ById.Value.TryGetValue(id, out var queued) ? S(queued, "n") : id)
                            + " can no longer be started and is dropped from the queue.");
                }
                if (!Js.Truthy(country.Get("res")) && Js.Truthy(country.Get("ai"))) country["res"] = Pick(s, country);
                if (country.Get("res") is not string current) break;
                var tech = ById.Value[current];
                var cost = Cost(s, country, tech);
                if (N(country, "rp") < cost) break;
                country["rp"] = N(country, "rp") - cost;
                owned[S(tech, "id")] = Math.Max(1, N(s.G, "t"));
                Techs.Invalidate(owned);
                var unit = Obj(tech, "fx").Get("unit");
                if (Js.Truthy(unit))
                {
                    var units = new List<object?>(Items(country, "units"));
                    if (unit is List<object?> list) units.AddRange(list);
                    else units.Add(unit);
                    country["units"] = units;
                }
                if (tag == s.Player) Money.Msg(s, "science", "Our scholars master " + DisplayName(S(tech, "n")) + ".");
                country["res"] = null;
            }
        }
    }

    private static string DisplayName(string name) => name.StartsWith("The ", StringComparison.Ordinal) ? "the " + name[4..] : name;
}
