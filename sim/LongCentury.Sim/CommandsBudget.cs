#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

public static partial class Commands
{
    private static readonly Dictionary<string, string> BudgetLabels = new()
    {
        ["tax0"] = "The poor",
        ["tax1"] = "The middle classes",
        ["tax2"] = "The rich",
        ["edu"] = "Education",
        ["adm"] = "Administration",
        ["soc"] = "Social spending",
        ["mil"] = "Military",
        ["tariff"] = "Tariffs",
        ["works"] = "Public works",
    };

    /// <summary>Tariffs stop at 60%, and at the trade policy's own maximum (Politics.SetRuling clamps to it too).</summary>
    private const double TariffCeiling = 0.6;

    private static double TariffCap(JsObject country)
    {
        var policy = Tables.Get("TRADE") is JsObject table && table.Get(Js.Str(country.Get("trade"))) is JsObject row
            ? Js.Num(row.Get("max"))
            : TariffCeiling;
        return Math.Min(TariffCeiling, policy);
    }

    /// <summary>PLAY4a (#2078): set one tax rate or spending line to a whole percent, 0 to 100 (public works 0 to 30).</summary>
    private static JsObject BudgetOrder(JsObject country, JsObject command)
    {
        if (command.Get("item") is not string item || !BudgetLabels.TryGetValue(item, out var label) ||
            command.Get("value") is not double value || !double.IsFinite(value) ||
            value != Math.Floor(value) || value < 0 || value > 100)
            return Refuse("Choose a rate from 0 to 100 percent.");

        var rate = value / 100.0;
        if (item == "works")
        {
            if (value > 30) return Refuse("Public works can be set from 0 to 30%.");
            country["works"] = rate;
            return new() { ["ok"] = true, ["txt"] = $"{label} set to {Js.Str(value)}%." };
        }
        if (item == "tariff")
        {
            if (rate > TariffCap(country) + 1e-9)
                return Refuse($"Tariffs can be set from 0 to {Js.Str(Math.Floor(TariffCap(country) * 100))}% under this trade policy.");
            country["tariff"] = rate;
            return new() { ["ok"] = true, ["txt"] = $"{label} set to {Js.Str(value)}%." };
        }
        if (item.StartsWith("tax", StringComparison.Ordinal))
        {
            if (country.Get("tax") is not List<object?> tax)
                return Refuse("Choose a rate from 0 to 100 percent.");
            tax[item[3] - '0'] = rate;
        }
        else
        {
            if (country.Get("sp") is not JsObject spending)
                return Refuse("Choose a rate from 0 to 100 percent.");
            spending[item] = rate;
        }
        return new() { ["ok"] = true, ["txt"] = $"{label} set to {Js.Str(value)}%." };
    }
}
