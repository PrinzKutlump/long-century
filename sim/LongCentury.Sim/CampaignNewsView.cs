#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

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

        var player = string.IsNullOrEmpty(state.Player) ? null : state.Nations.Get(state.Player) as JsObject;
        var name = player?.Get("n") as string ?? "";
        view["paper"] = Paper(state, player, name);
        view["story"] = Story(state, name);
    }

    private const string Awaits = "A decision awaits:";

    private sealed record Entry(int Month, string Category, string Text);

    private static IEnumerable<Entry> Records(State state, string key) =>
        state.G.Get(key) is List<object?> list
            ? list.OfType<JsObject>()
                .Select(e => new Entry((int)Js.Or0(e.Get("t")), e.Get("cat") as string ?? "", e.Get("txt") as string ?? ""))
                .Where(e => e.Text.Length > 0 && !e.Text.StartsWith(Awaits, StringComparison.Ordinal))
            : Enumerable.Empty<Entry>();

    private static bool About(string text, string name) =>
        (name.Length > 0 && text.Contains(name, StringComparison.Ordinal)) ||
        text.StartsWith("Your ", StringComparison.Ordinal) || text.StartsWith("Our ", StringComparison.Ordinal) ||
        text.Contains(" our ", StringComparison.Ordinal);

    /// <summary>Your own news leads; then war, then the rest, then learning. Ties keep record order.</summary>
    private static int Weight(Entry e, string name) =>
        (About(e.Text, name) ? 10 : 0) + e.Category switch { "war" => 3, "science" => 1, _ => 2 };

    /// <summary>NEWS2 (#2015): one issue from the month just ended (and anything since), up to three stories.</summary>
    private static JsObject Paper(State state, JsObject? player, string name)
    {
        var month = state.G.Get("t") is double t ? (int)t : 0;
        var stories = new List<object?>();
        foreach (var e in Records(state, "msgs").Where(e => e.Month >= month - 1)
                     .OrderByDescending(e => Weight(e, name)).Take(3))
            stories.Add(new JsObject { ["month"] = (double)e.Month, ["category"] = e.Category, ["text"] = e.Text });

        var enemies = new List<object?>();
        if (state.Player is { Length: > 0 } me && state.G.Get("wars") is List<object?> wars)
            foreach (var war in wars.OfType<JsObject>())
            {
                var other = Js.Str(war.Get("a")) == me ? war.Get("d") : Js.Str(war.Get("d")) == me ? war.Get("a") : null;
                if (other is string tag) enemies.Add(Events.NameOf(state, tag));
            }

        var capital = player?.Get("cap") is string id && id.Length > 0 ? Helpers.P(state, id)?.Get("n") as string : null;
        return new JsObject
        {
            // "Constantinople & Thrace" names the province; the paper takes the city.
            ["masthead"] = capital?.Split(" & ")[0] ?? name,
            ["nation"] = name,
            ["month"] = (double)Math.Max(0, month - 1),
            ["stories"] = stories,
            ["enemies"] = enemies,
            ["market"] = Market(state),
        };
    }

    /// <summary>The good that moved most since last month, else the one furthest from its starting price.</summary>
    private static JsObject? Market(State state)
    {
        if (state.G.Get("price") is not JsObject price || Tables.Get("GOODS") is not JsObject goods) return null;
        var previous = state.G.Get("pricePrev") as JsObject;
        JsObject? Biggest(Func<string, double> from, string since)
        {
            JsObject? best = null;
            var most = 0.0;
            foreach (var key in Tables.List("GK").Cast<string>())
            {
                var was = from(key);
                if (was <= 0 || goods.Get(key) is not JsObject good) continue;
                var change = Math.Round((Js.Or0(price.Get(key)) / was - 1) * 100);
                if (Math.Abs(change) <= most) continue;
                most = Math.Abs(change);
                best = new JsObject { ["good"] = good.Get("n") as string ?? key, ["percent"] = change, ["since"] = since };
            }
            return best;
        }
        return Biggest(key => Js.Or0(previous?.Get(key)), "month")
            ?? Biggest(key => Js.Or0((goods.Get(key) as JsObject)?.Get("p")), "start");
    }

    /// <summary>The player's own decisions and the records that name them, newest first.</summary>
    private static List<object?> Story(State state, string name)
    {
        var rows = new List<(int Month, string Title, string Choice, string Category)>();
        if (state.G.Get("choices") is List<object?> choices)
            foreach (var c in choices.OfType<JsObject>().Reverse())
                rows.Add(((int)Js.Or0(c.Get("t")), c.Get("title") as string ?? "", c.Get("label") as string ?? "", "choice"));
        var seen = new HashSet<(int, string)>();
        // A decision already listed with its choice is not told a second time by its log line.
        var told = rows.Select(r => r.Title + ": " + r.Choice).ToList();
        foreach (var e in Records(state, "msgs").Concat(Records(state, "log"))
                     .Where(e => About(e.Text, name) && !told.Any(t => e.Text.Contains(t, StringComparison.Ordinal))))
            if (seen.Add((e.Month, e.Text)))
                rows.Add((e.Month, e.Text, "", e.Category));
        return rows.OrderByDescending(r => r.Month).Take(100)
            .Select(r => (object?)new JsObject
            {
                ["month"] = (double)r.Month, ["title"] = r.Title, ["choice"] = r.Choice, ["category"] = r.Category,
            }).ToList();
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
