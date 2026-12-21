#nullable enable
using System;

namespace LongCentury.Sim;

/// <summary>POL4a (#1488, B377): movement table, aims and shared unrest constants.</summary>
public static class UnrestMovements
{
    // Existing Politics.cs thresholds, pinned here by behaviour in the tests.
    public const double MilitancyFloor = 5.5;
    public const double UprisingFloor = 80;
    public const double UprisingShare = 0.004;

    // Civil war rules (POL4b).
    public const double WarShare = 0.15;
    public const int CooldownMonths = 60;
    public const double StrengthPerUnit = 60;
    public const int MinUnits = 4;
    public const int MaxUnits = 60;
    public const int MaxProvinces = 3;

    /// <summary>One row per ideology in IK, plus the nation row keyed by "N:&lt;culture&gt;".</summary>
    public static readonly (string Key, string Aim, string Reason)[] Rows =
    [
        ("I:REA", "restore", "wants the old order back"),
        ("I:CON", "reform", "works inside the system"),
        ("I:LIB", "reform", "wants reform, not revolution"),
        ("I:SOC", "overthrow", ""),
        ("I:ANL", "overthrow", ""),
        ("I:COM", "overthrow", ""),
        ("I:FAS", "overthrow", ""),
        ("N:<culture>", "secede", "wants its own nation"),
    ];

    /// <summary>Absolute aim of a movement key: reform, restore, overthrow or secede.</summary>
    public static string AimOf(string key)
    {
        if (key.StartsWith("N:", StringComparison.Ordinal)) return "secede";
        return key switch
        {
            "I:REA" => "restore",
            "I:CON" or "I:LIB" => "reform",
            "I:SOC" or "I:ANL" or "I:COM" or "I:FAS" => "overthrow",
            _ => throw new ArgumentException($"Unknown movement key '{key}'.", nameof(key)),
        };
    }

    /// <summary>Display name of a movement key, matching the existing rebel labels.</summary>
    public static string Name(string key)
    {
        if (key.StartsWith("N:", StringComparison.Ordinal))
        {
            var culture = key[2..];
            if (culture.Length == 0) return key;
            return char.ToUpperInvariant(culture[0]) + culture[1..] + " nationalists";
        }
        return key switch
        {
            "I:REA" => "Reactionary rebels",
            "I:CON" => "Legitimist rebels",
            "I:LIB" => "Liberal rebels",
            "I:SOC" => "Socialist rebels",
            "I:ANL" => "Anarchist rebels",
            "I:COM" => "Communist rebels",
            "I:FAS" => "Fascist rebels",
            _ => key,
        };
    }
}
