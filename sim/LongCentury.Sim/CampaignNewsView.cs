#nullable enable
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>Projects the live campaign records shared by the dispatch inbox and chronicle.</summary>
public static class CampaignNewsView
{
    public static void Populate(State state, JsObject view)
    {
        view["decision"] = state.G.Get("card") is JsObject card ? Decision(card) : null;

        var reports = new List<object?>();
        if (state.G.Get("msgs") is List<object?> messages)
            foreach (var message in messages)
                if (message is JsObject entry)
                    reports.Add(new JsObject
                    {
                        ["month"] = entry.Get("t"),
                        ["category"] = entry.Get("cat"),
                        ["text"] = entry.Get("txt"),
                    });
        view["reports"] = reports;

        var battles = new List<object?>();
        if (state.G.Get("battles") is List<object?> records)
            foreach (var record in records)
                if (record is JsObject battle)
                    battles.Add(new JsObject
                    {
                        ["name"] = battle.Get("n"),
                        ["winner"] = Events.NameOf(state, Js.Str(battle.Get("w"))),
                        ["loser"] = Events.NameOf(state, Js.Str(battle.Get("l"))),
                        ["winner_losses"] = battle.Get("la"),
                        ["loser_losses"] = battle.Get("ld"),
                    });
        view["battles"] = battles;

        var ledger = new List<object?>();
        if (state.G.Get("rank") is List<object?> ranking)
            for (var index = 0; index < ranking.Count; index++)
                if (ranking[index] is string tag && state.Nations.Get(tag) is JsObject nation)
                    ledger.Add(new JsObject
                    {
                        ["tag"] = tag,
                        ["name"] = nation.Get("n"),
                        ["rank"] = (double)(index + 1),
                    });
        view["ledger"] = ledger;
    }

    private static JsObject Decision(JsObject card)
    {
        var options = new List<object?>();
        if (card.Get("opts") is List<object?> choices)
            foreach (var choice in choices)
                if (choice is JsObject option)
                    options.Add(new JsObject
                    {
                        ["k"] = Js.Str(option.Get("k")),
                        ["label"] = Js.Str(option.Get("label")),
                        ["txt"] = option.Get("txt") as string ?? "",
                    });

        return new JsObject
        {
            ["title"] = card.Get("title"),
            ["month"] = card.Get("t"),
            ["txt"] = card.Get("txt") as string ?? "",
            ["history"] = card.Get("history") as string ?? "",
            ["opts"] = options,
        };
    }
}
