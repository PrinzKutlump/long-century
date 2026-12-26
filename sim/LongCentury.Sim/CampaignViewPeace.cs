#nullable enable
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>
/// Read-only peace data for the live campaign view (ticket #2183): under the key "peace", every open war the player is
/// in, with the war score, the terms that can be asked, their cost and whether the enemy would accept. Data only; no
/// order is offered here, and nothing that ends a war is called.
/// </summary>
internal static class CampaignViewPeace
{
    internal static void Populate(State state, JsObject view)
    {
        var peace = new List<object?>();
        // Some test states have no wars list at all; the view key is still always a list.
        if (state.G.Get("wars") is List<object?> wars)
        {
            var player = state.G.Get("player");
            foreach (var item in wars)
            {
                if (item is not JsObject war) continue;
                if (war.Get("att") is not List<object?> att || war.Get("def") is not List<object?> def) continue;
                if (war.Get("goal") is not JsObject) continue;
                var side = att.Contains(player) ? 1 : def.Contains(player) ? 2 : 0;
                if (side == 0) continue;
                peace.Add(Entry(state, war, side));
            }
        }
        view["peace"] = peace;
    }

    private static JsObject Entry(State state, JsObject war, int side)
    {
        // war.ws is the attacker's score; the player's is that for side 1 and its negation for side 2.
        var raw = Js.Num(war.Get("ws"));
        var terms = new List<object?>();
        foreach (var term in Diplomacy.PeaceTerms(state, war, side))
        {
            var key = Js.Str(term.Get("key"));
            var verdict = Diplomacy.JudgePeaceDeal(state, war, side, new[] { key });
            terms.Add(new JsObject
            {
                ["key"] = key,
                ["name"] = term.Get("n"),
                ["cost"] = Js.Num(term.Get("cost")),
                ["ok"] = Js.Truthy(verdict.Get("ok")),
                ["why"] = Js.Str(verdict.Get("why")),
            });
        }
        return new JsObject
        {
            ["war"] = war.Get("id"),
            ["side"] = (double)side,
            ["score"] = side == 1 ? raw : -raw,
            ["white"] = Answer(Diplomacy.WhitePeaceRefusal(state, war, side)),
            // Only the attacker can enforce the war goal; a defender gets no such answer.
            ["enforce"] = side == 1 ? Answer(Diplomacy.EnforceRefusal(state, war)) : null,
            ["terms"] = terms,
        };
    }

    /// <summary>A refusal text as the view's { ok, why } answer: ok with an empty why when the enemy would accept.</summary>
    private static JsObject Answer(string? refusal) => new() { ["ok"] = refusal is null, ["why"] = refusal ?? "" };
}
