#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>Automatic programme starts and monthly effects from the frozen reference.</summary>
public static class ProgrammeMonth
{
    private const int AiDecisionInterval = 3;

    public static void Run(State state)
    {
        var definitions = (JsObject)Tables.Get("PROGRAMMES");
        if (definitions.Count == 0) return;

        foreach (var (tag, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (!Js.Truthy(country.Get("alive"))) continue;
            if (country.Get("prog") is not JsObject entries) country["prog"] = entries = new JsObject();

            foreach (var (id, raw) in definitions)
            {
                var definition = (JsObject)raw!;
                // In the exported Tanzimat definitions, lean has exactly the eligible sponsor keys.
                if (!Js.Truthy(entries.Get(id)) && Js.Truthy(definition.Get("auto")) &&
                    definition.Get("lean") is JsObject sponsors && sponsors.ContainsKey(tag))
                    entries[id] = Start(state, (JsObject)definition["groups"]!);
                if (entries.Get(id) is not JsObject programme || Js.Truthy(programme.Get("done"))) continue;
                Tick(state, country, programme, (JsObject)definition["patrons"]!);
                if (Js.Truthy(country.Get("ai")) && state.T % AiDecisionInterval == 0 &&
                    Programmes.BestChoice(state, country, definition, programme) is { } choice)
                    Commands.ExecCommand(state, tag,
                        new JsObject { ["kind"] = "programme", ["id"] = id, ["choice"] = choice }, true);
            }
        }
    }

    private static JsObject Start(State state, JsObject groups)
    {
        var support = new JsObject();
        foreach (var (id, value) in groups) support[id] = value;
        return new JsObject
        {
            ["phase"] = 0.0, ["start"] = (double)state.T, ["momentum"] = 50.0,
            ["support"] = support, ["flags"] = new JsObject(),
            ["stall"] = 0.0, ["done"] = "", ["hist"] = new List<object?>(),
        };
    }

    private static void Tick(State state, JsObject country, JsObject programme, JsObject patrons)
    {
        var flags = (JsObject)programme["flags"]!;
        if (flags.Get("guar") is not JsObject guarantees) flags["guar"] = guarantees = new JsObject();
        var tag = (string)country["tag"]!;
        var powers = state.G.Get("gp") as List<object?>;

        foreach (var (group, value) in patrons)
        {
            if (value is not string patronTag || powers?.Contains(patronTag) != true ||
                Helpers.C(state, patronTag) is not { } patron || !Js.Truthy(patron.Get("alive"))) continue;
            var militancy = 0.0;
            foreach (var province in Helpers.ProvsOf(state, tag))
                foreach (var raw in (List<object?>)province["pops"]!)
                {
                    var pop = (JsObject)raw!;
                    var valueAtPop = Js.Num(pop.Get("mil"));
                    if (Js.StrictEquals(pop.Get("c"), group) && valueAtPop > militancy)
                        militancy = valueAtPop;
                }

            var backed = Js.Truthy(guarantees.Get(group));
            var relations = patron.Get("rel") as JsObject;
            if (!backed && militancy >= 7 && Js.Or0(relations?.Get(tag)) < -20)
            {
                guarantees[group] = patronTag;
                Money.Msg(state, "diplomacy", $"{patron["n"]} takes up the cause of the {group} community in {country["n"]}.");
            }
            else if (backed && militancy < 4) guarantees.Remove(group);
        }

        var stats = country.Get("stat") as JsObject;
        if (flags.Get("dip") is JsObject dip)
        {
            if (state.T < Js.Num(dip.Get("until")))
                Deduct(country, Js.Num(dip.Get("rate")) * Math.Max(0, Js.Or0(stats?.Get("inc"))));
            else
            {
                if (country.Get("gwx") is not JsObject bonuses) country["gwx"] = bonuses = new JsObject();
                bonuses["tax"] = Js.Or0(bonuses.Get("tax")) + Js.Or0(flags.Get("taxGain"));
                flags["dip"] = 0.0;
                flags["taxGain"] = 0.0;
            }
        }

        if (flags.Get("loanT") is not (null or JsUndefined) && !Js.Truthy(flags.Get("admin")) &&
            country.Get("dflt") is JsObject debtDefault && Js.Num(debtDefault.Get("t")) >= Js.Num(flags.Get("loanT")))
        {
            flags["admin"] = (double)state.T;
            Money.Msg(state, "diplomacy", $"Creditors take a share of {country["n"]}'s customs: a debt administration is set up.");
        }
        if (Js.Truthy(flags.Get("admin")) && state.T - Js.Num(flags.Get("admin")) < 240)
            Deduct(country, .3 * Math.Max(0, Js.Or0(stats?.Get("tariffs"))));
    }

    private static void Deduct(JsObject country, double charge)
    {
        var treasury = Js.Num(country.Get("tr"));
        country["tr"] = treasury - Math.Min(Math.Max(0, treasury), charge);
    }
}
