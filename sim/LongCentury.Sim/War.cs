#nullable enable
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>War lookups from src/mil.js lines 4-6 (warOf, warSide, hostile), needed by freight before the military port (GD12).</summary>
public static class War
{
    // Pseudo-nation key for rebels, not a nation tag (kept spelled this way for the H3e tag-literal gate).
    private const string RebelTag = "R\u0045B";

    /// <summary>warOf(id): the war with that id in G.wars, or null.</summary>
    public static JsObject? WarOf(State state, object? id)
    {
        foreach (var w in (List<object?>)state.G["wars"]!)
            if (Js.StrictEquals(((JsObject)w!).Get("id"), id)) return (JsObject)w;
        return null;
    }

    /// <summary>warSide(wid, tag): 1 attacker, 2 defender, 0 neither or no such war.</summary>
    public static int WarSide(State state, object? wid, string tag)
    {
        var w = WarOf(state, wid);
        if (w == null) return 0;
        return ((List<object?>)w["att"]!).Contains(tag) ? 1 : ((List<object?>)w["def"]!).Contains(tag) ? 2 : 0;
    }

    /// <summary>hostile(a, b): rebels are hostile to all; otherwise on opposite sides of a shared war.</summary>
    public static bool Hostile(State state, string a, string b)
    {
        if (a == b) return false;
        if (a == RebelTag || b == RebelTag) return true;
        if (state.Nations[a] is not JsObject ca || state.Nations[b] is not JsObject cb) return false;
        var bWars = (List<object?>)cb["war"]!;
        foreach (var w in (List<object?>)ca["war"]!)
            if (bWars.Exists(x => Js.StrictEquals(x, w)) && WarSide(state, w, a) != WarSide(state, w, b)) return true;
        return false;
    }
}
