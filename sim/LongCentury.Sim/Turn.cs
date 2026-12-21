#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>
/// The monthTick orchestration from src/turn.js. Modernisation runs when
/// its module port registers the matching step. GD17a supplies the actor-aware AI order handler.
/// </summary>
public static class Turn
{
    static Turn()
    {
        Steps.Ported["roundHouseholdState"] = (state, _) => RoundHouseholdState(state);
        Steps.Ported["monthTick"] = (state, _) => Month(state);
        Steps.Ported["decMonth"] = (state, _) => History.AiDecisionsMonth(state);
        Steps.Ported["progMonth"] = (state, _) => ProgrammeMonth.Run(state);
        ModernMonth.Register();
    }

    /// <summary>Makes sure the static constructor has registered this file's steps.</summary>
    public static void Register() { }

    /// <summary>advanceCampaign (src/turn.js): the player's monthly advance around monthTick.</summary>
    public static bool AdvanceCampaign(State state, bool headless = true,
        Func<State, string?, JsObject?, bool, JsObject>? execCommand = null) =>
        AdvanceCampaign(state, () => Month(state, headless, execCommand));

    public static bool AdvanceCampaign(State state, Action monthStep) =>
        AdvanceCampaign(state, state.T, monthStep) is not null;

    public sealed record AdvanceResult(bool ChallengeEnded, bool ReportDone);

    public static AdvanceResult? AdvanceCampaign(State state, int expectedMonth, bool headless = true,
        Func<State, string?, JsObject?, bool, JsObject>? execCommand = null) =>
        AdvanceCampaign(state, expectedMonth, () => Month(state, headless, execCommand));

    /// <summary>Advances the requested month once and returns the campaign follow-up results.</summary>
    public static AdvanceResult? AdvanceCampaign(State state, int expectedMonth, Action monthStep)
    {
        if (state.T != expectedMonth || state.Player is null ||
            Helpers.C(state, state.Player) is not { } country ||
            !Js.Truthy(country.Get("alive")) || Js.Truthy(state.G.Get("card"))) return null;
        if (state.G.Get("agenda") is not JsObject) Campaign.BeginAgenda(state, country);
        if (state.G.Get("cabinetBase") is not JsObject cabinet ||
            !Js.StrictEquals(cabinet.Get("tag"), country.Get("tag")))
            state.G["cabinetBase"] = Campaign.CabinetSnapshot(state, country);
        Campaign.PunjabStandingOrders(state, country);
        monthStep();
        Campaign.AgendaMonth(state, country);
        Campaign.PunjabHistoricalOutcome(state, country);
        return new AdvanceResult(Campaign.PunjabChallengeMonth(state, country), Campaign.CabinetYear(state, country));
    }

    public static void Month(State state, bool headless = true,
        Func<State, string?, JsObject?, bool, JsObject>? execCommand = null)
    {
        var month = state.T;
        if (Js.Truthy(state.G.Get("card")) && (headless || state.Player is null ||
            Js.Truthy(Helpers.C(state, state.Player)?.Get("ai"))))
            Events.CardDefault(state);

        Diplomacy.PurgeWars(state);
        EconCore.Month(state, false);
        Society.Month(state);
        Research.Month(state);

        RunPendingPort("modMonth");
        Politics.Month(state);

        Diplomacy.Month(state);
        ApplyIndiaConcessions(state);
        MilitaryPhase(state, (_, country) => Buildings.AiBld(state, country, command => Order(state, country, command, execCommand)));
        // The only orders emitted by Ai.AiMonth are rail and factory orders in the issuing nation's provinces.
        Ai.AiMonth(state, command =>
        {
            var province = Helpers.P(state, Js.Str(command.Get("province")));
            return Order(state, Helpers.C(state, Js.Str(province?.Get("o"))), command, execCommand);
        });
        Events.EventsMonth(state);
        Buildings.GwMonth(state);
        History.AiDecisionsMonth(state);
        ProgrammeMonth.Run(state);
        if (month % 12 == 6) Society.AcceptCultures(state);
        if (month % 12 == 0) Money.HistYear(state);
        RoundHouseholdState(state);
        state.G["t"] = month + 1.0;

        // The JS phases keep their positions while the missing C# modules are ported independently.
        void RunPendingPort(string name)
        {
            if (Steps.Ported.TryGetValue(name, out var step)) step(state, []);
        }
    }

    /// <summary>One order from a monthly phase: the attached handler (ui.js) or, in a dump or headless replay, the port's own executor.</summary>
    public static JsObject Order(State state, JsObject? country, JsObject command,
        Func<State, string?, JsObject?, bool, JsObject>? execCommand = null) =>
        execCommand?.Invoke(state, country?.Get("tag") as string, command, true) ??
        Commands.ExecCommand(state, country?.Get("tag") as string, command, true);

    public static void ApplyIndiaConcessions(State state)
    {
        foreach (var (_, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (!(Js.Num(country.Get("indiaConcessionUntil")) > state.T) ||
                !Regional.HasIndiaConcession(country)) continue;
            foreach (var province in Regional.GovernedIndia(state, country))
                foreach (var item in (List<object?>)province["pops"]!)
                {
                    var group = (JsObject)item!;
                    group["mil"] = Math.Max(0, Js.Num(group.Get("mil")) - .1);
                }
        }
    }

    // GD12 phase of monthTick. GD16/GD17 provide the building action and its surrounding turn phases.
    public static void MilitaryPhase(State state, Action<State, JsObject> aiBuild)
    {
        var month = Js.Num(state.G.Get("t"));
        if (month % 6 == 0)
        {
            foreach (var (_, value) in state.Nations)
            {
                var country = (JsObject)value!;
                if (!Js.Truthy(country.Get("alive"))) continue;
                var strength = 0.0;
                foreach (var (other, relation) in (JsObject)country["rel"]!)
                {
                    if (Js.Num(relation) < -30 && Helpers.C(state, other) is { } rival && Js.Truthy(rival.Get("alive")))
                        strength = Math.Max(strength, Military.TotalLandStrength(state, other));
                }
                country["rivalStr"] = strength;
            }
        }

        Theatre.Month(state);
        foreach (var (_, value) in state.Nations)
        {
            var country = (JsObject)value!;
            if (!Js.Truthy(country.Get("alive")) || !Js.Truthy(country.Get("ai"))) continue;
            Theatre.RunNavalOrders(state, country);
            Military.AiMobilize(state, country);
            if (month % 2 == 0) Military.AiRecruit(state, country);
            aiBuild(state, country);
        }
        Military.ArmyMonth(state);
    }

    private static readonly string[] HouseholdFields = ["n", "cash", "inc", "lit", "mil", "con", "ld", "ed", "xd", "job"];

    /// <summary>roundHouseholdState (src/turn.js): rounds every pop group's figures to 5 decimals; province pop = sum of n.</summary>
    public static void RoundHouseholdState(State state)
    {
        foreach (var province in state.PList)
        {
            double people = 0;
            var pops = (List<object?>)province["pops"]!;
            foreach (var item in pops)
            {
                var group = (JsObject)item!;
                foreach (var field in HouseholdFields)
                {
                    // JS assigns even a missing field (undefined becomes NaN), so the key is always written.
                    group[field] = HouseholdPrecision(group.TryGetValue(field, out var v) ? v : JsUndefined.Value);
                    if (field == "n") people += Helpers.ToNumber(group["n"]);
                }
                foreach (var field in new[] { "_tax", "_spent" })
                    if (group[field] != null) group[field] = HouseholdPrecision(group[field]);
            }
            if (pops.Count > 0) province["pop"] = people;
        }
    }

    /// <summary>householdPrecision: 5 decimals, except tiny (below 1e-5) and huge (above 1e9) values, which stay as they are.</summary>
    public static object? HouseholdPrecision(object? value)
    {
        var x = Helpers.ToNumber(value);
        if (Math.Abs(x) < .00001 || Math.Abs(x) > 1e9) return value is JsUndefined ? double.NaN : value;
        return Helpers.Round(x * 1e5) / 1e5;
    }
}
