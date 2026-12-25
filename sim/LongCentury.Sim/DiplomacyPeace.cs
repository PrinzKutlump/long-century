#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Diplomacy
{
    private const int ReparationsYears = 5;

    private static JsObject WarGoal(JsObject war) =>
        (JsObject)((JsObject)Tables.Get("WARGOALS"))[Js.Str(Object(war, "goal").Get("k"))]!;

    private static string GoalName(State state, JsObject war)
    {
        var goal = Object(war, "goal");
        var name = Js.Str(WarGoal(war).Get("n")).ToLowerInvariant();
        return !Js.Truthy(goal.Get("prov")) ? name : $"{name}: {Helpers.P(state, Js.Str(goal.Get("prov")))!.Get("n")}";
    }

    private static List<object?>? ReleaseNation(string culture) => Tables.List("DORMANT").Cast<List<object?>>()
        .FirstOrDefault(d => Js.StrictEquals(d[5], culture) && !Js.Truthy(d.ElementAtOrDefault(6)));

    private static IEnumerable<JsObject> ReleaseTerms(State state, List<object?> enemies)
    {
        foreach (var value in enemies)
        {
            var tag = Js.Str(value);
            if (Helpers.C(state, tag) is not { } country || !Js.Truthy(country.Get("alive"))) continue;
            var land = Helpers.ProvsOf(state, tag);
            var total = Math.Max(1, Helpers.PopOf(state, tag));
            var accepted = country["acc"] as List<object?> ?? [];
            var cultures = land.SelectMany(p => List(p, "pops")).Cast<JsObject>()
                .Select(pop => pop.Get("c")).Where(c => !Js.StrictEquals(c, country.Get("cul")) && !accepted.Contains(c)).Distinct();
            foreach (var culture in cultures)
            {
                var code = Js.Str(culture);
                var dormant = ReleaseNation(code);
                if (dormant is null || (Helpers.C(state, Js.Str(dormant[0])) is { } active && Js.Truthy(active.Get("alive")))) continue;
                var population = 0.0;
                var provinces = 0;
                foreach (var p in land)
                {
                    var size = Number(p, "pop");
                    var matching = Helpers.Sum(List(p, "pops").Cast<JsObject>().Where(pop => Js.StrictEquals(pop.Get("c"), culture)), pop => Number(pop, "n"));
                    if (!(matching / Math.Max(1, size) > .4)) continue;
                    population += size;
                    provinces++;
                }
                if (provinces > 0)
                {
                    yield return new JsObject
                    {
                        ["key"] = "rel" + code, ["k"] = "release", ["cul"] = code, ["from"] = tag,
                        ["cost"] = Helpers.Round(25 + population / total * 30), ["n"] = "Release " + Js.Str(dormant[1]),
                    };
                }
            }
        }
    }

    public static List<JsObject> PeaceTerms(State state, JsObject war, int side)
    {
        var we = List(war, side == 1 ? "att" : "def");
        var they = List(war, side == 1 ? "def" : "att");
        var goal = Object(war, "goal");
        var terms = new List<JsObject>();
        if (side == 1) terms.Add(new JsObject
        {
            ["key"] = "goal", ["k"] = "goal", ["cost"] = WarGoal(war).Get("ws"), ["n"] = "The war goal: " + GoalName(state, war),
        });

        var occupied = state.PList.Where(p => Js.Truthy(p.Get("o")) && they.Contains(p.Get("o")) && we.Contains(p.Get("ctl")) &&
            !(side == 1 && Js.StrictEquals(goal.Get("prov"), p.Get("id")) && goal.Get("k") is "conquer" or "colony")).ToList();
        // A nation that beats off a coalition keeps its own land but takes none from the coalition.
        if (side == 2 && goal.Get("k") is "contain") occupied.Clear();
        World.JsSort(occupied, (a, b) => Number(b, "pop") - Number(a, "pop"));
        foreach (var province in occupied)
        {
            var id = province.Get("id");
            terms.Add(new JsObject
            {
                ["key"] = "prov" + Js.Str(id), ["k"] = "prov", ["id"] = id,
                ["cost"] = Helpers.Round(15 + Number(province, "pop") / Math.Max(1, Helpers.PopOf(state, Js.Str(province.Get("o")))) * 60),
                ["n"] = "Take " + Js.Str(province.Get("n")),
            });
        }
        terms.AddRange(ReleaseTerms(state, they));
        terms.Add(new JsObject
        {
            ["key"] = "reps", ["k"] = "reps", ["cost"] = 18.0, ["n"] = $"Reparations: a quarter of their income for {ReparationsYears} years",
        });
        terms.Add(new JsObject { ["key"] = "hum", ["k"] = "hum", ["cost"] = 12.0, ["n"] = "Humiliate them: prestige changes hands" });
        if (they.Any(tag => state.Nations.Any(item => item.Value is JsObject country && Js.Truthy(country.Get("alive")) &&
            Js.StrictEquals(country.Get("sphere"), tag) && !Js.StrictEquals(country.Get("tag"), tag))))
            terms.Add(new JsObject { ["key"] = "sphere", ["k"] = "sphere", ["cost"] = 20.0, ["n"] = "End their sphere: the states they lead go free" });
        return terms;
    }

    public static JsObject JudgePeaceDeal(State state, JsObject war, int side, IEnumerable<string> keys)
    {
        var items = PeaceTerms(state, war, side).Where(term => keys.Contains(Js.Str(term.Get("key")))).ToArray();
        var cost = Helpers.Sum(items, term => Number(term, "cost"));
        var score = Number(war, "ws") * (side == 1 ? 1 : -1);
        var opponent = Helpers.C(state, Js.Str(List(war, side == 1 ? "def" : "att")[0]));
        var limit = Math.Max(0, score) * .7 + Js.Or0(opponent?.Get("we")) * .4 + Math.Min(15, (Number(state.G, "t") - Number(war, "start")) / 4);
        var verdict = new JsObject { ["cost"] = cost, ["sc"] = score, ["lim"] = limit, ["n"] = (double)items.Length };
        var name = opponent is null ? "They" : Js.Str(opponent.Get("n"));
        verdict["ok"] = items.Length > 0 && !(cost > score) && !(cost > limit);
        verdict["why"] = items.Length == 0 ? "Choose at least one term."
            : cost > score ? FormattableString.Invariant($"We have {Helpers.Round(Math.Max(0, score))} war score; these terms cost {cost}.")
            : cost > limit ? FormattableString.Invariant($"{name} will not accept more than about {Helpers.Round(limit)} in terms.")
            : $"{name} would accept.";
        return verdict;
    }

    public static List<string> ApplyPeaceDeal(State state, JsObject war, int side, IEnumerable<string> keys)
    {
        var terms = PeaceTerms(state, war, side).Where(term => keys.Contains(Js.Str(term.Get("key")))).ToArray();
        var enemies = List(war, side == 1 ? "def" : "att");
        var winner = Js.Str(List(war, side == 1 ? "att" : "def")[0]);
        var winningCountry = Helpers.C(state, winner)!;
        var loser = Helpers.C(state, Js.Str(enemies[0]))!;
        var results = new List<string>();
        foreach (var term in terms)
        {
            switch (term.Get("k"))
            {
                case "prov":
                    var province = Helpers.P(state, Js.Str(term.Get("id")))!;
                    if (!Js.Truthy(province.Get("o")) || Js.StrictEquals(province.Get("o"), winner)) break;
                    TakeProvince(state, province, winner, war);
                    results.Add($"{province.Get("n")} taken");
                    break;
                case "release":
                    var culture = Js.Str(term.Get("cul"));
                    var former = Helpers.C(state, Js.Str(term.Get("from")));
                    if (former is null || !Js.Truthy(former.Get("alive"))) break;
                    Politics.RebelWin(state, former, "N:" + culture);
                    var record = ReleaseNation(culture);
                    if (record is null || Helpers.C(state, Js.Str(record[0])) is not { } released || !Js.Truthy(released.Get("alive"))) break;
                    var tag = Js.Str(released.Get("tag"));
                    Object(released, "rel")[winner] = Relation(released, winner) + 40;
                    Object(winningCountry, "rel")[tag] = Relation(winningCountry, tag) + 40;
                    results.Add($"{released.Get("n")} freed");
                    break;
                case "reps":
                    var owes = loser["owes"] as List<object?> ?? [];
                    loser["owes"] = owes.Append((object?)new JsObject
                    {
                        ["to"] = winner, ["share"] = Tables.Get("REPS_SHARE"), ["until"] = Number(state.G, "t") + ReparationsYears * 12,
                    }).ToList();
                    results.Add("reparations");
                    break;
                case "hum":
                    winningCountry["pres"] = Number(winningCountry, "pres") + 8;
                    loser["pres"] = Math.Max(0, Number(loser, "pres") - 8);
                    results.Add("humiliation");
                    break;
                case "sphere":
                    foreach (var (_, value) in state.Nations)
                    {
                        var country = (JsObject)value!;
                        if (!Js.Truthy(country.Get("alive")) || !enemies.Contains(country.Get("sphere"))) continue;
                        country["sphere"] = null;
                        country["overlord"] = null;
                    }
                    results.Add("sphere ended");
                    break;
            }
        }
        state.G["dealsN"] = Js.Or0(state.G.Get("dealsN")) + 1;
        EndWar(state, war, side == 1 ? terms.Any(i => Js.StrictEquals(i.Get("k"), "goal")) ? "att" : "white" : "def");
        return results;
    }

    /// <summary>Months after a war starts in which an attacker refuses white peace unless it is losing.</summary>
    public const int EarlyPeaceRefusalMonths = 12;

    public static JsObject OfferPeace(State state, JsObject war, string kind, IEnumerable<string>? keys = null)
    {
        var need = Number(WarGoal(war), "ws");
        var side = List(war, "att").Contains(state.G.Get("player")) ? 1 : 2;
        var score = Number(war, "ws");
        switch (kind)
        {
            case "enforce" when side == 1:
                if (!(score >= need))
                    return Refusal(FormattableString.Invariant($"They refuse: we need war score {need}, we have {Helpers.Round(score)}."));
                EndWar(state, war, "att");
                return Success("They accept our terms.");
            case "deal":
                var selection = keys?.ToArray() ?? [];
                var verdict = JudgePeaceDeal(state, war, side, selection);
                if (!Js.Truthy(verdict.Get("ok"))) return Refusal(Js.Str(verdict.Get("why")));
                var effects = ApplyPeaceDeal(state, war, side, selection);
                return Success("Peace is signed" + (effects.Count > 0 ? ": " + string.Join(", ", effects) : "") + ".");
            case "white":
                // Any attacker, player or computer, refuses an early white peace unless it is losing.
                var receiverSide = 3 - side;
                var receiverScore = receiverSide == 1 ? score : -score;
                var warAge = Number(state.G, "t") - Number(war, "start");
                if (receiverSide == 1 && warAge < EarlyPeaceRefusalMonths && receiverScore > -10)
                    return Refusal("The attacker refuses peace in the first 12 months of a war unless it is losing.");
                // The old borders need a score near even, however long the war has lasted.
                if (!((side == 1 ? score : -score) > -10))
                    return Refusal("They think they are winning.");
                EndWar(state, war, "white");
                return Success("Peace is made on the old borders.");
            case "concede":
                EndWar(state, war, side == 1 ? "def" : "att");
                return Success("We concede.");
            default: return Refusal("?");
        }
        static JsObject Refusal(string text) => new() { ["ok"] = false, ["txt"] = text };
    }

    private static void AiPeace(State state, JsObject war, int side, double remaining)
    {
        var terms = AiTerms(state, war, side, remaining);
        ComputerPeace(state, war, side, terms);
    }

    /// <summary>A peace one computer leader makes with another. A player who would pay for it is asked first.</summary>
    private static void ComputerPeace(State state, JsObject war, int side, List<string> keys)
    {
        if (AskJuniorAlly(state, war, side, keys)) return;
        if (keys.Count == 0) EndWar(state, war, side == 1 ? "att" : "def");
        else ApplyPeaceDeal(state, war, side, keys);
    }

    private static List<string> AiTerms(State state, JsObject war, int side, double remaining)
    {
        var terms = new List<string>();
        if (side == 1) terms.Add("goal");
        if (!Js.Truthy(Object(war, "goal").Get("hist")) && remaining >= 12 && Helpers.Rng(state) < .7)
        {
            var menu = PeaceTerms(state, war, side);
            var budget = remaining * .9;
            foreach (var kind in new[] { "prov", "reps", "hum", "sphere", "release" })
            foreach (var term in menu.Where(i => Js.StrictEquals(i.Get("k"), kind)))
            {
                if (kind == "release" && side == 1) continue;
                var cost = Number(term, "cost");
                if (!(cost <= budget) || (kind == "prov" && Helpers.Rng(state) >= .6)) continue;
                budget -= cost;
                terms.Add(Js.Str(term.Get("key")));
                if (kind != "prov") break;
            }
        }
        return terms;
    }

    private static void SettleLongWar(State state, JsObject war, int side)
    {
        var selection = LongWarTerms(state, war, side);
        if (selection.Count > 0) ComputerPeace(state, war, side, selection);
        else EndWar(state, war, "white");
    }

    private static List<string> LongWarTerms(State state, JsObject war, int side)
    {
        var selection = new List<string>();
        foreach (var term in PeaceTerms(state, war, side))
        {
            if (Js.StrictEquals(term.Get("k"), "goal")) continue;
            var key = Js.Str(term.Get("key"));
            if (Js.Truthy(JudgePeaceDeal(state, war, side, selection.Append(key)).Get("ok"))) selection.Add(key);
        }
        return selection;
    }

    public static void PeaceMonth(State state)
    {
        var month = Number(state.G, "t");
        foreach (var war in List(state.G, "wars").Cast<JsObject>().ToArray())
        {
            var attacker = Helpers.C(state, Js.Str(List(war, "att").FirstOrDefault()));
            var defender = Helpers.C(state, Js.Str(List(war, "def").FirstOrDefault()));
            if (attacker is null || defender is null || !Js.Truthy(attacker.Get("alive")) || !Js.Truthy(defender.Get("alive")))
            {
                EndWar(state, war, attacker is not null && Js.Truthy(attacker.Get("alive")) ? "att" : "def");
                continue;
            }
            var goal = Object(war, "goal");
            var need = Number(WarGoal(war), "ws");
            var age = month - Number(war, "start");
            var target = Js.Truthy(goal.Get("prov")) ? Helpers.P(state, Js.Str(goal.Get("prov"))) : null;
            var score = Number(war, "ws");
            if (target is not null && Js.StrictEquals(target.Get("ctl"), attacker.Get("tag")) && !Js.StrictEquals(target.Get("o"), attacker.Get("tag")))
                war["ws"] = score = Math.Min(100, score + .8);
            var july = Js.Truthy(war.Get("july"));
            if (july && age < 18) continue;
            if (age >= 18 && Math.Abs(score) < 20 && Number(attacker, "we") >= 70 && Number(defender, "we") >= 70)
            {
                if (!Js.StrictEquals(war.Get("lastStalemateMonth"), state.G.Get("t")))
                {
                    war["stalemate"] = Js.Or0(war.Get("stalemate")) + 1;
                    war["lastStalemateMonth"] = state.G.Get("t");
                }
                if (Number(war, "stalemate") >= 6)
                {
                    EndWar(state, war, "white");
                    continue;
                }
            }
            else war["stalemate"] = 0.0;
            if (IsHuman(attacker) || IsHuman(defender))
            {
                OfferToPlayer(state, war, IsHuman(attacker) ? 1 : 2);
                continue;
            }
            if (score >= need) AiPeace(state, war, 1, score - need);
            else if (score <= -Math.Max(25, need * .6) || (age > 36 && score < -10))
                AiPeace(state, war, 2, -score - Math.Max(25, need * .6));
            else if (age > (july ? 48 : 36))
            {
                if (Math.Abs(score) < 20) EndWar(state, war, "white");
                else if (score >= 20) SettleLongWar(state, war, 1);
            }
        }
        bool IsHuman(JsObject country) => Js.Truthy(state.G.Get("player")) &&
            Js.StrictEquals(country.Get("tag"), state.G.Get("player")) && !Js.Truthy(country.Get("ai"));
    }
}
