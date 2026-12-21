#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// The player campaign (GD16b #1064): src/campaign.js lines 3-179. Agenda focus and metric tables come from data/export
/// (AGENDA_FOCUS, AGENDA_METRICS); the metric functions are rule code and are ported here by hand. Port first: same key
/// creation order, same <c>||</c> and nullish rules, so the saved agenda, report and Punjab objects match the JS bytes.
/// </summary>
public static class Campaign
{
    private static readonly Lazy<Dictionary<string, string>> NationTagsByName = new(() =>
    {
        var world = (JsObject)Tables.Get("WORLD");
        var tags = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in ((List<object?>)world["nats"]!).Cast<JsObject>())
            tags[Js.Str(row.Get("n"))] = Js.Str(row.Get("tag"));
        return tags;
    });

    // campaign.js reads the Punjab tag directly; read it from the nation data row instead (H3a).
    private static string Punjab => NationTagsByName.Value["Punjab"];
    private const int PunjabChallengeMonths = 15 * 12;

    /// <summary>agendaChoices(c): the goals this nation can take, in focus-first order, without duplicates.</summary>
    public static List<(string Key, string Title)> AgendaChoices(State state, JsObject c)
    {
        var own = Helpers.ProvsOf(state, Js.Str(c.Get("tag")));
        var allowed = new List<(string Key, string Title)>();
        var focus = FocusOf(c);
        if (focus != null && focus.Value.Key != "research") allowed.Add(focus.Value);
        allowed.Add(("research", "Research a new technology"));
        allowed.Add(("reserve", "Build a treasury reserve"));
        allowed.Add(("friendly", "Improve a diplomatic relationship"));
        allowed.Add(("balanced", "Record three months of surplus"));
        var result = new List<(string Key, string Title)>();
        for (var i = 0; i < allowed.Count; i++)
        {
            var key = allowed[i].Key;
            if (allowed.FindIndex(x => x.Key == key) != i) continue;
            if (key == "schools" && !own.Any(p => Js.Truthy(Buildings.BldCan(state, c, p, "school").Get("ok")))) continue;
            if (key == "rail" && !own.Any(p => Js.Truthy(Buildings.RailCan(c, p).Get("ok")))) continue;
            if (key == "research" && !Tables.List("TECHS").Any(t => Research.Available(state, c, (JsObject)t!))) continue;
            if (key == "friendly" && !FriendlyCandidate(state, c)) continue;
            result.Add(allowed[i]);
        }
        return result;
    }

    /// <summary>beginAgenda(c, priority): picks three goals and starts the twelve-month agenda.</summary>
    public static JsObject BeginAgenda(State state, JsObject c, string? priority = null)
    {
        var old = state.G.Get("agenda") as JsObject;
        var ordinal = old != null && Js.StrictEquals(old.Get("tag"), c.Get("tag")) ? N(old, "ordinal") + 1 : 1;
        var provinces = Helpers.ProvsOf(state, Js.Str(c.Get("tag")));
        var focus = FocusOf(c);
        if (focus == null)
            focus = Js.Truthy(c.Get("civ")) ? ("rail", "Connect the provinces") : ("research", "Develop technical expertise");
        (string Key, string Title) first = ordinal % 2 == 0
            ? (focus.Value.Key == "research" ? ("schools", "Expand public education") : ("research", "Research a new technology"))
            : focus.Value;
        (string Key, string Title) support = first.Key == "welfare"
            ? ("reserve", "Build a treasury reserve")
            : ("welfare", "Improve access to basic goods");
        var choices = AgendaChoices(state, c);
        (string Key, string Title)? selected = priority != null && choices.Any(x => x.Key == priority)
            ? choices.First(x => x.Key == priority) : null;
        var primary = selected ?? (choices.Any(x => x.Key == first.Key) ? first : choices[0]);
        var candidates = new List<(string Key, string Title)>
            { primary, support, ("balanced", "Record three months of surplus"), ("reserve", "Build a treasury reserve") };
        candidates.AddRange(AgendaChoices(state, c));
        var specs = new List<(string Key, string Title)>();
        foreach (var candidate in candidates)
        {
            if (!specs.Any(x => x.Key == candidate.Key) &&
                (candidate.Key != "welfare" || MetricValue(state, c, provinces, "welfare") < 100)) specs.Add(candidate);
            if (specs.Count == 3) break;
        }
        var goals = new List<object?>();
        foreach (var (key, title) in specs)
        {
            var baseValue = MetricValue(state, c, provinces, key);
            var step = MetricStep(c, key);
            var target = key == "welfare" ? Math.Min(100, baseValue + step) : baseValue + step;
            goals.Add(new JsObject
            {
                ["key"] = key, ["title"] = title, ["base"] = baseValue, ["now"] = baseValue, ["target"] = target, ["done"] = null,
            });
        }
        var agenda = new JsObject
        {
            ["tag"] = c.Get("tag"), ["start"] = state.G.Get("t"), ["end"] = Js.Num(state.G.Get("t")) + 12,
            ["ordinal"] = ordinal, ["goals"] = goals,
        };
        state.G["agenda"] = agenda;
        return agenda;
    }

    /// <summary>agendaMonth(c): updates the open goals and closes the agenda at its end or when every goal is done.</summary>
    public static void AgendaMonth(State state, JsObject c)
    {
        if (state.G.Get("agenda") is not JsObject a || !Js.StrictEquals(a.Get("tag"), c.Get("tag"))
            || a.Get("closed") is not (null or JsUndefined)) return;
        var provinces = Helpers.ProvsOf(state, Js.Str(c.Get("tag")));
        var goals = Items(a, "goals");
        foreach (var item in goals)
        {
            var goal = (JsObject)item!;
            if (goal.Get("done") is not (null or JsUndefined)) continue;
            if (Js.StrictEquals(goal.Get("key"), "balanced"))
                goal["now"] = N(goal, "now") + (N(Obj(c, "stat"), "net") > 0 ? 1 : 0);
            else goal["now"] = MetricValue(state, c, provinces, Js.Str(goal.Get("key")));
            if (N(goal, "now") >= N(goal, "target")) goal["done"] = state.G.Get("t");
        }
        if (Js.Num(state.G.Get("t")) >= N(a, "end")
            || goals.All(g => ((JsObject)g!).Get("done") is not (null or JsUndefined)))
        {
            a["closed"] = state.G.Get("t");
            var log = state.G.Get("agendaLog") as List<object?> ?? [];
            state.G["agendaLog"] = log;
            var entries = goals.Select(g => (object?)new JsObject
                { ["title"] = ((JsObject)g!).Get("title"), ["done"] = ((JsObject)g!).Get("done") }).ToList();
            log.Add(new JsObject
                { ["start"] = a.Get("start"), ["end"] = a.Get("closed"), ["ordinal"] = a.Get("ordinal"), ["goals"] = entries });
        }
    }

    /// <summary>cabinetSnapshot(c): the year's opening figures for the annual report.</summary>
    public static JsObject CabinetSnapshot(State state, JsObject c)
    {
        var provinces = Helpers.ProvsOf(state, Js.Str(c.Get("tag")));
        var stat = c.Get("stat") as JsObject ?? new JsObject();
        var development = new List<object?>();
        foreach (var p in provinces)
            development.Add(new JsObject
            {
                ["id"] = p.Get("id"), ["rail"] = Js.Or0(p.Get("rail")),
                ["factories"] = Helpers.Sum(Items(p, "factories").Cast<JsObject>(), f => N(f, "lv")),
                ["schools"] = Projects.Bxl(p, "school"), ["hospitals"] = Buildings.Level(p, "hosp"),
            });
        var incomes = new JsObject();
        foreach (var province in provinces)
            foreach (var item in Items(province, "pops"))
            {
                var cohort = (JsObject)item!;
                var type = Js.Str(cohort.Get("t"));
                incomes[type] = Js.Or0(incomes.Get(type)) + Js.Or0(cohort.Get("inc"));
            }
        var landVote = c.Get("landRevenue") is JsObject land
            ? new JsObject { ["yes"] = land.Get("yes"), ["enacted"] = land.Get("enacted") }
            : null;
        var rank = (List<object?>)state.G["rank"]!;
        return new JsObject
        {
            ["incomes"] = incomes, ["landVote"] = landVote, ["tag"] = c.Get("tag"), ["t"] = state.G.Get("t"),
            ["tr"] = Helpers.Round(N(c, "tr")), ["debt"] = Helpers.Round(Js.Or0(c.Get("debt"))),
            ["poor"] = MetricValue(state, c, provinces, "welfare"),
            ["gdp"] = Helpers.Round(Js.Or0(stat.Get("gdp")) * 12), ["pop"] = Helpers.Round(Js.Or0(stat.Get("pop"))),
            ["rank"] = rank.FindIndex(x => Js.StrictEquals(x, c.Get("tag"))) + 1.0,
            ["wars"] = (double)Items(c, "war").Count, ["development"] = development,
        };
    }

    /// <summary>cabinetYear(c): writes the annual report in a January, then starts the next year from this month.</summary>
    public static bool CabinetYear(State state, JsObject c)
    {
        var t = Js.Num(state.G.Get("t"));
        if (t % 12 != 0 || state.G.Get("cabinetBase") is not JsObject from || N(from, "t") >= t) return false;
        var to = CabinetSnapshot(state, c);
        var prev = new Dictionary<string, JsObject>(StringComparer.Ordinal);
        foreach (var item in Items(from, "development")) prev[Js.Str(((JsObject)item!).Get("id"))] = (JsObject)item!;
        var development = new List<object?>();
        foreach (var item in Items(to, "development"))
        {
            var p = (JsObject)item!;
            if (!prev.TryGetValue(Js.Str(p.Get("id")), out var old))
            {
                development.Add(new JsObject { ["id"] = p.Get("id"), ["acquired"] = true });
                continue;
            }
            var changes = new JsObject
            {
                ["rail"] = N(p, "rail") - N(old, "rail"),
                ["factories"] = Helpers.Round((N(p, "factories") - N(old, "factories")) * 10) / 10,
                ["schools"] = N(p, "schools") - N(old, "schools"),
            };
            if (old.Get("hospitals") is not (null or JsUndefined)) changes["hospitals"] = N(p, "hospitals") - N(old, "hospitals");
            if (changes.Any(pair => Js.Truthy(pair.Value)))
                development.Add(new JsObject { ["id"] = p.Get("id"), ["changes"] = changes });
        }
        var decisions = Within(state.G.Get("choices") as List<object?>, N(from, "t"), t);
        var diplomacy = Within(c.Get("cabinetTreaties") as List<object?>, N(from, "t"), t);
        var works = Within(c.Get("completedWorks") as List<object?>, N(from, "t"), t);
        var reports = state.G.Get("cabinetReports") as List<object?> ?? [];
        state.G["cabinetReports"] = reports;
        reports.Add(new JsObject
        {
            ["year"] = (double)Helpers.YearOf((int)t - 1), ["from"] = Without(from), ["to"] = Without(to),
            ["development"] = development, ["decisions"] = decisions, ["diplomacy"] = diplomacy, ["works"] = works,
        });
        c["completedWorks"] = new List<object?>();
        c["cabinetTreaties"] = new List<object?>();
        state.G["cabinetBase"] = to;
        return true;
    }

    /// <summary>advanceStop(s, d, state, settings): the reason a long advance stopped, or null.</summary>
    public static string? AdvanceStop(JsObject s, JsObject d, JsObject state, JsObject settings)
    {
        if (Js.Truthy(d.Get("stop"))) return Js.Str(d.Get("stop"));
        if (Js.Truthy(settings.Get("war")) && Items(d, "newWars").Count > 0) return "Your country entered a war.";
        var defaultAt = state.Get("defaultAt");
        if (Js.Truthy(settings.Get("default")) && Nullish(defaultAt, -1) >= N(s, "t")
            && !Js.StrictEquals(defaultAt, s.Get("defaultAt"))) return "The government defaulted.";
        if (Js.Truthy(settings.Get("projects")) && Js.Truthy(state.Get("projectDone")))
            return "A project or agenda goal was completed.";
        if (Js.Truthy(settings.Get("report")) && Js.Truthy(state.Get("reportDone")))
            return "The annual cabinet report is ready.";
        if (Js.Truthy(settings.Get("major")) && Js.Truthy(state.Get("major"))) return Js.Str(state.Get("major"));
        if (settings.Get("until") is not (null or JsUndefined) && N(state, "t") >= Js.Num(settings.Get("until")))
            return "The selected number of months has passed.";
        return null;
    }

    /// <summary>beginPunjabChallenge(country, goal): the 1836 Punjab schools or welfare challenge.</summary>
    public static bool BeginPunjabChallenge(State state, JsObject c, string goal)
    {
        if (!Js.StrictEquals(c.Get("tag"), Punjab) || state.T != 0 || Js.Truthy(state.G.Get("punjabChallenge"))
            || (goal != "schools" && goal != "welfare")) return false;
        var provinces = Helpers.ProvsOf(state, Punjab);
        var baseValue = MetricValue(state, c, provinces, goal);
        var target = goal == "schools" ? baseValue + 2 : Math.Min(100, baseValue + 5);
        if (target <= baseValue) return false;
        state.G["punjabChallenge"] = new JsObject
        {
            ["goal"] = goal, ["base"] = baseValue, ["target"] = target, ["current"] = baseValue,
            ["sovereign"] = true, ["end"] = (double)PunjabChallengeMonths,
        };
        return true;
    }

    /// <summary>punjabChallengeMonth(country): tracks the challenge and records won or ended at its end.</summary>
    public static bool PunjabChallengeMonth(State state, JsObject c)
    {
        if (!Js.StrictEquals(c.Get("tag"), Punjab) || state.G.Get("punjabChallenge") is not JsObject challenge
            || Js.Truthy(challenge.Get("result"))) return false;
        var hold = Js.Truthy(c.Get("alive")) && !Js.Truthy(c.Get("overlord"));
        challenge["sovereign"] = Js.Truthy(challenge.Get("sovereign")) ? hold : challenge.Get("sovereign");
        challenge["current"] = MetricValue(state, c, Helpers.ProvsOf(state, Punjab), Js.Str(challenge.Get("goal")));
        if (state.T < N(challenge, "end") && Js.Truthy(c.Get("alive"))) return false;
        challenge["result"] = Js.Truthy(challenge.Get("sovereign")) && N(challenge, "current") >= N(challenge, "target")
            ? "won" : "ended";
        return true;
    }

    /// <summary>punjabStandingOrders(country): the standing school order waits for money and a free slot.</summary>
    public static void PunjabStandingOrders(State state, JsObject c)
    {
        if (!Js.StrictEquals(c.Get("tag"), Punjab) || !Js.Truthy(c.Get("schoolOrder"))) return;
        var order = (JsObject)c["schoolOrder"]!;
        if (order.Get("queuedAt") is not (null or JsUndefined)) return;
        var province = Helpers.P(state, Js.Str(order.Get("province")));
        if (province == null || !Js.StrictEquals(province.Get("o"), c.Get("tag"))
            || !Js.StrictEquals(province.Get("ctl"), c.Get("tag"))) return;
        if (N(c, "tr") < Math.Max(0, Js.Or0(Obj(c, "stat").Get("inc"))) * 2) return;
        if (!Js.Truthy(Buildings.BldCan(state, c, province, "school").Get("ok"))) return;
        if (Js.Truthy(Buildings.BqAdd(state, c, Js.Str(province.Get("id")), "school").Get("ok")))
            order["queuedAt"] = state.G.Get("t");
    }

    /// <summary>punjabHistoricalOutcome(country): after 1851, or if Punjab falls, records how it ended.</summary>
    public static void PunjabHistoricalOutcome(State state, JsObject c)
    {
        if (!Js.StrictEquals(c.Get("tag"), Punjab) || Js.Truthy(c.Get("historicalOutcome"))) return;
        if (state.T < 180 && Js.Truthy(c.Get("alive"))) return;
        var provinces = Helpers.ProvsOf(state, Punjab);
        var route = c.Get("commercialRoute") as JsObject;
        var status = !Js.Truthy(c.Get("alive")) ? "Defeated"
            : Js.Truthy(c.Get("overlord")) ? "Subject"
            : route != null && Js.Num(route.Get("until")) > state.T ? "Independent with transit agreement"
            : "Independent";
        c["historicalOutcome"] = new JsObject
        {
            ["month"] = state.G.Get("t"), ["status"] = status,
            ["welfare"] = MetricValue(state, c, provinces, "welfare"),
            ["schools"] = MetricValue(state, c, provinces, "schools"),
        };
    }

    /// <summary>(AGENDA_FOCUS[c.tag]): the nation's preferred goal and its title, from data/export.</summary>
    private static (string Key, string Title)? FocusOf(JsObject c)
    {
        var row = ((JsObject)Tables.Get("AGENDA_FOCUS")).Get(Js.Str(c.Get("tag"))) as List<object?>;
        return row == null ? null : (Js.Str(row[0]), Js.Str(row[1]));
    }

    /// <summary>AGENDA_METRICS[key].value(c,p), ported by hand from each exported rule.</summary>
    private static double MetricValue(State state, JsObject c, IReadOnlyList<JsObject> p, string key) => key switch
    {
        "rail" => Helpers.Sum(p, x => Js.Or0(x.Get("rail"))),
        "factories" => Helpers.Sum(p, x => Helpers.Sum(Items(x, "factories").Cast<JsObject>(), f => Math.Floor(N(f, "lv")))),
        "schools" => Helpers.Sum(p, x => Projects.Bxl(x, "school")),
        "universities" => Helpers.Sum(p, x => Js.Or0(x.Get("uni"))),
        "irrigation" => Helpers.Sum(p, x => Js.Or0(x.Get("irr"))),
        "research" => Obj(c, "tech").Count,
        "fleet" => Fleet(state, c),
        "reserve" => Helpers.Round(N(c, "tr")),
        "friendly" => Friendly(state, c),
        "balanced" => 0,
        "welfare" => Welfare(p),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Unknown agenda metric."),
    };

    /// <summary>AGENDA_METRICS[key].step(c): a number, or the reserve's income-scaled step.</summary>
    private static double MetricStep(JsObject c, string key)
    {
        var step = MetricRow(key).Get("step");
        if (step is not JsFunction) return Js.Num(step);
        var inc = Js.Truthy(Obj(c, "stat").Get("inc")) ? N(Obj(c, "stat"), "inc") : 1000;
        return Math.Max(100, Helpers.Round(inc * .5));
    }

    private static JsObject MetricRow(string key) => (JsObject)((JsObject)Tables.Get("AGENDA_METRICS"))[key]!;

    private static double Fleet(State state, JsObject c)
    {
        double n = 0;
        foreach (var item in Items(state.G, "armies"))
        {
            var a = (JsObject)item!;
            if (!Js.Truthy(a.Get("naval")) || !Js.StrictEquals(a.Get("o"), c.Get("tag"))) continue;
            n += Items(a, "u").Count(u => Military.IsWarship((JsObject)u!) && N((JsObject)u!, "str") >= .8);
        }
        return n;
    }

    private static double Friendly(State state, JsObject c)
    {
        var rel = Obj(c, "rel");
        double n = 0;
        foreach (var (_, value) in state.Nations)
        {
            var other = (JsObject)value!;
            if (Js.Truthy(other.Get("alive")) && !Js.StrictEquals(other.Get("tag"), c.Get("tag"))
                && Js.Or0(rel.Get(Js.Str(other.Get("tag")))) >= 50) n++;
        }
        return n;
    }

    private static bool FriendlyCandidate(State state, JsObject c)
    {
        var rel = Obj(c, "rel");
        foreach (var (_, value) in state.Nations)
        {
            var other = (JsObject)value!;
            var tag = Js.Str(other.Get("tag"));
            if (Js.Truthy(other.Get("alive")) && !Js.StrictEquals(other.Get("tag"), c.Get("tag"))
                && Js.Or0(rel.Get(tag)) < 50 && Js.Truthy(Diplomacy.ImproveAsk(state, c, tag).Get("ok"))) return true;
        }
        return false;
    }

    private static double Welfare(IReadOnlyList<JsObject> provinces)
    {
        var types = (JsObject)Tables.Get("PTYPES");
        double met = 0, people = 0;
        foreach (var x in provinces)
            foreach (var item in Items(x, "pops"))
            {
                var q = (JsObject)item!;
                if (!Js.StrictEquals(((JsObject)types[Js.Str(q.Get("t"))]!).Get("s"), 0.0)) continue;
                met += N(q, "n") * N(q, "ld");
                people += N(q, "n");
            }
        return Helpers.Round(100 * met / Math.Max(1, people));
    }

    private static List<object?> Within(List<object?>? list, double from, double to) =>
        list?.Where(x => N((JsObject)x!, "t") >= from && N((JsObject)x!, "t") < to).ToList() ?? [];

    private static JsObject Without(JsObject o)
    {
        var copy = new JsObject();
        foreach (var (key, value) in o) if (key != "development") copy[key] = value;
        return copy;
    }

    private static double Nullish(object? value, double fallback) =>
        value is null or JsUndefined ? fallback : Js.Num(value);

    private static double N(JsObject o, string key) => Js.Num(o.Get(key));
    private static JsObject Obj(JsObject o, string key) => (JsObject)o[key]!;
    private static List<object?> Items(JsObject o, string key) => (List<object?>)o[key]!;
}
