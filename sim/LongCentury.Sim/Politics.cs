#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static class Politics
{
    public static void SetRuling(JsObject country, string ideology)
    {
        country["ideo"] = ideology;
        var party = (JsObject)((JsObject)Tables.Get("PARTY_OF"))[ideology]!;
        country["econ"] = party.Get("econ");
        country["trade"] = party.Get("trade");
        country["cit"] = party.Get("cit");
        var trade = (JsObject)((JsObject)Tables.Get("TRADE"))[Js.Str(country.Get("trade"))]!;
        var maximum = Js.Num(trade.Get("max"));
        if (Js.Num(country.Get("tariff")) > maximum)
            country["tariff"] = maximum;
    }

    public static JsObject? VoteOnLandRevenue(State state, JsObject country, object? amended)
    {
        var previous = country.Get("landRevenue") as JsObject;
        if (previous is not null &&
            (Js.Truthy(previous.Get("enacted")) || Js.StrictEquals(previous.Get("month"), (double)state.T)))
            return null;

        var result = LandRevenue.Vote(state, country, amended);
        var passes = Js.Truthy(result.Get("passes"));
        result["amended"] = amended;
        result["month"] = (double)state.T;
        result["enacted"] = passes;
        result["movement"] = passes ? 0.0 :
            Math.Min(1, Js.Or0(previous?.Get("movement")) + Js.Num(result.Get("yes")));
        country["landRevenue"] = result;
        return result;
    }

    public static JsObject Votes(State state, JsObject country)
    {
        var ideologies = Tables.List("IK");
        var ideologyData = (JsObject)Tables.Get("IDEOS");
        var reforms = (JsObject)country.Get("reforms")!;
        var weights = (JsObject)Tables.List("VOTEW")[(int)Js.Or0(reforms.Get("vote"))]!;
        var year = Helpers.YearOf(state.T);
        var votes = new JsObject();
        foreach (var ideology in ideologies)
            votes[Js.Str(ideology)] = 0.0;

        foreach (var province in Helpers.ProvsOf(state, Js.Str(country.Get("tag"))))
        {
            if (!Js.Truthy(province.Get("col"))) continue;
            foreach (var item in (List<object?>)province.Get("pops")!)
            {
                var pop = (JsObject)item!;
                if (!Investment.Accepted(country, pop.Get("c")) && !Js.StrictEquals(country.Get("cit"), "res"))
                    continue;
                var weight = Js.Num(pop.Get("n")) * Js.Or0(weights.Get(Js.Str(pop.Get("t"))));
                if (!Js.Truthy(weight)) continue;
                var support = (JsObject)pop.Get("id")!;
                foreach (var ideology in ideologies)
                {
                    var key = Js.Str(ideology);
                    var definition = (JsObject)ideologyData.Get(key)!;
                    if (Js.Num(definition.Get("y")) <= year)
                        votes[key] = Js.Num(votes.Get(key)) + Js.Or0(support.Get(key)) * weight;
                }
            }
        }
        return votes;
    }

    public static JsObject UpperHouse(State state, JsObject country)
    {
        var ideologies = Tables.List("IK");
        var popTypes = (JsObject)Tables.Get("PTYPES");
        var votes = new JsObject();
        foreach (var ideology in ideologies)
            votes[Js.Str(ideology)] = 0.0;

        foreach (var province in Helpers.ProvsOf(state, Js.Str(country.Get("tag"))))
        {
            foreach (var item in (List<object?>)province.Get("pops")!)
            {
                var pop = (JsObject)item!;
                var popType = (JsObject)popTypes.Get(Js.Str(pop.Get("t")))!;
                var stratum = Js.Num(popType.Get("s"));
                if (stratum == 0) continue;
                var weight = Js.Num(pop.Get("n")) * (stratum == 2 ? 3 : 1);
                var support = (JsObject)pop.Get("id")!;
                foreach (var ideology in ideologies)
                {
                    var key = Js.Str(ideology);
                    votes[key] = Js.Num(votes.Get(key)) + Js.Or0(support.Get(key)) * weight;
                }
            }
        }

        double total = 0;
        foreach (var ideology in ideologies)
            total += Js.Num(votes.Get(Js.Str(ideology)));
        foreach (var ideology in ideologies)
        {
            var key = Js.Str(ideology);
            votes[key] = Js.Truthy(total) ? Js.Num(votes.Get(key)) / total : 0.0;
        }
        return votes;
    }

    public static void Election(State state, JsObject country)
    {
        var votes = Votes(state, country);
        var old = Js.Str(country.Get("ideo"));
        var best = old;
        double total = 0, bestVotes = -1;
        foreach (var entry in votes)
        {
            var count = Js.Num(entry.Value);
            total += count;
            if (!(count > bestVotes)) continue;
            bestVotes = count;
            best = entry.Key;
        }
        if (!Js.Truthy(total)) return;

        var lastVote = new JsObject();
        country["lastVote"] = lastVote;
        foreach (var entry in votes)
            lastVote[entry.Key] = Helpers.R2(Js.Num(entry.Value) / total);

        var reforms = (JsObject)country.Get("reforms")!;
        if (Js.Num(reforms.Get("parties")) < 2 && Helpers.Rng(state) < .5)
            best = old;
        SetRuling(country, best);

        var tag = Js.Str(country.Get("tag"));
        var current = (JsObject)state.Nations.Get(tag)!;
        if (tag == state.Player || (best != old && Js.Num(((JsObject)current.Get("stat")!).Get("pop")) > 20000))
        {
            var ideology = (JsObject)((JsObject)Tables.Get("IDEOS")).Get(best)!;
            var name = Js.Str(ideology.Get("n")).ToLowerInvariant();
            var outcome = best == old ? "keep" : "take";
            Money.Msg(state, "politics", $"{Js.Str(country.Get("n"))} votes: the {name}s {outcome} power.");
        }
    }

    private static JsObject Chamber(State state, JsObject country) =>
        Js.Truthy(country.Get("uh")) ? (JsObject)country.Get("uh")! : UpperHouse(state, country);

    public static double ReformSupport(State state, JsObject country, string kind)
    {
        var side = (JsObject)((JsObject)Tables.Get("REF_SIDE")).Get(kind)!;
        double total = 0;
        foreach (var entry in Chamber(state, country))
            total += Js.Num(entry.Value) * Js.Or0(side.Get(entry.Key));
        return total;
    }

    private static double ReformPreference(JsObject pop, string kind)
    {
        var support = (JsObject)pop.Get("id")!;
        var socialist = Js.Num(support.Get("SOC"));
        return kind == "p" ? Js.Num(support.Get("LIB")) + socialist + Js.Num(support.Get("ANL"))
            : socialist + Js.Num(support.Get("COM"));
    }

    public static double ReformPressure(State state, JsObject country, string kind)
    {
        var popTypes = (JsObject)Tables.Get("PTYPES");
        double demand = 0, population = 0;
        foreach (var province in Helpers.ProvsOf(state, Js.Str(country.Get("tag"))))
        {
            foreach (var item in (List<object?>)province.Get("pops")!)
            {
                var pop = (JsObject)item!;
                var popType = (JsObject)popTypes.Get(Js.Str(pop.Get("t")))!;
                if (Js.Num(popType.Get("s")) == 2) continue;
                var count = Js.Num(pop.Get("n"));
                demand += Js.Num(pop.Get("mil")) * Js.Num(pop.Get("con")) / 10
                    * ReformPreference(pop, kind) * count;
                population += count;
            }
        }
        return Js.Truthy(population) ? demand / population : 0;
    }

    public static JsObject FranchiseConcession(State state, JsObject country)
    {
        var chamber = Chamber(state, country);
        var supporters = Js.Or0(chamber.Get("LIB")) + Js.Or0(chamber.Get("SOC")) + Js.Or0(chamber.Get("ANL"));
        var undecided = Js.Or0(chamber.Get("CON"));
        var stat = (JsObject)country.Get("stat")!;
        var income = stat.Get("inc");
        var cost = Math.Ceiling((Js.Truthy(income) ? Js.Num(income) : 1000) * .5);
        return new JsObject
        {
            ["supporters"] = supporters,
            ["undecided"] = undecided,
            ["opponents"] = Math.Max(0, 1 - supporters - undecided),
            ["cost"] = cost,
            ["available"] = !Js.StrictEquals(country.Get("gov"), "abs") && ReformSupport(state, country, "p") < .5
                && supporters + undecided * .6 >= .5 && Js.Num(country.Get("tr")) >= cost,
        };
    }

    public static JsObject CanReform(State state, JsObject country, JsObject reform, bool concession = false)
    {
        var id = Js.Str(reform.Get("id"));
        var kind = Js.Str(reform.Get("k"));
        var levels = (List<object?>)reform.Get("lv")!;
        var reforms = (JsObject)country.Get("reforms")!;
        if (Js.Or0(reforms.Get(id)) >= levels.Count - 1)
            return ReformResult(false, "At the highest level.");
        var year = reform.Get("y");
        if (Js.Truthy(year) && Helpers.YearOf(state.T) < Js.Num(year))
            return ReformResult(false, $"Not before {Js.Str(year)}.");
        if (Js.StrictEquals(country.Get("gov"), "abs") && kind == "p" && id != "slavery" && id != "press")
            return ReformResult(false, "An absolute monarchy grants no political reforms.");
        var cooldown = Js.Or0(country.Get("cd"));
        if (cooldown > state.T)
            return ReformResult(false, $"The government can pass another reform after {Helpers.DateStr((int)cooldown)}.");

        var support = ReformSupport(state, country, kind);
        var pressure = ReformPressure(state, country, kind);
        if (id == "vote" && concession && Js.Truthy(FranchiseConcession(state, country).Get("available")))
            return ReformResult(true, "Moderates accept the transition grant.");
        if (support >= .5) return ReformResult(true, "The upper house supports it.");
        if (pressure >= 1.2) return ReformResult(true, "The people demand it.");
        var percent = Js.Str(Helpers.Round(support * 100));
        return ReformResult(false, $"The upper house is {percent}% in favor; it needs half, or popular pressure.");
    }

    private static JsObject ReformResult(bool ok, string message) =>
        new() { ["ok"] = ok, [ok ? "how" : "why"] = message };

    public static JsObject PassReform(State state, JsObject country, string id, bool concession = false)
    {
        var reform = Tables.List("REFORMS").Cast<JsObject>().First(r => Js.StrictEquals(r.Get("id"), id));
        var ordinary = CanReform(state, country, reform);
        var ordinaryOk = Js.Truthy(ordinary.Get("ok"));
        var result = ordinaryOk ? ordinary : CanReform(state, country, reform, concession);
        if (!Js.Truthy(result.Get("ok"))) return result;

        if (!ordinaryOk && id == "vote" && concession)
            country["tr"] = Js.Num(country.Get("tr")) - Js.Num(FranchiseConcession(state, country).Get("cost"));
        var reforms = (JsObject)country.Get("reforms")!;
        var level = Js.Or0(reforms.Get(id)) + 1;
        reforms[id] = level;
        country["cd"] = (double)state.T + 12;
        var kind = Js.Str(reform.Get("k"));
        var tag = Js.Str(country.Get("tag"));
        foreach (var province in Helpers.ProvsOf(state, tag))
        {
            foreach (var item in (List<object?>)province.Get("pops")!)
            {
                var pop = (JsObject)item!;
                var ideology = (JsObject)pop.Get("id")!;
                pop["mil"] = Helpers.Clamp(Js.Num(pop.Get("mil")) - ReformPreference(pop, kind) * 1.5
                    + Js.Num(ideology.Get("REA")) * .8, 0, 10);
            }
        }
        if (id == "vote" && Js.StrictEquals(country.Get("gov"), "abs"))
            country["gov"] = "const";
        if (tag == state.Player || Js.Num(((JsObject)country.Get("stat")!).Get("pop")) > 20000)
        {
            var name = Js.Str(reform.Get("n")).ToLowerInvariant();
            var levelName = Js.Str(((List<object?>)reform.Get("lv")!)[(int)level]).ToLowerInvariant();
            Money.Msg(state, "politics", $"{Js.Str(country.Get("n"))}: {name}, {levelName}.");
        }
        return new JsObject { ["ok"] = true };
    }
}
