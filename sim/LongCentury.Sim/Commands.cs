#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>Campaign order dispatch from src/turn.js.</summary>
public static class Commands
{
    public static JsObject IssueCampaignCommand(State state, string? actor = null)
    {
        var who = string.IsNullOrEmpty(actor) ? state.Player : actor;
        return new() { ["month"] = (double)state.T, ["serial"] = ActorSerial(state, who) + 1 };
    }

    public static JsObject ExecCommand(State state, string? actor, JsObject? command, bool auto = false)
    {
        var country = string.IsNullOrEmpty(actor) ? null : Helpers.C(state, actor);
        if (country is null || !Js.Truthy(country.Get("alive")) || command is null)
            return Refuse("This order has expired or already been used.");

        var serial = ActorSerial(state, actor) + 1;
        if (!auto && (!Js.StrictEquals(command.Get("month"), (double)state.T) ||
            !Js.StrictEquals(command.Get("serial"), serial)))
            return Refuse("This order has expired or already been used.");

        if (Js.StrictEquals(command.Get("kind"), "subject"))
        {
            var partner = command.Get("target") is string target ? Helpers.C(state, target) : null;
            if (partner is null || command.Get("term") is not string term || term is not ("compact" or "release"))
                return Refuse("Unknown treaty terms.");
            if (!auto) CommitActorSerial(state, actor!, serial);
            return new() { ["ok"] = true, ["txt"] = Diplomacy.ProposeSubjectAgreement(state, country, partner, term) };
        }

        var result = command.Get("kind") switch
        {
            "queueRemove" or "bqdel" => EditQueue(country, command, move: false),
            "queueMove" or "bqmv" => EditQueue(country, command, move: true),
            "repayall" => RepayAllLoans(country),
            "research" => Research.Order(state, country, command, start: true),
            "researchQueue" => Research.Order(state, country, command, start: false),
            _ => Refuse("Unknown campaign order."),
        };

        if (!auto && Js.Truthy(result.Get("ok")))
            CommitActorSerial(state, actor!, serial);
        return result;
    }

    private static double ActorSerial(State state, string? actor)
    {
        if (actor == state.Player) return Js.Or0(state.G.Get("commandSerial"));
        if (actor is not null && state.G.Get("actorSerial") is JsObject serials)
            return Js.Or0(serials.Get(actor));
        return 0;
    }

    private static void CommitActorSerial(State state, string actor, double serial)
    {
        if (actor == state.Player)
        {
            state.G["commandSerial"] = serial;
            return;
        }

        if (state.G.Get("actorSerial") is not JsObject serials)
        {
            serials = new JsObject();
            state.G["actorSerial"] = serials;
        }
        serials[actor] = serial;
    }

    private static JsObject EditQueue(JsObject country, JsObject command, bool move)
    {
        var id = command.Get("id");
        if (country.Get("bq") is not List<object?> queue)
            return Refuse("That project is no longer waiting.");
        var index = queue.FindIndex(entry => entry is JsObject order && Js.StrictEquals(order.Get("id"), id));
        if (index < 0) return Refuse("That project is no longer waiting.");

        if (!move)
        {
            queue.RemoveAt(index);
            return new() { ["ok"] = true, ["txt"] = "Project removed from the queue." };
        }

        if (command.Get("direction") is not double direction || direction is not (-1 or 1))
            return Refuse("The project cannot move farther.");
        var next = index + (int)direction;
        if (next < 0 || next >= queue.Count) return Refuse("The project cannot move farther.");

        (queue[index], queue[next]) = (queue[next], queue[index]);
        return new() { ["ok"] = true, ["txt"] = "Queue order updated." };
    }

    private static JsObject RepayAllLoans(JsObject country)
    {
        var owed = Js.Or0(country.Get("debt"));
        if (owed <= 0) return Refuse("We owe nothing to our creditors.");

        var treasury = Js.Num(country.Get("tr"));
        var paid = Math.Min(owed, Math.Max(0, treasury));
        if (paid <= 0) return Refuse("The treasury is empty, so nothing can be paid toward the debt.");

        var left = owed - paid;
        country["debt"] = left;
        country["tr"] = treasury - paid;
        var suffix = left > 0 ? $"; £{Js.Str(Helpers.Round(left))} remains." : ".";
        return new()
        {
            ["ok"] = true, ["paid"] = paid, ["left"] = left,
            ["txt"] = $"We repaid £{Js.Str(Helpers.Round(paid))} of our debt{suffix}",
        };
    }

    private static JsObject Refuse(string reason) => new() { ["ok"] = false, ["why"] = reason };
}
