#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

public static partial class Events
{
    private static List<object?> WarSide(JsObject war, string side) => (List<object?>)war[side]!;

    /// <summary>pullIn(w,t,side): asks the human, otherwise joins the war at once.</summary>
    public static void PullIn(State state, JsObject war, string tag, int side)
    {
        var attacker = Js.Str(WarSide(war, "att")[0]);
        var defender = Js.Str(WarSide(war, "def")[0]);
        var ally = side == 1 ? attacker : defender;
        var context = new JsObject
        {
            ["a"] = "join", ["w"] = war.Get("id"), ["t"] = tag, ["side"] = (double)side,
        };
        if (AskHuman(state, tag, context, "Called into a war",
            NameOf(state, attacker) + " and " + NameOf(state, defender) + " are at war, and " +
            NameOf(state, ally) + " calls on us.",
            ("Join the war", "We enter the war on " + NameOf(state, ally) + "'s side, as an allied nation would."),
            ("Stay out", "We stay neutral. No war, no gains."))) return;
        Diplomacy.JoinWar(state, war, tag, side);
    }

    /// <summary>toSphere(t,lord).</summary>
    public static void ToSphere(State state, string tag, string lord)
    {
        if (!Alive(state, tag)) return;
        var context = new JsObject { ["a"] = "sphere", ["t"] = tag, ["lord"] = lord };
        if (AskHuman(state, tag, context, "A great neighbour offers its leadership",
            NameOf(state, lord) + " claims leadership over us.",
            ("Accept", "We enter " + NameOf(state, lord) + "'s sphere."),
            ("Refuse", "We stay as we are."))) return;
        var country = Helpers.C(state, tag)!;
        country["sphere"] = lord;
        country["overlord"] = null;
    }

    /// <summary>toAnnex(lord,t,why).</summary>
    public static void ToAnnex(State state, string lord, string tag, string? why)
    {
        if (!Alive(state, tag)) return;
        var title = string.IsNullOrEmpty(why) ? "Union with " + NameOf(state, lord) : why;
        var context = new JsObject { ["a"] = "annex", ["lord"] = lord, ["t"] = tag };
        if (AskHuman(state, tag, context, title, NameOf(state, lord) + " asks us to join it outright.",
            ("Join " + NameOf(state, lord),
                "Our lands and people join " + NameOf(state, lord) + " and our state ends."),
            ("Remain independent", "We keep our state. Nothing changes."))) return;
        AnnexAll(state, lord, tag);
    }

    /// <summary>decRun(ctx,k): applies a yes/no decision card's "yes" branch.</summary>
    public static void DecRun(State state, JsObject context, string key)
    {
        if (Js.Str(context.Get("a")) == "peace")
        {
            Diplomacy.AnswerPeaceOffer(state, context, key == "yes");
            return;
        }
        if (Js.Str(context.Get("a")) == "ally")
        {
            Diplomacy.AnswerAllyPeace(state, context, key == "yes");
            return;
        }
        if (key != "yes") return;
        var tag = Js.Str(context.Get("t"));
        var lord = Js.Str(context.Get("lord"));
        switch (Js.Str(context.Get("a")))
        {
            case "join":
                var wars = state.G["wars"] as List<object?> ?? new List<object?>();
                var war = wars.Cast<JsObject>()
                    .FirstOrDefault(candidate => Js.StrictEquals(candidate.Get("id"), context.Get("w")));
                if (war is not null && Alive(state, tag))
                    Diplomacy.JoinWar(state, war, tag, (int)Js.Num(context.Get("side")));
                break;
            case "sphere":
                if (Alive(state, tag))
                {
                    var country = Helpers.C(state, tag)!;
                    country["sphere"] = context.Get("lord");
                    country["overlord"] = null;
                }
                break;
            case "annex":
                if (Alive(state, tag) && Alive(state, lord)) AnnexAll(state, lord, tag);
                break;
            case "plebiscite":
                PlebisciteDo(state, Js.Str(context.Get("to")), Js.Str(context.Get("id")));
                break;
            case "annexSphere":
                AnnexSphereDo(state, lord, tag);
                break;
            case "westernise":
                Westernise?.Invoke(state, tag);
                break;
            case "companyLahore":
                CompanyLahore?.Invoke(state);
                break;
        }
    }

    /// <summary>plebiscite(to,id): asks the owner, then joins the province on "Hold the vote".</summary>
    public static bool Plebiscite(State state, string to, string id)
    {
        var province = Helpers.P(state, id)!;
        var owner = province.Get("o");
        if (!Js.Truthy(owner) || Js.StrictEquals(owner, to)) return false;
        var context = new JsObject { ["a"] = "plebiscite", ["to"] = to, ["id"] = id };
        var name = Js.Str(province.Get("n"));
        if (AskHuman(state, Js.Str(owner), context, "A plebiscite in " + name,
            "The people of " + name + " are asked whether they wish to join " + NameOf(state, to) + ".",
            ("Hold the vote", "The province joins " + NameOf(state, to) + "."),
            ("Refuse the vote", "We keep the province."))) return true;
        return PlebisciteDo(state, to, id);
    }

    /// <summary>evWar(a,d,goal,joinD,joinA): declare and pull in the listed joiners at 80% each.</summary>
    public static JsObject? EvWar(State state, string attacker, string defender, object? goal,
        string[]? joinDefenders = null, string[]? joinAttackers = null)
    {
        var war = Diplomacy.DeclareWar(state, attacker, defender, goal);
        if (war is null) return null;
        foreach (var tag in joinDefenders ?? Array.Empty<string>())
            if (Alive(state, tag) && !WarSide(war, "att").Any(item => Js.StrictEquals(item, tag)) &&
                Helpers.Rng(state) < .8) PullIn(state, war, tag, 2);
        foreach (var tag in joinAttackers ?? Array.Empty<string>())
            if (Alive(state, tag) && !WarSide(war, "def").Any(item => Js.StrictEquals(item, tag)) &&
                Helpers.Rng(state) < .8) PullIn(state, war, tag, 1);
        return war;
    }

    /// <summary>crimea(): the 1853 war.</summary>
    public static JsObject? Crimea(State state) => EvWar(state, Ids.Rus, Ids.Ott,
        new JsObject { ["k"] = "humble", ["tag"] = Ids.Ott, ["hist"] = 1.0 }, new[] { Ids.Gbr, Ids.Fra });

}
