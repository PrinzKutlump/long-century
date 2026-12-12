#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LongCentury.Sim;

/// <summary>The July Crisis outbreak and intervention decisions.</summary>
public static class GreatWar
{
    private const string OutbreakEvent = "july1914";
    private const string Target = "SER";
    private const string Mediator = "RUS";

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void RegisterEntryChoice() => Events.JulyCard = ChooseEntry;

    internal static void RegisterOutbreakOverride(string initiator)
    {
        var dispatch = Events.Handlers[OutbreakEvent];
        Events.Handlers[OutbreakEvent] = new Events.EventHandler
        {
            Condition = dispatch.Condition,
            Who = dispatch.Who,
            Build = dispatch.Build,
            Run = state =>
            {
                var country = Helpers.C(state, initiator)!;
                var powers = List(state.G, "gp").Select(Js.Str).ToHashSet();
                var involved = state.Nations.Select(entry => entry.Value).OfType<JsObject>().Where(nation =>
                    powers.Contains(Js.Str(nation.Get("tag")))).ToArray();
                if (Js.Or0(Field(country, "rel", Target)) < -25 &&
                    involved.Any(nation => Ties(state, nation, [initiator], [Target]) >= 4) &&
                    involved.Any(nation => Ties(state, nation, [Target], [initiator]) >= 4))
                    StartOutbreak(state, country);
                else
                {
                    History.HistoricalRelations(Target, 20)(state, country);
                    History.HistoricalRelations(Mediator, 20)(state, country);
                    Money.Msg(state, "diplomacy", $"{country.Get("n")} seeks mediation with {Helpers.C(state, Target)!.Get("n")}.");
                }
                return null;
            },
        };
    }

    internal static void StartOutbreak(State state, JsObject country)
    {
        var tag = Js.Str(country.Get("tag"));
        var goal = new JsObject { ["k"] = "humble", ["tag"] = Target, ["hist"] = 1.0, ["managed"] = true };
        var war = Diplomacy.DeclareWar(state, tag, Target, goal);
        if (war is null)
        {
            Money.Msg(state, "diplomacy", "The ultimatum expires without a declaration of war.");
            return;
        }
        war["july"] = new JsObject
        {
            ["wear"] = new JsObject { [tag] = 0.0, [Target] = 0.0 },
            ["answers"] = new JsObject(), ["general"] = false,
        };
        Money.Msg(state, "diplomacy", "The July Crisis becomes a regional war. Treaty partners must decide whether to intervene.");
    }

    internal static void EntryMonth(State state)
    {
        foreach (var war in List(state.G, "wars").OfType<JsObject>())
        {
            var age = state.T - Js.Num(war.Get("start"));
            if (war.Get("july") is not JsObject july || age <= 0 || age > 18) continue;
            var answers = (JsObject)july["answers"]!;
            foreach (var country in state.Nations.Select(entry => entry.Value).OfType<JsObject>())
            {
                var tag = Js.Str(country.Get("tag"));
                if (Js.Truthy(answers.Get(tag)) || Alignment(state, country, war) is not { } alignment) continue;
                if (tag == state.Player && !Js.Truthy(country.Get("ai")))
                    OpenEntry(state, war, alignment.Side);
                else if (alignment.Weight >= 4)
                    Join(state, war, july, country, alignment.Side);
            }
        }
    }

    private static int Ties(State state, JsObject country, IReadOnlyList<object?> side, IReadOnlyList<object?> enemy)
    {
        var tag = Js.Str(country.Get("tag"));
        if (!Js.Truthy(country.Get("alive")) || side.Contains(tag) || enemy.Contains(tag) ||
            List(country, "war").Count != 0) return 0;
        if (enemy.Cast<string>().Any(other => Js.Or0(Field(country, "truce", other)) > state.T) ||
            side.Cast<string>().Any(other => Helpers.C(state, other) is { } partner &&
                Investment.AtWarWith(country, partner))) return 0;

        var weight = 0;
        foreach (var other in side.Cast<string>())
        {
            if (Helpers.C(state, other) is not { } partner || !Js.Truthy(partner.Get("alive"))) continue;
            if (List(country, "ally").Contains(other) || List(partner, "ally").Contains(tag))
                weight = System.Math.Max(weight, 4);
            if (List(country, "guar").Contains(other)) weight = System.Math.Max(weight, 5);
            if (Js.StrictEquals(country.Get("sphere"), other) || Js.StrictEquals(partner.Get("sphere"), tag) ||
                Js.StrictEquals(country.Get("overlord"), other)) weight = System.Math.Max(weight, 3);
        }
        return weight > 0 && enemy.Cast<string>().Any(other => Js.Or0(Field(country, "rel", other)) < -35)
            ? weight + 1 : weight;
    }

    private static (int Side, int Weight)? Alignment(State state, JsObject country, JsObject war)
    {
        var attackers = List(war, "att");
        var defenders = List(war, "def");
        var attack = Ties(state, country, attackers, defenders);
        var defence = Ties(state, country, defenders, attackers);
        return attack == defence ? null : (attack > defence ? 1 : 2, System.Math.Max(attack, defence));
    }

    private static void Join(State state, JsObject war, JsObject july, JsObject country, int side)
    {
        var tag = Js.Str(country.Get("tag"));
        var answers = (JsObject)july["answers"]!;
        if (Alignment(state, country, war)?.Side != side || Js.Truthy(answers.Get(tag))) return;
        Diplomacy.JoinWar(state, war, tag, side);
        answers[tag] = "joined";
        ((JsObject)july["wear"]!)[tag] = 0.0;
        Money.Msg(state, "war", $"{country.Get("n")} enters the July Crisis war alongside {Leader(state, war, side)}.");
    }

    private static void OpenEntry(State state, JsObject war, int side)
    {
        var leader = Leader(state, war, side);
        Events.CardOpen(state, new JsObject
        {
            ["kind"] = "july", ["id"] = "july-entry", ["ctx"] = new JsObject { ["war"] = war.Get("id"), ["side"] = (double)side },
            ["title"] = "The call to intervene",
            ["txt"] = leader + " is asking for support. Your current treaties make intervention possible.",
            ["history"] = "In 1914 several powers entered the war following a series of separate decisions. Some remained neutral.",
            ["def"] = "neutral", ["opts"] = new List<object?>
            {
                new JsObject { ["k"] = "join", ["label"] = "Join " + leader, ["txt"] = "Enter the war on that side." },
                new JsObject { ["k"] = "neutral", ["label"] = "Remain neutral", ["txt"] = "Decline entry in this escalation." },
            },
        });
    }

    private static void ChooseEntry(State state, JsObject card, string key)
    {
        if (state.Player is not { } tag || !Events.Alive(state, tag) || !Js.StrictEquals(card.Get("id"), "july-entry")) return;
        var context = (JsObject)card["ctx"]!;
        var war = List(state.G, "wars").OfType<JsObject>().FirstOrDefault(w =>
            Js.StrictEquals(w.Get("id"), context.Get("war")));
        if (war?.Get("july") is not JsObject july) return;
        if (key == "join") Join(state, war, july, Helpers.C(state, tag)!, (int)Js.Num(context.Get("side")));
        if (key == "neutral") ((JsObject)july["answers"]!)[tag] = "neutral";
    }

    private static string Leader(State state, JsObject war, int side) =>
        Js.Str(Helpers.C(state, Js.Str(List(war, side == 1 ? "att" : "def")[0]))!.Get("n"));

    private static List<object?> List(JsObject row, string field) => row.Get(field) as List<object?> ?? [];
    private static object? Field(JsObject row, string field, string key) => (row.Get(field) as JsObject)?.Get(key);
}
