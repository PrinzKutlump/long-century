#nullable enable
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;

namespace LongCentury.Sim;

/// <summary>
/// techFx(c,k) (src/state.js and src/ui4.js; GD9h1 #801): the sum of one technology effect over the nation's open technologies.
/// Port first: the JS cache (TECH_FX, a WeakMap keyed by the nation's tech object) is kept, including its staleness: a value
/// computed once is returned again even after the tech object gains a technology.
/// </summary>
public static class Techs
{
    private static readonly ConditionalWeakTable<JsObject, Dictionary<string, double>> Cache = new();
    private static Dictionary<string, JsObject>? _tf;

    public static void Invalidate(JsObject tech) => Cache.Remove(tech);

    /// <summary>TF in src/defs.js: the TECHS table by id (later entries win, as in the JS forEach).</summary>
    private static Dictionary<string, JsObject> Tf()
    {
        // Build in a local and publish only when complete, so another thread never reads a half-filled table.
        var cached = Volatile.Read(ref _tf);
        if (cached != null) return cached;
        var table = new Dictionary<string, JsObject>(System.StringComparer.Ordinal);
        foreach (var t in Tables.List("TECHS")) table[Js.Str(((JsObject)t!).Get("id"))] = (JsObject)t!;
        Volatile.Write(ref _tf, table);
        return table;
    }

    /// <summary>techFx(c,k): sum over the open technologies of t.fx[k] (missing or falsy entries add nothing).</summary>
    public static double TechFx(JsObject c, string k)
    {
        var tech = c.Get("tech");
        if (tech is not JsObject techObj) return Sum(c, k);
        var fx = Cache.GetValue(techObj, _ => new Dictionary<string, double>(System.StringComparer.Ordinal));
        if (fx.TryGetValue(k, out var cached)) return cached;
        var s = Sum(c, k);
        fx[k] = s;
        return s;
    }

    private static double Sum(JsObject c, string k)
    {
        double s = 0;
        if (c.Get("tech") is not JsObject tech) return s;
        var tf = Tf();
        foreach (var (id, _) in tech)
        {
            if (!tf.TryGetValue(id, out var t)) continue;
            var fxObj = t.Get("fx");
            if (fxObj is not JsObject fx) continue;
            var v = fx.Get(k);
            if (Js.Truthy(v)) s += Js.Num(v);
        }
        return s;
    }
}
