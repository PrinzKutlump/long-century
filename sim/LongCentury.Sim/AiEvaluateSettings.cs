#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>
/// AI1/AI2b (#1445, B334): the shared difficulty horizon, government weights and effect units for the game-theory
/// evaluator (docs/specs/AI_EVALUATOR_DECISIONS.md). Only the horizon changes with difficulty; no nation gets a
/// special rule or resource.
/// </summary>
public static class AiEvaluateSettings
{
    public const string Short = "short";
    public const string Medium = "medium";
    public const string Long = "long";
    public const string Easy = "easy";
    public const string Normal = "normal";
    public const string Hard = "hard";

    public const int ShortMonths = 3;
    public const int MediumMonths = 12;
    public const int LongMonths = 60;

    /// <summary>One unit of money is one year of the nation's income (stat.inc x 12).</summary>
    public const double MonthsPerYear = 12;
    /// <summary>Welfare, legitimacy, autonomy and prestige are index points divided by 100.</summary>
    public const double IndexPointsPerUnit = 100;

    // Budget-adapter tuning constants (docs/specs/AI_EVALUATOR_DECISIONS.md, Budget section).
    public const double TaxLegitimacyCost = 0.5;
    public const double TaxWelfareCost = 0.3;
    public const double SpendingWelfareGain = 0.4;
    public const double SpendingAutonomyGain = 0.3;
    public const double SpendingPrestigeGain = 0.2;
    public const double TariffWelfareCost = 0.1;

    /// <summary>Effect metric order: money, welfare, legitimacy, autonomy, prestige.</summary>
    public static readonly string[] Metrics = ["money", "welfare", "legitimacy", "autonomy", "prestige"];

    private static readonly Dictionary<string, Dictionary<string, double>> WeightsByGovernment = new(StringComparer.Ordinal)
    {
        ["abs"] = Row(1.0, 0.4, 1.2, 1.0, 0.8),
        ["const"] = Row(1.0, 0.7, 1.0, 0.8, 0.8),
        ["dem"] = Row(1.0, 1.2, 0.9, 0.6, 0.6),
        ["pres"] = Row(1.0, 0.6, 1.0, 0.9, 1.0),
        ["prol"] = Row(0.8, 1.0, 0.8, 1.0, 0.8),
        ["fasc"] = Row(0.8, 0.3, 0.8, 1.0, 1.4),
    };

    private static Dictionary<string, double> Row(double money, double welfare, double legitimacy, double autonomy, double prestige) =>
        new(StringComparer.Ordinal)
        {
            ["money"] = money, ["welfare"] = welfare, ["legitimacy"] = legitimacy,
            ["autonomy"] = autonomy, ["prestige"] = prestige,
        };

    /// <summary>Horizon(state): easy gives short, normal medium, hard long; a missing or unknown value acts as normal.</summary>
    public static string Horizon(State state) => state.G.Get("difficulty") switch
    {
        Easy => Short,
        Hard => Long,
        _ => Medium,
    };

    /// <summary>Months in an effect horizon: short 3, medium 12, long 60.</summary>
    public static int Months(string horizon) => horizon switch
    {
        Short => ShortMonths,
        Long => LongMonths,
        _ => MediumMonths,
    };

    /// <summary>Weights(govId): the five metric weights for a government type from GOVS, identical for every nation.</summary>
    public static IReadOnlyDictionary<string, double> Weights(string govId)
    {
        if (WeightsByGovernment.TryGetValue(govId, out var weights)) return weights;
        throw new ArgumentException($"Unknown government type '{govId}'.", nameof(govId));
    }

    /// <summary>One unit of money: a year of the nation's income, stat.inc x 12.</summary>
    public static double MoneyUnit(JsObject country)
    {
        var stat = country.Get("stat") as JsObject;
        return (stat == null ? 0 : Js.Or0(stat.Get("inc"))) * MonthsPerYear;
    }

    /// <summary>One index unit: index points divided by 100.</summary>
    public static double IndexUnit(double points) => points / IndexPointsPerUnit;
}
