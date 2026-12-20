#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>Order handling for the programme definitions in src/programmes.js and src/prog_tanzimat.js.</summary>
public static class Programmes
{
    private static readonly Dictionary<string, (double Base, string[] Pro, string[] Con)> OddsByChoice = new()
    {
        ["full"] = (.5, ["bureaucrats", "army"], ["ayan", "ulema"]),
        ["slow"] = (.62, ["bureaucrats"], ["ayan"]),
        ["conscript"] = (.45, ["army", "bureaucrats"], ["ayan", "ulema"]),
        ["levy"] = (.6, ["army", "ayan"], []),
        ["centralise"] = (.4, ["bureaucrats", "army"], ["ayan"]),
        ["notables"] = (.6, ["ayan"], ["bureaucrats"]),
        ["equal"] = (.5, ["bureaucrats"], ["ulema"]),
        ["limited"] = (.62, ["bureaucrats"], ["ulema"]),
        ["treasury"] = (.7, ["bureaucrats"], []),
        ["parliament"] = (.45, ["bureaucrats", "army"], ["ulema", "ayan"]),
        ["autocratic"] = (.6, ["army", "bureaucrats"], []),
    };

    public static JsObject Order(State state, JsObject country, JsObject command)
    {
        var definitions = (JsObject)Tables.Get("PROGRAMMES");
        if (command.Get("id") is not string id || definitions.Get(id) is not JsObject definition ||
            country.Get("prog") is not JsObject entries || entries.Get(id) is not JsObject programme)
            return Refuse("Not begun.");
        if (Js.Truthy(programme.Get("done")))
            return Refuse(Js.StrictEquals(programme.Get("done"), "complete") ? "Finished." : "Failed.");
        var (phase, reason) = OpenPhase(state, country, definition, programme);
        if (phase is null) return Refuse(reason);
        var phases = (List<object?>)definition["phases"]!;
        var phaseIndex = N(programme, "phase");
        var phaseId = (string)phase["id"]!;
        var history = (List<object?>)programme["hist"]!;
        var choices = (List<object?>)phase["choices"]!;
        var choice = choices.OfType<JsObject>().FirstOrDefault(row => Js.StrictEquals(row.Get("id"), command.Get("choice")));
        if (choice is null) return Refuse("Unknown choice.");

        var cost = (JsObject)choice["cost"]!;
        var treasury = N(country, "tr");
        var research = Z(country, "rp");
        if (!CanAfford(country, cost)) return Refuse("We cannot pay for that.");

        var choiceId = (string)choice["id"]!;
        var flags = (JsObject)programme["flags"]!;
        var support = (JsObject)programme["support"]!;
        var momentum = N(programme, "momentum");
        var odds = Odds(country, programme, definition, support, flags, choiceId, momentum);
        country["tr"] = treasury - Z(cost, "tr");
        country["rp"] = research - Z(cost, "rp");
        var won = Helpers.Rng(state) < odds;
        foreach (var (group, raw) in (JsObject)choice["sup"]!)
        {
            var delta = Js.Num(raw);
            support[group] = Helpers.Clamp(Z(support, group) + (won ? delta : Helpers.Round(delta / 2)), 0, 100);
        }

        history.Add(new JsObject { ["t"] = (double)state.T, ["ph"] = phaseId, ["ch"] = choiceId, ["win"] = won ? 1.0 : 0.0 });
        if (history.Count > 12) history.RemoveAt(0);
        var change = Projects.Or(choice.Get("mom"), 5);
        programme["momentum"] = Helpers.Clamp(momentum + (won ? change : -change), 0, 100);
        ApplyEffect(state, country, flags, choiceId, won);

        var announce = Js.StrictEquals(country.Get("tag"), state.G.Get("player")) || Z(country.Get("stat") as JsObject, "pop") > 20000;
        var phaseName = Js.Str(phase.Get("n"));
        var nation = Js.Str(country.Get("n"));
        if (won)
        {
            programme["phase"] = ++phaseIndex;
            programme["stall"] = 0.0;
            if (phaseIndex >= phases.Count)
            {
                programme["done"] = "complete";
                if (announce) Money.Msg(state, "politics", $"{nation}: {definition["n"]} is complete.");
            }
        }
        else
        {
            var stalls = N(programme, "stall") + 1;
            programme["stall"] = stalls;
            if (stalls >= Projects.Or(definition.Get("stallMax"), 3) || N(programme, "momentum") <= 0)
                programme["done"] = "failed";
            if (announce) Money.Msg(state, "politics", $"{nation}: {phaseName} fails.");
        }
        var result = won ? "succeeds." : "fails.";
        return new() { ["ok"] = true, ["win"] = won, ["txt"] = $"{phaseName}: {choice["n"]} {result}" };
    }

    internal static string? BestChoice(State state, JsObject country, JsObject definition, JsObject programme)
    {
        var (phase, _) = OpenPhase(state, country, definition, programme);
        if (phase is null) return null;

        var lean = definition.Get("lean") as JsObject;
        var minimum = 5 - Z(lean, Js.Str(country.Get("tag")));
        var income = Math.Max(1, Z(country.Get("stat") as JsObject, "inc"));
        var research = Math.Max(1, Z(country, "rp"));
        var support = (JsObject)programme["support"]!;
        var flags = (JsObject)programme["flags"]!;
        string? best = null;
        foreach (var choice in ((List<object?>)phase["choices"]!).OfType<JsObject>())
        {
            var cost = (JsObject)choice["cost"]!;
            if (!CanAfford(country, cost)) continue;
            var id = (string)choice["id"]!;
            var probability = Odds(country, programme, definition, support, flags, id, N(programme, "momentum"));
            var spent = Z(cost, "tr") / income * 2 + Z(cost, "rp") / research * 2;
            var value = probability * Z(choice, "gain") - (1 - probability) * Z(choice, "loss") - spent;
            if (!(value > minimum)) continue;
            minimum = value;
            best = id;
        }
        return best;
    }

    private static bool CanAfford(JsObject country, JsObject cost) =>
        N(country, "tr") >= Z(cost, "tr") && Z(country, "rp") >= Z(cost, "rp");

    private static (JsObject? Phase, string Reason) OpenPhase(State state, JsObject country,
        JsObject definition, JsObject programme)
    {
        var phases = (List<object?>)definition["phases"]!;
        var phaseIndex = N(programme, "phase");
        if (phaseIndex < 0 || phaseIndex >= phases.Count || phaseIndex != Math.Truncate(phaseIndex))
            return (null, "No phase.");
        var phase = (JsObject)phases[(int)phaseIndex]!;
        var year = Z(phase, "from");
        if (year > Helpers.YearOf(state.T)) return (null, $"Not before {Js.Str(year)}.");

        var history = (List<object?>)programme["hist"]!;
        if (history.Count > 0 && history[^1] is JsObject last && !Js.Truthy(last.Get("win")) && state.T - N(last, "t") < 12)
            return (null, "The court needs a year after the last failed attempt.");
        var phaseId = (string)phase["id"]!;
        if (phaseId != "p5")
        {
            if (country.Get("war") is List<object?> wars && wars.Count > 0) return (null, "Not in the middle of a war.");
            if (phaseId is "p1" or "p2" or "p6" && Z(country, "we") > 40) return (null, "The army and treasury are too worn out.");
        }
        return (phase, "");
    }

    private static double Odds(JsObject country, JsObject programme, JsObject definition, JsObject support,
        JsObject flags, string choice, double momentum)
    {
        if (choice == "borrow")
        {
            var income = Math.Max(1, Z(country.Get("stat") as JsObject, "inc"));
            return N(country, "tr") > income * 6 ? .1 :
                Helpers.Clamp(.75 - 1.2 * Z(country, "debt") / (income * 12) + (momentum - 50) / 250, .1, .85);
        }

        var (basis, pro, con) = OddsByChoice[choice];
        var backers = (IEnumerable<string>)pro;
        if (choice is "equal" or "parliament") backers = backers.Concat(((JsObject)definition["patrons"]!).Keys);
        double Average(IEnumerable<string> groups) => groups.Select(group =>
            support.Get(group) is null or JsUndefined ? 50 : N(support, group)).DefaultIfEmpty(50).Average();
        return Helpers.Clamp(basis + .05 + (Average(backers) - Average(con)) / 250 + (momentum - 50) / 250
            - .05 * N(programme, "stall") + (Js.Truthy(flags.Get("loan")) ? .05 : 0), .08, .92);
    }

    private static void ApplyEffect(State state, JsObject country, JsObject flags, string choice, bool won)
    {
        var tag = Js.Str(country.Get("tag"));
        var provinces = Helpers.ProvsOf(state, tag);
        bool Accepted(JsObject pop) => Investment.Accepted(country, pop.Get("c"));
        bool Minority(JsObject pop) => !Accepted(pop);

        void Militancy(double delta, Func<JsObject, bool>? filter = null)
        {
            foreach (var province in provinces)
                foreach (var pop in ((List<object?>)province["pops"]!).OfType<JsObject>())
                    if (filter is null || filter(pop))
                        pop["mil"] = Helpers.Clamp(N(pop, "mil") + delta, 0, 10);
        }
        void Unrest(double delta)
        {
            foreach (var province in provinces)
                province["un"] = Helpers.Clamp(Z(province, "un") + delta, 0, 100);
        }
        void Relations(double delta, params string[] partners)
        {
            foreach (var partner in partners)
                if (partner != tag && Helpers.C(state, partner) is { } other && Js.Truthy(other.Get("alive")))
                {
                    var our = (JsObject)country["rel"]!;
                    var their = (JsObject)other["rel"]!;
                    our[partner] = Z(our, partner) + delta;
                    their[tag] = Z(their, tag) + delta;
                }
        }
        void Bonus(string key, double delta)
        {
            if (country["gwx"] is not JsObject bonuses) country["gwx"] = bonuses = new JsObject();
            bonuses[key] = Z(bonuses, key) + delta;
        }
        void Modern(double delta)
        {
            if (!Js.Truthy(country.Get("civ"))) country["modern"] = Math.Min(100, Z(country, "modern") + delta);
        }
        void TaxDip(double months, double rate, double gain)
        {
            flags["dip"] = new JsObject { ["until"] = state.T + months, ["rate"] = rate };
            flags["taxGain"] = gain;
        }

        if (!won)
        {
            switch (choice)
            {
                case "full": Militancy(.5, Minority); break;
                case "conscript": Unrest(3); break;
                case "centralise": Militancy(.8); Unrest(4); break;
                case "equal": Militancy(.5); break;
                case "borrow": Relations(-3, NationTags.Of("United Kingdom")); break;
                case "parliament": Unrest(4); break;
            }
            return;
        }
        switch (choice)
        {
            case "full": Bonus("admin", .1); Militancy(-1.5, Minority); Modern(3); break;
            case "slow": Bonus("admin", .05); Militancy(-.8, Minority); break;
            case "conscript": Bonus("mil", .05); Militancy(.4, pop => Accepted(pop) && Js.StrictEquals(pop.Get("t"), NationTags.FarPop)); Modern(4); break;
            case "levy": Modern(2); break;
            case "centralise": TaxDip(30, .06, .08); Modern(4); break;
            case "notables": TaxDip(12, .03, .04); Modern(2); break;
            case "equal": Militancy(-2, Minority); Militancy(.5, Accepted); Relations(10, NationTags.Of("United Kingdom"), NationTags.Of("France"), NationTags.Of("Russia")); Modern(3); break;
            case "limited": Militancy(-.7, Minority); Relations(4, NationTags.Of("United Kingdom"), NationTags.Of("France"), NationTags.Of("Russia")); break;
            case "borrow":
                var loan = Helpers.Round(Math.Max(1, Z(country.Get("stat") as JsObject, "inc")) * 18);
                country["debt"] = Z(country, "debt") + loan;
                country["tr"] = N(country, "tr") + loan;
                flags["loan"] = Z(flags, "loan") + loan;
                flags["loanT"] = (double)state.T;
                Relations(6, NationTags.Of("United Kingdom"), NationTags.Of("France"));
                break;
            case "parliament":
                if (Js.StrictEquals(country.Get("gov"), "abs")) country["gov"] = "const";
                var reforms = (JsObject)country["reforms"]!;
                reforms["parties"] = Math.Max(2, Z(reforms, "parties"));
                Militancy(-2, Minority);
                Militancy(1, pop => Minority(pop) && N(pop, "mil") >= 4);
                Unrest(-4);
                break;
            case "autocratic": Bonus("admin", .05); Unrest(-3); break;
        }
    }

    private static double N(JsObject row, string key) => Js.Num(row.Get(key));
    private static double Z(JsObject? row, string key) => Js.Or0(row?.Get(key));
    private static JsObject Refuse(string why) => new() { ["ok"] = false, ["why"] = why };
}
