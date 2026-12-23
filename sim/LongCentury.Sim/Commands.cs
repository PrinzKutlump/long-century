#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>Campaign order dispatch from src/turn.js.</summary>
public static partial class Commands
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
            "rail" or "factory" or "building" or "queue" => Build(state, country, command),
            "reform" => Politics.ModernisationOrder(state, country, command.Get("reform") as string),
            "declareWar" => DeclareWarOrder(state, country, command),
            "mobilise" => MobiliseOrder(state, country),
            "demobilise" => DemobiliseOrder(country),
            "law" => LawOrder(state, country, command),
            "decision" => History.TakeDecision(state, country, Js.Str(command.Get("id"))),
            "government" => History.ChooseGovernment(state, country, Js.Str(command.Get("party"))),
            "programme" => Programmes.Order(state, country, command),
            "recruit" => Military.Recruit(state, country, Js.Str(command.Get("unit")), Js.Str(command.Get("province"))),
#if DEBUG
            "cheat" => Cheat(state, actor, country, command),
#endif
            "diplomacy" => DiplomacyOrders.Apply(state, country, command),
            "theatre" => TheatreOrder(state, country, command),
            "works" => WorksOrder(state, country, command),
            "agenda" => AgendaOrder(state, country, command),
            "budget" => BudgetOrder(country, command),
            "importPolicy" => ImportPolicyOrder(country, command),
            "upgrade" => UpgradeOrder(state, country, command),
            _ => Refuse("Unknown campaign order."),
        };

        if (!auto && Js.Truthy(result.Get("ok")))
        {
            CommitActorSerial(state, actor!, serial);
            if (Js.StrictEquals(command.Get("kind"), "queue"))
                ((JsObject)Projects.Items(country, "bq")[^1]!)["orderId"] = serial;
            if (command.Get("kind") is "rail" or "factory" or "building")
            {
                var province = Helpers.P(state, (string)command["province"]!)!;
                ((JsObject)Projects.Items(province, "build")[^1]!)["orderId"] = serial;
            }
        }
        return result;
    }

#if DEBUG
    private static JsObject Cheat(State state, string? actor, JsObject country, JsObject command)
    {
        if (actor != state.Player ||
            (state.G.Get("testBuild") is not true && command.Get("testBuild") is not true))
            return Refuse("The treasury cheat is only available to the player in a test build.");

        country["tr"] = Js.Num(country.Get("tr")) + 100_000_000;
        var uses = Js.Or0(state.G.Get("cheat")) + 1;
        state.G["cheat"] = uses;
        return new() { ["ok"] = true, ["cheat"] = uses, ["treasury"] = country["tr"] };
    }
#endif

    private static JsObject Build(State state, JsObject country, JsObject command)
    {
        var province = command.Get("province") is string id ? Helpers.P(state, id) : null;
        var tag = country.Get("tag");
        if (province is null || !Js.StrictEquals(province.Get("o"), tag) || !Js.StrictEquals(province.Get("ctl"), tag))
            return Refuse("We do not control this province.");

        var kind = (string)command["kind"]!;
        var project = new JsObject();
        JsObject verdict;
        JsObject materials;
        if (kind == "rail")
        {
            verdict = Buildings.RailCan(country, province, command.Get("target") as string);
            if (!Js.Truthy(verdict.Get("ok"))) return verdict;
            project["k"] = "rail";
            materials = Projects.RailCost();
        }
        else if (kind == "factory")
        {
            if (command.Get("good") is not string good || !((JsObject)Tables.Get("RECIPE")).ContainsKey(good))
                return Refuse("Unknown factory type.");
            verdict = Buildings.FactoryCan(country, province, good);
            if (!Js.Truthy(verdict.Get("ok"))) return verdict;
            project["k"] = "fac";
            materials = Projects.BuildCost();
            var premium = Projects.FacPrem(country);
            foreach (var goodKey in materials.Keys)
                materials[goodKey] = Helpers.Round(Js.Num(materials[goodKey]) * premium);
        }
        else
        {
            if (command.Get("building") is not string building || !((JsObject)Tables.Get("BLD")).ContainsKey(building))
                return Refuse("Unknown building.");
            verdict = Buildings.BldCan(state, country, province, building);
            if (!Js.Truthy(verdict.Get("ok"))) return verdict;
            if (kind == "queue") return Buildings.BqAdd(state, country, (string)province["id"]!, building);
            project["k"] = "bld";
            project["b"] = building;
            materials = Buildings.BldCost(province, building);
            project["cost"] = materials;
        }

        var prices = (JsObject)country["bp"]!;
        double bill = 0;
        foreach (var (good, _) in Projects.CostOf(project))
            bill += Math.Min(Js.Num(materials[good]), Projects.MonthlyOrder(project, good)) * Js.Or0(prices.Get(good));
        if (!(Js.Num(country.Get("tr")) >= bill))
            return Refuse($"The treasury cannot pay the first month's materials (£{Js.Str(Helpers.Round(bill))}).");

        if (kind == "building") return Buildings.StartBld(state, country, province, (string)command["building"]!);
        if (kind == "rail") Projects.StartRail(state, province);
        else Projects.StartFactory(state, country, province, (string)command["good"]!, true);
        return new() { ["ok"] = true };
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

    private static readonly string[] Stances = ["attack", "probe", "hold", "dig", "fall", "garr"];

    /// <summary>thSet with the thst/thob/thit/thpr handlers (src/ui6.js 291-298): set a theatre's orders for the issuing nation.</summary>
    private static JsObject TheatreOrder(State state, JsObject country, JsObject command)
    {
        if (command.Get("region") is not string region || Tables.Get("REGION") is not JsObject regions ||
            !regions.ContainsKey(region)) return Refuse("Unknown theatre region.");
        var stance = command.Get("stance") as string;
        if (stance != null && Array.IndexOf(Stances, stance) < 0) return Refuse("Unknown stance.");

        var theatre = Theatre.Get(state, Js.Str(country.Get("tag")), region, make: true)!;
        if (stance != null)
        {
            if (stance == "fall" || Js.StrictEquals(theatre.Get("st"), "fall")) theatre["ob"] = "";
            theatre["st"] = stance;
        }
        if (command.Get("objective") is string objective) theatre["ob"] = objective;
        if (command.Get("intensity") is double intensity && double.IsFinite(intensity)) theatre["it"] = intensity;
        if (command.Get("priority") is double priority && double.IsFinite(priority)) theatre["pr"] = priority;
        theatre["set"] = 1.0;
        return new JsObject { ["ok"] = true };
    }

    /// <summary>startGW (src/build.js 175): begin a great work; GwStart owns the conditions and the text.</summary>
    private static JsObject WorksOrder(State state, JsObject country, JsObject command)
    {
        if (command.Get("id") is not string id ||
            !Tables.List("GW").Any(row => Js.StrictEquals(((JsObject)row!).Get("id"), id)))
            return Refuse("Unknown great work.");
        return Buildings.GwStart(state, country, id);
    }

    /// <summary>beginAgenda (src/campaign.js 45): start the next twelve-month agenda; the priority is optional.</summary>
    private static JsObject AgendaOrder(State state, JsObject country, JsObject command) =>
        new() { ["ok"] = true, ["agenda"] = Campaign.BeginAgenda(state, country, command.Get("priority") as string) };
}
