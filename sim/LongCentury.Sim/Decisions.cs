#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// The player's side of the decisions (decState/takeDecision in src/build.js) and of "Choose the government"
/// (setRuling in src/politics.js). Effects are the ones the AI already runs; only the order and the reasons are new.
/// </summary>
public static partial class History
{
    /// <summary>
    /// Decisions with an effect to run. Not offered (no dead buttons): "republic", which has none yet (#2130), and
    /// "tanzimat", which is run as a reform programme.
    /// </summary>
    private static readonly HashSet<string> PortedDecisions = new(StringComparer.Ordinal)
    {
        "const", "slavery", "west", "bank", "annex", "italy", "germany",
        "corn", "serfs", "zoll", "monroe", "destiny", "meiji",
    };

    /// <summary>Rows the old Decisions card listed: not yet taken, open to this nation, with the reason when shut.</summary>
    public static List<object?> DecisionRows(State state, JsObject country)
    {
        var rows = new List<object?>();
        foreach (var decision in Tables.List(DecisionsTable).Cast<JsObject>())
        {
            var status = DecisionStatus(state, country, decision);
            if (status is null or "done") continue;
            var id = Js.Str(decision.Get("id"));
            rows.Add(new JsObject
            {
                ["id"] = id,
                ["name"] = decision.Get("n"),
                ["text"] = decision.Get("d"),
                ["state"] = status,
                ["why"] = status switch
                {
                    "date" => $"From {Js.Str(decision.Get("y"))}.",
                    "cond" => DecisionReason(state, country, id),
                    _ => "",
                },
            });
        }
        return rows;
    }

    public static List<object?> TakenDecisionNames(State state, JsObject country)
    {
        var taken = DecisionsTaken(state, country);
        if (taken is null) return new List<object?>();
        var rows = Tables.List(DecisionsTable).Cast<JsObject>().ToList();
        return taken.Select(id => rows.FirstOrDefault(row => Js.StrictEquals(row.Get("id"), id))?.Get("n"))
            .Where(name => name is not null).ToList();
    }

    public static JsObject TakeDecision(State state, JsObject country, string id)
    {
        var decision = Tables.List(DecisionsTable).Cast<JsObject>()
            .FirstOrDefault(row => Js.StrictEquals(row.Get("id"), id));
        var status = decision is null ? null : DecisionStatus(state, country, decision);
        if (status != "ok")
            return Answer(false, status switch
            {
                "date" => $"Not before {Js.Str(decision!.Get("y"))}.",
                "done" => "Already done.",
                "cond" => DecisionReason(state, country, id),
                _ => "No such decision.",
            });

        var name = Js.Str(decision!.Get("n"));
        if (!Js.Truthy(state.G.Get("decDone"))) state.G["decDone"] = new JsObject();
        if (id == "west")
        {
            if (!ModernWest.Proclaim(state, Js.Str(country.Get("tag")))) return Answer(false, DecisionReason(state, country, id));
            RecordDecision(state, country, id, name);
        }
        else
            TryAiDecision(state, country, decision, id);
        return DecisionsTaken(state, country)?.Contains(id) == true
            ? Answer(true, name + ".")
            : Answer(false, DecisionReason(state, country, id));
    }

    private static JsObject Answer(bool ok, string text) => new() { ["ok"] = ok, [ok ? "txt" : "why"] = text };

    private static string? DecisionStatus(State state, JsObject country, JsObject decision)
    {
        var id = Js.Str(decision.Get("id"));
        if (!PortedDecisions.Contains(id)) return null;
        if (Js.Truthy(decision.Get("tag")) && !Js.StrictEquals(decision.Get("tag"), country.Get("tag"))) return null;
        // A union is offered only to the nation the data names as its proposer: for others it could never open.
        if (id is "italy" or "germany" && !ProposesUnion(country, id)) return null;
        if (Js.Truthy(decision.Get("once")) && DecisionsTaken(state, country)?.Contains(id) == true) return "done";
        if (Js.Truthy(decision.Get("y")) && Helpers.YearOf(state.T) < Js.Num(decision.Get("y"))) return "date";
        return DecisionAllowed(state, country, id) ? "ok" : "cond";
    }

    private static bool DecisionAllowed(State state, JsObject country, string id)
    {
        var reforms = country.Get("reforms") as JsObject;
        return id switch
        {
            "const" => Js.StrictEquals(country.Get("gov"), "abs") && Js.Truthy(country.Get("civ")),
            "slavery" => reforms is not null && Js.Num(reforms.Get("slavery")) < 2 &&
                OwnedPops(state, country).Any(pop => Js.StrictEquals(pop.Get("t"), SlavePop)),
            "west" => ModernWest.Eligible(state, country),
            "bank" => Js.Truthy(country.Get("civ")) && Js.Truthy((country.Get("tech") as JsObject)?.Get("central")),
            "annex" => Events.IsGp(state, Js.Str(country.Get("tag"))) && AnnexTarget(state, country) is not null,
            "italy" or "germany" => CanFormUnion(state, country, id),
            "meiji" => !Js.Truthy(country.Get("civ")) && !(Js.Num(country.Get("hold")) > state.T),
            _ => true,
        };
    }

    private static string DecisionReason(State state, JsObject country, string id) => id switch
    {
        "const" => Js.StrictEquals(country.Get("gov"), "abs") ? "Needs a recognized nation." : "Only absolute monarchies.",
        "slavery" => "No slaves are held in our lands.",
        "west" => Js.Num(country.Get("hold")) > state.T
            ? $"Reforms postponed until {Helpers.DateStr((int)Js.Num(country.Get("hold")))}."
            : "Needs modernisation at 100%, or 80% with 25% literacy.",
        "bank" => Js.Truthy(country.Get("civ")) ? "Needs Central banking." : "Needs a recognized nation.",
        "annex" => "Needs a friendly state of our own culture in our sphere.",
        "italy" => "Needs the 1859 war won (or Lombardy ceded), then three of the Italian heartlands, ours or in our sphere.",
        "germany" => "Needs the 1866 war with Austria won (or Austria yielding), then five of the German heartlands, " +
            "ours or in our sphere.",
        "meiji" => Js.Num(country.Get("hold")) > state.T
            ? $"Reforms postponed until {Helpers.DateStr((int)Js.Num(country.Get("hold")))}."
            : "Japan has already modernized.",
        _ => "",
    };

    /// <summary>The parties the old page let the player pick, and whether this constitution lets them.</summary>
    public static List<object?> GovernmentChoices(State state)
    {
        var year = Helpers.YearOf(state.T);
        var rows = new List<object?>();
        foreach (var (key, value) in (JsObject)Tables.Get("IDEOS"))
            if (value is JsObject ideology && Js.Num(ideology.Get("y")) <= year)
                rows.Add(new JsObject { ["id"] = key, ["name"] = ideology.Get("n") });
        return rows;
    }

    public static JsObject ChooseGovernment(State state, JsObject country, string ideology)
    {
        var government = ((JsObject)Tables.Get("GOVS")).Get(Js.Str(country.Get("gov"))) as JsObject;
        if (Js.Truthy(government?.Get("elect"))) return Answer(false, "Under this constitution, the voters decide.");
        var row = GovernmentChoices(state).Cast<JsObject>().FirstOrDefault(item => Js.StrictEquals(item.Get("id"), ideology));
        if (row is null) return Answer(false, "That party does not exist yet.");
        Politics.SetRuling(country, ideology);
        return Answer(true, $"{Js.Str(row.Get("name"))} now govern.");
    }
}
