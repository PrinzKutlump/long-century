#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>
/// GD17d-1 (#1225, B241): the modernisation reform table and the helper values of src/modern.js (lines 3-21). The table comes
/// from data/export (MOD_REFORMS, MOD_BY, MOD_INCL, MOD_START). MOD_GAP is a constant, not an exported table. Port first: the
/// monthly reform phase (modMonth) is ported by GD17d-2 to GD17d-4. rpOf (src/society.js) is not in this ticket.
/// </summary>
public static class ModernTables
{
    private static readonly Dictionary<string, string> NationTagsByName =
        ((List<object?>)((JsObject)Tables.Get("WORLD"))["nats"]!).Cast<JsObject>()
            .ToDictionary(row => Js.Str(row.Get("n")), row => Js.Str(row.Get("tag")), StringComparer.Ordinal);
    private static string NationTag(string name) => NationTagsByName[name];

    /// <summary>MOD_GAP (src/modern.js:14): months between two reforms in one nation.</summary>
    public const int Gap = 6;

    /// <summary>MOD_WEST_LIT and MOD_WEST_ALT (src/modern.js:14): literacy and modernisation needed to westernise at 80%.</summary>
    public const double WestLiteracy = .25, WestAltitude = 80;

    /// <summary>modInclOf fallback for a nation not in MOD_INCL (src/modern.js:18).</summary>
    public const double DefaultInclination = .02;

    /// <summary>The reforms in table order (MOD_REFORMS, src/modern.js:3).</summary>
    public static List<object?> Reforms() => Tables.List("MOD_REFORMS");

    /// <summary>The reform with this id (MOD_BY, src/modern.js:13).</summary>
    public static JsObject Reform(string id) => (JsObject)((JsObject)Tables.Get("MOD_BY"))[id]!;

    /// <summary>researchStatus (src/modern.js:22).</summary>
    public static double ResearchStatus(JsObject country) =>
        Js.Truthy(country.Get("civ")) ? 1 : .5 + .5 * Js.Or0(country.Get("modern")) / 100;

    /// <summary>costStatus (src/modern.js:22).</summary>
    public static double CostStatus(JsObject country) =>
        Js.Truthy(country.Get("civ")) ? 1 : 1.3 - .3 * Js.Or0(country.Get("modern")) / 100;

    /// <summary>modInclOf (src/modern.js:18): the monthly chance an AI nation takes its best reform. Japan follows the 1853 and 1860 steps.</summary>
    public static double InclinationOf(JsObject country, int t)
    {
        var tag = Js.Str(country.Get("tag"));
        var year = Helpers.YearOf(t);
        if (tag == NationTag("Japan") && year >= 1853) return year >= 1860 ? .05 : .01;
        return Tables.Get("MOD_INCL") is JsObject table && table.Get(tag) is not (null or JsUndefined) and var value ? Js.Num(value) : DefaultInclination;
    }

    /// <summary>
    /// modRoll (src/modern.js:20): a deterministic roll in [0, 1) from the seed, the month and the nation tag, so the shared RNG
    /// stream is untouched. The integer steps follow Math.imul and the JS ToInt32 conversions exactly.
    /// </summary>
    public static double Roll(int seed, int t, string tag)
    {
        var h = seed ^ unchecked((int)((long)t * 2654435761L));
        foreach (var ch in tag) h = unchecked((h ^ ch) * 16777619);
        h ^= (int)((uint)h >> 15);
        h = unchecked(h * (int)2246822519u);
        h ^= (int)((uint)h >> 13);
        return (uint)h / 4294967296.0;
    }
}
