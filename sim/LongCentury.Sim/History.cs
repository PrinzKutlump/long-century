#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// The history dispatch engine from src/history.js (GD14c, split of #747). The per-decision definitions are added by the
/// GD14d-g batches through <see cref="Dispatch"/>, which registers them with the events engine.
/// </summary>
public static class History
{
    /// <summary>historicalAdvice[id](c): the cabinet's preferred option and the reason it goes in the log.</summary>
    public sealed record Advice(int Option, string Reason);

    /// <summary>One option of a dispatch: label, card text and the effect on the nation.</summary>
    public sealed record DispatchOption(string Label, string Text, Action<State, JsObject> Effect);

    public static readonly Dictionary<string, Func<State, JsObject, Advice>> AdviceById =
        new(StringComparer.Ordinal);

    /// <summary>
    /// historyDispatch(id,year,month,tag,title,situation,history,options,eligible,span): add the EVENTS row and the
    /// handler that builds the choice card and runs the default or advised option.
    /// </summary>
    public static void Dispatch(State state, string id, int year, int month, string tag, string title,
        string situation, string history, IReadOnlyList<DispatchOption> options,
        Func<State, JsObject, bool>? eligible = null, int span = 24)
    {
        var date = (year - 1836) * 12 + month - 1;
        bool Eligible(State current, JsObject country) => eligible is null || eligible(current, country);

        JsObject Build(State current)
        {
            var choices = new List<object?>();
            for (var i = 0; i < options.Count; i++)
            {
                var option = options[i];
                choices.Add(new JsObject
                {
                    ["k"] = i.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    ["label"] = option.Label,
                    ["txt"] = option.Text,
                    ["run"] = (Action)(() =>
                    {
                        var country = Helpers.C(current, tag);
                        if (country is not null && Js.Truthy(country.Get("alive")) && Eligible(current, country))
                        {
                            option.Effect(current, country);
                            Money.Msg(current, "politics",
                                Js.Str(country.Get("n")) + " · " + title + ": " + option.Label + ".");
                        }
                        else
                        {
                            Money.Msg(current, "politics",
                                title + ": circumstances have changed and the decision no longer applies.");
                        }
                    }),
                });
            }
            return new JsObject
            {
                ["title"] = title, ["txt"] = situation, ["history"] = history, ["opts"] = choices,
            };
        }

        object? Run(State current)
        {
            var country = Helpers.C(current, tag)!;
            var decision = Build(current);
            var choices = (List<object?>)decision["opts"]!;
            var advice = AdviceById.TryGetValue(id, out var adviceFor) ? adviceFor(current, country) : null;
            var index = advice?.Option ?? (Js.Num(country.Get("tr")) < 0 ? choices.Count - 1 : 0);
            var option = (JsObject)choices[index]!;
            ((Action)option["run"]!)();
            if (advice is not null)
                ((List<object?>)current.G["log"]!).Insert(0, new JsObject
                {
                    ["t"] = current.G["t"],
                    ["txt"] = Js.Str(country.Get("n")) + " · " + Js.Str(option.Get("label")) + ". " + advice.Reason,
                });
            return null;
        }

        Events.Handlers[id] = new Events.EventHandler
        {
            Condition = current => Events.Alive(current, tag) && Helpers.C(current, tag) is { } country &&
                Eligible(current, country),
            Who = _ => new[] { tag },
            Build = Build,
            Run = Run,
        };
        Tables.List("EVENTS").Add(new JsObject
        {
            ["id"] = id, ["y"] = (double)year, ["date"] = (double)date, ["until"] = (double)(date + span),
            ["history"] = history, ["title"] = title,
        });
    }

    /// <summary>publicProgramme(months,prestige,research,militancy): treasury, prestige, research and capital militancy.</summary>
    public static Action<State, JsObject> PublicProgramme(double months, double prestige, double research,
        double militancy) => (state, country) =>
    {
        country["tr"] = Js.Num(country.Get("tr")) - Helpers.Round(Events.IncOf(country) * months);
        country["pres"] = Math.Max(0, Js.Num(country.Get("pres")) + prestige);
        country["rp"] = Js.Num(country.Get("rp")) + research;
        var capital = Helpers.P(state, Js.Str(country.Get("cap")));
        if (capital is not null && Js.StrictEquals(capital.Get("o"), country.Get("tag")))
            foreach (var item in (List<object?>)capital["pops"]!)
            {
                var group = (JsObject)item!;
                group["mil"] = Helpers.Clamp(Js.Num(group.Get("mil")) + militancy, 0, 10);
            }
    };

    /// <summary>historicalRelations(other,change): move both nations' relations by the same amount.</summary>
    public static Action<State, JsObject> HistoricalRelations(string other, double change) => (state, country) =>
    {
        if (!Events.Alive(state, other)) return;
        var mine = (JsObject)country["rel"]!;
        mine[other] = Helpers.Clamp(Js.Or0(mine.Get(other)) + change, -200, 200);
        var tag = Js.Str(country.Get("tag"));
        var theirs = (JsObject)Helpers.C(state, other)!["rel"]!;
        theirs[tag] = Helpers.Clamp(Js.Or0(theirs.Get(tag)) + change, -200, 200);
    };

    /// <summary>financialPanic(id,year,month,title,history,duration,rate,worldwide): the panic and its relief decision.</summary>
    public static void FinancialPanic(State state, string id, int year, int month, string title, string history,
        int duration, double rate, bool worldwide)
    {
        var date = (year - 1836) * 12 + month - 1;
        Tables.List("EVENTS").Add(new JsObject
        {
            ["id"] = id, ["y"] = (double)year, ["date"] = (double)date, ["until"] = (double)(date + 11),
            ["history"] = history, ["title"] = title,
        });
        Events.Handlers[id] = new Events.EventHandler
        {
            Run = current =>
            {
                current.G["creditShock"] = new JsObject
                {
                    ["until"] = (double)current.T + duration, ["rate"] = rate, ["worldwide"] = worldwide,
                };
                Money.Msg(current, "economy",
                    title + ". Private investment slows; central banks cushion the shock.");
                return null;
            },
        };
        Dispatch(state, id + "Relief", year, month, "USA", title + ": Emergency Credit",
            "The government must decide whether to support private lending.", history,
            new[]
            {
                new DispatchOption("Back emergency lending",
                    "Spend one month’s revenue and halve the domestic investment penalty during this panic.",
                    (current, country) =>
                    {
                        PublicProgramme(1, 0, 0, 0)(current, country);
                        country["creditRelief"] = ((JsObject)current.G["creditShock"]!).Get("until");
                    }),
                new DispatchOption("Leave recovery to the banks",
                    "Keep the treasury intact and take the full investment penalty.", PublicProgramme(0, 0, 0, 0)),
            },
            (current, _) => current.G.Get("creditShock") is JsObject shock &&
                Js.Num(shock.Get("until")) > current.T, duration - 1);
    }
}
