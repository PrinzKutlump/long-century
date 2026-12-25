#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// U6 (#2200, src/ui2.js 123-162): the player's long goals and the score out of 100, counted outside the monthly
/// simulation as the old game did. Nothing calls this yet: the later goals screen ticket adds two lines inside the
/// Task.Run of ClockPoll in godot/app/CampaignHost.cs, Objectives.Begin(state) before Turn.AdvanceCampaign and
/// if (advanced) Objectives.Month(state) after it. Turn.cs never calls this (it would move the seed-7 hash) and
/// nothing here draws from Helpers.Rng. The baseline sits in G["obj"], saved with the game like every other G key,
/// so Save.cs and State.cs do not change; no text here: the screen writes its words from Id, Now and Target.
/// </summary>
public static class Objectives
{
    public const int EndMonth = 1200;

    /// <summary>One goal now: progress clamped to 0..1, the weight it counts by, Now/Target for the screen. Held only on keep goals.</summary>
    public sealed record Goal(string Id, double Progress, double Weight, double Now, double Target,
        int? Held = null, bool OnTrack = false, int? DoneMonth = null);

    /// <summary>Nation rows: data only (H3e), the code below tests Kind, never a tag. Extra: the unify key, the expand least, the rail plus.</summary>
    private sealed record Row(string Id, string Kind, double Weight, string Key = "", double Least = 0, double Plus = 0);

    private static readonly Row[] Hold14 = [new("h_hold", "hold", 14)];
    private static readonly Row[] Expand14 = [new("h_exp", "expand", 14, "", 3)];
    private static readonly Dictionary<string, Row[]> Rows = new(StringComparer.Ordinal)
    {
        ["PRU"] = [new("h_ger", "unify", 26, "GER")], ["SAR"] = [new("h_ita", "unify", 26, "ITA")],
        ["USA"] = [new("h_sla", "abolish", 18), new("h_hold", "hold", 14)],
        ["AUS"] = Hold14, ["OTT"] = Hold14, ["CHI"] = Hold14, ["SPA"] = Hold14,
        ["GBR"] = [new("h_hold", "hold", 10), new("h_navy", "navy", 14)],
        ["FRA"] = Expand14, ["JAP"] = Expand14,
        ["RUS"] = [new("h_hold", "hold", 14), new("h_exp", "expand", 14, "", 3), new("h_rail", "rail", 12, "", 0, 30)],
    };

    /// <summary>objInit: keep the stored baseline when it is the player's, else store a fresh one (t0 is this month).</summary>
    public static void Begin(State state)
    {
        if (Player(state) is not { } country) return;
        var tag = Js.Str(country.Get("tag"));
        if (state.G.Get("obj") is JsObject stored && Js.Str(stored.Get("tag")) == tag) return;
        state.G["obj"] = Baseline(state, country);
    }

    /// <summary>objMonth: count the months each keep goal stays true (never reset), then report the goals newly reached, once each.</summary>
    public static List<string> Month(State state)
    {
        if (Player(state) is not { } country) return new List<string>();
        Begin(state);
        var tag = Js.Str(country.Get("tag"));
        var o = (JsObject)state.G["obj"]!;
        var h = (JsObject)o["h"]!;
        var d = (JsObject)o["d"]!;
        if (Diplomacy.IsGreatPower(state, tag)) Bump(h, "g_gp");
        if (Rank(state, tag) == 1) Bump(h, "g_top");
        if (Kept(state, o, tag) == Ids(o).Count) Bump(h, "h_hold");
        if (Rows.TryGetValue(tag, out var rows) && rows.Any(row => row.Kind == "navy") && Fleet(state, tag) >= Rival(state, tag))
            Bump(h, "h_navy");
        var reached = new List<string>();
        foreach (var goal in List(state, country))
            if (goal.Progress >= 1 && !d.ContainsKey(goal.Id)) { d[goal.Id] = (double)state.T; reached.Add(goal.Id); }
        return reached;
    }

    /// <summary>objList: the goals now, in the old order. Never changes the state; a nation with no baseline works from a temporary one.</summary>
    public static List<Goal> List(State state, JsObject c)
    {
        var tag = Js.Str(c.Get("tag"));
        var o = state.G.Get("obj") is JsObject stored && Js.Str(stored.Get("tag")) == tag ? stored : Baseline(state, c);
        var own = Helpers.ProvsOf(state, tag);
        var h = o.Get("h") as JsObject;
        var ids = Ids(o);
        var kept = Kept(state, o, tag);
        var rank = Rank(state, tag);
        var great = Diplomacy.IsGreatPower(state, tag);
        var stat = c.Get("stat") as JsObject;
        var score = c.Get("score") as JsObject;
        double lit = Js.Or0(stat?.Get("lit")), ind = Js.Or0(score?.Get("ind")), pop = Js.Or0(stat?.Get("pop"));
        var techs = (c.Get("tech") as JsObject)?.Count ?? 0;
        var fed = Fed(own);
        var rail = Rail(own);
        double r0 = Js.Or0(o.Get("r0")), l0 = Js.Or0(o.Get("l0")), i0 = Js.Or0(o.Get("i0")), pop0 = Js.Or0(o.Get("pop0")),
            n0 = Js.Or0(o.Get("n0")), p0 = Js.Or0(o.Get("p0")), rail0 = Js.Or0(o.Get("rail0"));
        var goals = new List<Goal>();
        double Hold(string id) => Js.Or0(h?.Get(id)) / Math.Max(1, EndMonth - Js.Or0(o.Get("t0")));
        int? HeldOf(string id) => (int)Js.Or0(h?.Get(id));
        void Add(string id, double progress, double weight, double now, double target, bool onTrack = false, int? held = null) =>
            goals.Add(new Goal(id, Clamp01(progress), weight, now, target, held, onTrack, Done(o, id)));

        if (Js.Truthy(o.Get("gp0"))) Add("g_gp", Hold("g_gp"), 22, rank, 8, great, HeldOf("g_gp"));
        else Add("g_gp", great ? 1 : (r0 - rank) / Math.Max(1, r0 - 8), 22, rank, 8);
        var rankT = Math.Max(1, Helpers.Round(r0 * .45));
        if (r0 == 1) Add("g_top", Hold("g_top"), 14, rank, 1, rank == 1, HeldOf("g_top"));
        else if (r0 <= 3) Add("g_top", (r0 - rank) / Math.Max(1, r0 - 1), 14, rank, 1);
        else Add("g_rank", (r0 - rank) / Math.Max(1, r0 - rankT), 14, rank, rankT);
        var litT = Math.Min(.92, Math.Max(.6, l0 + .3));
        Add("g_lit", (lit - l0) / Math.Max(.05, litT - l0), 12, lit, litT);
        var indT = Math.Max(150, Helpers.Round(i0 * 8));
        Add("g_ind", (ind - i0) / Math.Max(1, indT - i0), 14, ind, indT);
        var fedT = Math.Min(.97, Math.Max(.7, p0 + .12));
        Add("g_fed", (fed - p0) / Math.Max(.05, fedT - p0), 10, fed, fedT);
        var popT = Helpers.Round(pop0 * 1.7);
        Add("g_pop", (pop - pop0) / Math.Max(1, popT - pop0), 8, pop, popT);

        Row[] rows = Rows.TryGetValue(tag, out var nationRows) ? nationRows : [];
        foreach (var row in rows)
            switch (row.Kind)
            {
                case "unify":
                    var rule = (JsObject)((JsObject)Tables.Get("UNIFY"))[row.Key]!;
                    var need = (List<object?>)rule["need"]!;
                    var lands = need.Count(id => Js.StrictEquals(Helpers.P(state, Js.Str(id))?.Get("o"), tag));
                    var min = Js.Or0(rule.Get("min"));
                    Add(row.Id, Js.StrictEquals(c.Get("formed"), row.Key) ? 1 : lands / min * .9, row.Weight, lands, min);
                    break;
                case "abolish":
                    var level = Js.Or0((c.Get("reforms") as JsObject)?.Get("slavery"));
                    Add(row.Id, level / 2, row.Weight, level, 2);
                    break;
                case "hold":
                    Add(row.Id, Hold(row.Id), row.Weight, kept, ids.Count, kept == ids.Count, HeldOf(row.Id));
                    break;
                case "navy":
                    var ships = Fleet(state, tag);
                    var rival = Math.Max(1, Rival(state, tag));
                    Add(row.Id, Hold(row.Id), row.Weight, ships, rival, ships >= rival, HeldOf(row.Id));
                    break;
                case "expand":
                    var gain = Math.Max(row.Least, Helpers.Round(n0 * .5));
                    Add(row.Id, (own.Count - n0) / gain, row.Weight, own.Count - n0, gain);
                    break;
                case "rail":
                    Add(row.Id, (rail - rail0) / row.Plus, row.Weight, rail, rail0 + row.Plus);
                    break;
            }

        if (!Js.Truthy(o.Get("civ0")))
            Add("h_civ", Js.Truthy(c.Get("civ")) ? 1 : (Clamp01(lit / .18) + Clamp01(techs / 10.0)) / 2 * .95, 18, techs, 10);
        if (!rows.Any(row => row.Id == "h_hold"))
            Add("h_hold", Hold("h_hold"), 10, kept, ids.Count, kept == ids.Count, HeldOf("h_hold"));
        if (Js.Truthy(c.Get("civ")) && !rows.Any(row => row.Kind is "unify" or "abolish" or "expand"))
        {
            var grow = Math.Max(2, Helpers.Round(n0 * .5));
            Add("h_exp", (own.Count - n0) / grow, 10, own.Count - n0, grow);
        }
        return goals;
    }

    /// <summary>objScore: every goal counts by its weight, partial progress included; 0 when there are no goals.</summary>
    public static int Score(IReadOnlyList<Goal> goals)
    {
        double weight = 0, weighted = 0;
        foreach (var goal in goals) { weight += goal.Weight; weighted += goal.Weight * goal.Progress; }
        return weight != 0 ? (int)Helpers.Round(weighted / weight * 100) : 0;
    }

    /// <summary>me(): the player's nation, with the ai flag off; null when there is none.</summary>
    private static JsObject? Player(State state)
    {
        var country = state.Player is { } tag ? Helpers.C(state, tag) : null;
        return country is not null && !Js.Truthy(country.Get("ai")) ? country : null;
    }

    /// <summary>objInit's baseline, in the old field order; a missing or null number counts as 0 (Js.Or0).</summary>
    private static JsObject Baseline(State state, JsObject c)
    {
        var tag = Js.Str(c.Get("tag"));
        var own = Helpers.ProvsOf(state, tag);
        var stat = c.Get("stat") as JsObject;
        var lit = Js.Or0(stat?.Get("lit"));
        var pop = Js.Or0(stat?.Get("pop"));
        return new JsObject
        {
            ["tag"] = tag, ["r0"] = (double)Rank(state, tag),
            ["l0"] = Helpers.Round(lit * 1e4) / 1e4, ["i0"] = Js.Or0((c.Get("score") as JsObject)?.Get("ind")),
            ["pop0"] = pop != 0 ? Helpers.Round(pop) : 1.0, ["initialProvinces"] = own.Select(p => p.Get("id")).ToList(),
            ["n0"] = Math.Max(1.0, own.Count), ["p0"] = Helpers.Round(Fed(own) * 1e4) / 1e4,
            ["rail0"] = Rail(own), ["civ0"] = Js.Truthy(c.Get("civ")) ? 1.0 : 0.0,
            ["gp0"] = Diplomacy.IsGreatPower(state, tag) ? 1.0 : 0.0, ["t0"] = (double)state.T,
            ["h"] = new JsObject(), ["d"] = new JsObject(),
        };
    }

    /// <summary>G.rank.indexOf(tag)+1, 0 when the tag is not ranked, as in the old game.</summary>
    private static int Rank(State state, string tag)
    {
        var ranked = state.G.Get("rank") as List<object?> ?? [];
        for (var i = 0; i < ranked.Count; i++) if (Js.StrictEquals(ranked[i], tag)) return i + 1;
        return 0;
    }

    private static List<object?> Ids(JsObject o) => o.Get("initialProvinces") as List<object?> ?? [];

    /// <summary>startingHoldings: how many of the provinces we began with are still ours.</summary>
    private static int Kept(State state, JsObject o, string tag) => Ids(o).Count(id => Js.StrictEquals(Helpers.P(state, Js.Str(id))?.Get("o"), tag));

    /// <summary>o.h[id]=(o.h[id]||0)+1: never reset, and never touched while its test is false.</summary>
    private static void Bump(JsObject h, string id) => h[id] = Js.Or0(h.Get(id)) + 1;

    private static int? Done(JsObject o, string id) => o.Get("d") is JsObject d && d.Get(id) is double month ? (int)month : null;

    private static double Clamp01(double x) => x < 0 ? 0 : x > 1 ? 1 : x;

    /// <summary>natFig's poor: life needs met among the lower stratum, weighted by households; 1 when there are none.</summary>
    private static double Fed(IReadOnlyList<JsObject> own)
    {
        var types = (JsObject)Tables.Get("PTYPES");
        var low = own.SelectMany(province => (List<object?>)province["pops"]!).OfType<JsObject>()
            .Where(q => types[Js.Str(q.Get("t"))] is JsObject type && Js.Num(type.Get("s")) == 0).ToList();
        var people = low.Sum(q => Js.Or0(q.Get("n")));
        return people != 0 ? low.Sum(q => Js.Or0(q.Get("ld")) * Js.Or0(q.Get("n"))) / people : 1;
    }

    private static double Rail(IReadOnlyList<JsObject> own) =>
        Helpers.Sum(own, province => Js.Or0(province.Get("rail")));

    /// <summary>fleetOf: the ships a tag has afloat, rebels aside.</summary>
    private static double Fleet(State state, string tag) =>
        Helpers.Sum(((List<object?>)state.G["armies"]!).OfType<JsObject>().Where(army =>
            Js.StrictEquals(army.Get("o"), tag) && Js.Truthy(army.Get("naval")) && !Js.Truthy(army.Get("reb"))),
            army => ((List<object?>)army["u"]!).Count);

    /// <summary>The largest fleet among the other living nations, 0 when there is none.</summary>
    private static double Rival(State state, string tag) => state.Nations
        .Where(entry => entry.Key != tag && entry.Value is JsObject country && Js.Truthy(country.Get("alive")))
        .Select(entry => Fleet(state, entry.Key)).DefaultIfEmpty(0).Max();
}
