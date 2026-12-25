#nullable enable
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>
/// L1 (#2224): the 15 laws of docs/specs/LAWS_DESIGN.md (sections 4, 6 and 12), one row each in the LAWS table of
/// data/game. Read-only: nothing in play uses it yet, so it changes no state and draws no random numbers. ids follow
/// REFORMS where the law already exists; relief and child are new.
/// </summary>
public static class Laws
{
    /// <summary>The seven groups that hold the 100 seats (LAWS_DESIGN §2): the interest keys of every row.</summary>
    public static readonly string[] Groups = { "land", "owners", "church", "army", "town", "workers", "farmers" };

    /// <summary>All 15 rows in table order.</summary>
    public static List<object?> All() => Tables.List("LAWS");

    /// <summary>The row with this id, or null when no such law exists.</summary>
    public static JsObject? ById(string id)
    {
        foreach (var row in All())
            if (row is JsObject law && Js.Str(law["id"]) == id)
                return law;
        return null;
    }

    /// <summary>How many steps the law has (§6).</summary>
    public static int Steps(JsObject law) => (int)Js.Num(law["steps"]);

    /// <summary>The first year the law appears (§6), 0 where the design gives no year.</summary>
    public static int FirstYear(JsObject law) => (int)Js.Or0(law["y"]);

    /// <summary>
    /// A group's interest, -2 to +2, in the step up to <paramref name="step"/> (§4, one-based). From the second step
    /// on, a law with a later row uses it: franchise is the only one (interestLater).
    /// </summary>
    public static double Interest(JsObject law, string group, int step)
    {
        var key = step > 1 && law.ContainsKey("interestLater") ? "interestLater" : "interest";
        return law[key] is JsObject values ? Js.Or0(values[group]) : 0;
    }
}
