#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>
/// The month functions ported so far, by their JS name (for example "econMonth"), for the step parity check
/// (tools/parity.py --step, GD9a #773). Each receives the state and the arguments the JS call got. A module ticket adds
/// its function here when its port is ready to be compared.
/// </summary>
public static class Steps
{
    public static readonly Dictionary<string, Action<State, List<object?>>> Ported = new(StringComparer.Ordinal)
    {
        ["execCommand"] = (state, args) => Commands.ExecCommand(state, args[0] as string, args[1] as JsObject,
            args.Count > 2 && args[2] is JsObject options && Js.Truthy(options.Get("auto"))),
        ["eventsMonth"] = (state, _) => Events.EventsMonth(state),
        ["battleTick"] = (state, _) => Military.BattleTick(state),
        ["siegeTick"] = (state, _) => Military.SiegeTick(state),
        ["moveTick"] = (state, _) => Military.MoveArmies(state),
        ["blockadeMonth"] = (state, _) => Military.BlockadeMonth(state),
        ["thGet"] = (state, args) => Theatre.Get(state, Js.Str(args[0]), Js.Str(args[1]), args.Count > 2 && Js.Truthy(args[2])),
        ["navRun"] = (state, args) => Theatre.RunNavalOrders(state, Helpers.C(state, Js.Str(((JsObject)args[0]!).Get("tag"))!)!),
        ["thSync"] = (state, _) => Theatre.Synchronize(state),
        ["thMonth"] = (state, _) => Theatre.Month(state),
        ["armyMonth"] = (state, _) => Military.ArmyMonth(state),
        ["rankPowers"] = (state, _) => Diplomacy.RankPowers(state),
        ["diploMonth"] = (state, _) => Diplomacy.Month(state),
        ["owesMonth"] = (state, _) => Diplomacy.PaymentsMonth(state),
        ["peaceMonth"] = (state, _) => Diplomacy.PeaceMonth(state),
        ["coalMonth"] = (state, _) => Diplomacy.CoalitionMonth(state),
        ["aiGuarantees"] = (state, _) => Diplomacy.AiGuarantees(state),
        ["colonizeMonth"] = (state, _) => Diplomacy.ColonizeMonth(state),
        ["aiWarMonth"] = (state, _) => Diplomacy.AiWarMonth(state),
        ["crisisResolve"] = (state, args) => Diplomacy.ResolveCongress(state, (JsObject)args[0]!, Js.Str(args[1]),
            args.Count > 2 ? (int)Js.Num(args[2]) : 0),
        ["purgeWars"] = (state, _) => Diplomacy.PurgeWars(state),
        ["declareWar"] = (state, args) => Diplomacy.DeclareWar(state, Js.Str(args[0]), Js.Str(args[1]), args.Count > 2 ? args[2] : null),
        ["endWar"] = (state, args) =>
        {
            var war = War.WarOf(state, ((JsObject)args[0]!).Get("id"));
            if (war is not null) Diplomacy.EndWar(state, war, Js.Str(args[1]));
        },
        ["nsTransfer"] = (state, args) => Theatre.TransferFleet(state, Js.Str(args[0]), Js.Str(args[1]), Js.Str(args[2]), Js.Num(args[3]),
            args.Count > 4 && Js.Truthy(args[4])),
        ["theatreOrders"] = (state, args) => Theatre.ExecuteOrders(state, Js.Str(args[0]), Js.Str(args[1])),
        ["thTransfer"] = (state, args) => Theatre.Transfer(state, Js.Str(args[0]), Js.Str(args[1]), Js.Str(args[2]), (JsObject)args[3]!,
            args.Count > 4 && Js.Truthy(args[4]), args.Count > 5 ? args[5] as string : null),
        ["mobMonth"] = (state, args) =>
        {
            var country = (JsObject)args[0]!;
            Military.MobilizationMonth(state, Helpers.C(state, Js.Str(country.Get("tag")))!);
        },
        ["aiMob"] = (state, args) =>
        {
            var country = (JsObject)args[0]!;
            Military.AiMobilize(state, Helpers.C(state, Js.Str(country.Get("tag")))!);
        },
        ["aiRecruit"] = (state, args) =>
        {
            var country = (JsObject)args[0]!;
            Military.AiRecruit(state, Helpers.C(state, Js.Str(country.Get("tag")))!);
        },
        ["recruitTick"] = (state, args) =>
        {
            var country = (JsObject)args[0]!;
            Military.RecruitTick(state, Helpers.C(state, Js.Str(country.Get("tag")))!);
        },
        ["genMonth"] = (state, args) =>
        {
            var country = (JsObject)args[0]!;
            Military.LeaderMonth(state, Helpers.C(state, Js.Str(country.Get("tag")))!);
        },
        ["polMonth"] = (state, _) => Politics.Month(state),
        ["unify"] = (state, args) =>
        {
            var country = (JsObject)args[0]!;
            Politics.Unify(state, Helpers.C(state, Js.Str(country.Get("tag")))!);
        },
        ["movements"] = (state, args) =>
        {
            var country = (JsObject)args[0]!;
            Politics.Movements(state, Helpers.C(state, Js.Str(country.Get("tag")))!);
        },
        ["uprisings"] = (state, args) =>
        {
            var country = (JsObject)args[0]!;
            Politics.Uprisings(state, Helpers.C(state, Js.Str(country.Get("tag")))!);
        },
        ["rebelWin"] = (state, args) =>
        {
            var country = (JsObject)args[0]!;
            Politics.RebelWin(state, Helpers.C(state, Js.Str(country.Get("tag")))!, Js.Str(args[1]));
        },
        ["transferProv"] = (state, args) =>
        {
            var province = (JsObject)args[0]!;
            Politics.TransferProvince(state, Helpers.P(state, Js.Str(province.Get("id")))!, Js.Str(args[1]));
        },
        ["election"] = (state, args) =>
        {
            var country = (JsObject)args[0]!;
            Politics.Election(state, (JsObject)state.Nations[Js.Str(country.Get("tag"))]!);
        },
        ["setRuling"] = (state, args) =>
        {
            var country = (JsObject)args[0]!;
            var tag = Js.Str(country.Get("tag"));
            Politics.SetRuling((JsObject)state.Nations[tag]!, Js.Str(args[1]));
        },
        ["socMonth"] = (state, _) => Society.Month(state),
        ["researchMonth"] = (state, _) => Research.Month(state),
        ["acceptCultures"] = (state, _) => Society.AcceptCultures(state),
        ["emigrate"] = (state, _) => Society.Emigrate(state),
    };
}
