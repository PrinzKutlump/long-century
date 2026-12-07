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
