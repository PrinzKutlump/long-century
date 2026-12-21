#nullable enable
using System;

namespace LongCentury.Sim;

/// <summary>DEM4a (#1470, B359): four tolerance-law levels and the country's level lookup.</summary>
public static class ToleranceLaw
{
    /// <summary>Level ids by level 0 to 3: state, tolerated, equal, secular.</summary>
    public static readonly string[] Names = ["state", "tolerated", "equal", "secular"];

    /// <summary>country.tol when present (clamped to 0..3), otherwise the default for country.gov.</summary>
    public static int Level(JsObject country)
    {
        var tol = country.Get("tol");
        if (tol is not JsUndefined && tol is not null)
            return Math.Clamp((int)Js.Num(tol), 0, 3);
        return Js.Str(country.Get("gov")) switch
        {
            "const" => 1,
            "dem" or "pres" => 2,
            "prol" => 3,
            _ => 0,
        };
    }
}
