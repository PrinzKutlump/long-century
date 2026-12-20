#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>The helpers at the top of src/state.js, ported exactly (port first: odd behaviour included).</summary>
public static class Helpers
{
    /// <summary>clamp(v,a,b): v&lt;a?a:v&gt;b?b:v. A NaN v passes through, as in JS.</summary>
    public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v;

    /// <summary>sum(a,f): left to right, starting from 0.</summary>
    public static double Sum<T>(IEnumerable<T> items, Func<T, double> f)
    {
        double s = 0;
        foreach (var x in items) s += f(x);
        return s;
    }

    /// <summary>r2(x): Math.round(x*100)/100.</summary>
    public static double R2(double x) => Round(x * 100) / 100;

    /// <summary>
    /// JS Math.round: the nearest integer, halves towards +Infinity. Not Math.Round (banker's rounding) and not
    /// Floor(x + 0.5), which is wrong for 0.49999999999999994.
    /// </summary>
    public static double Round(double x)
    {
        if (!double.IsFinite(x)) return x;
        var r = Math.Floor(x);
        return x - r >= 0.5 ? r + 1 : r;
    }

    /// <summary>
    /// rng(): the xorshift32 generator. The state lives in G.seed (a number), so it is saved with the game and the C#
    /// draws match the JS draws one for one.
    /// </summary>
    public static double Rng(State state)
    {
        var s = ToUint32((double)state.G["seed"]!);
        s ^= s << 13;
        s ^= s >> 17;
        s ^= s << 5;
        state.G["seed"] = (double)s;
        return s / 4294967296.0;
    }

    /// <summary>pick(a): a[Math.floor(rng()*a.length)].</summary>
    public static T Pick<T>(State state, IReadOnlyList<T> items) => items[(int)Math.Floor(Rng(state) * items.Count)];

    /// <summary>P(id): G.prov[id]; null where JS gives undefined.</summary>
    public static JsObject? P(State state, string id) => state.Prov[id] as JsObject;

    /// <summary>C(tag): G.c[tag]; null where JS gives undefined.</summary>
    public static JsObject? C(State state, string tag) => state.Nations[tag] as JsObject;

    public static int YearOf(int t) => 1836 + (int)Math.Floor(t / 12.0);

    /// <summary>monthOf(t): t%12 (JS remainder keeps the sign, as C# does).</summary>
    public static int MonthOf(int t) => t % 12;

    public static readonly string[] Months =
        ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];

    /// <summary>dateStr(t), for example "January 1836". Only for t &gt;= 0, as in the game.</summary>
    public static string DateStr(int t) => Months[MonthOf(t)] + " " + YearOf(t);

    /// <summary>provsOf(tag): the provinces owned by tag, in world order.</summary>
    public static List<JsObject> ProvsOf(State state, string tag)
    {
        if (tag == null) return state.PList.FindAll(p => p["o"] as string == tag);
        if (state.OwnerCache == null || state.OwnerCacheVersion != JsObject.ProvinceOwnerVersion)
        {
            state.OwnerCache = OwnersByTag(state);
            state.OwnerCacheVersion = JsObject.ProvinceOwnerVersion;
        }
        // A copy, so callers may change the list they get back.
        return state.OwnerCache.TryGetValue(tag, out var owned) ? new List<JsObject>(owned) : new List<JsObject>();
    }

    private static Dictionary<string, List<JsObject>> OwnersByTag(State state)
    {
        var byTag = new Dictionary<string, List<JsObject>>();
        foreach (var p in state.PList)
        {
            if (p["o"] is not string owner) continue;
            if (!byTag.TryGetValue(owner, out var list)) byTag[owner] = list = new List<JsObject>();
            list.Add(p);
        }
        return byTag;
    }

    /// <summary>popOf(tag): total population of tag's provinces, summed in world order.</summary>
    public static double PopOf(State state, string tag)
    {
        double s = 0;
        foreach (var p in state.PList) if (p["o"] as string == tag) s += (double)p["pop"]!;
        return s;
    }

    /// <summary>
    /// JS ToNumber for state values: null is 0, undefined (missing) is NaN, true is 1. Strings never reach number maths in
    /// the game; they throw here so a port mistake shows at once.
    /// </summary>
    public static double ToNumber(object? value) => value switch
    {
        double d => d,
        null => 0,
        JsUndefined => double.NaN,
        bool b => b ? 1 : 0,
        _ => throw new InvalidOperationException("ToNumber of " + value.GetType().Name),
    };

    /// <summary>JS ToUint32 (the >&gt;&gt;0 in rng()): modulo 2^32 of the truncated number; NaN and Infinity give 0.</summary>
    public static uint ToUint32(double v)
    {
        if (!double.IsFinite(v)) return 0;
        var m = Math.Truncate(v) % 4294967296.0;
        if (m < 0) m += 4294967296.0;
        return (uint)m;
    }
}
