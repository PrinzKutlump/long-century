#nullable enable
using System;
using System.Collections.Generic;

namespace LongCentury.Sim;

/// <summary>
/// JavaScript value rules the port copies (GODOT_PLAN §7, port first). In the state, a missing key is JS undefined:
/// read it with <see cref="JsObject.Get"/> where undefined and null differ (Num: undefined is NaN, null is 0).
/// </summary>
public static class Js
{
    /// <summary>ToNumber: null 0, undefined NaN, booleans 0/1.</summary>
    public static double Num(object? value) => Helpers.ToNumber(value);

    /// <summary>JS truthiness: false for undefined, null, false, 0, -0, NaN and "".</summary>
    public static bool Truthy(object? value) => value switch
    {
        null or JsUndefined => false,
        bool b => b,
        double d => d != 0 && !double.IsNaN(d),
        string s => s.Length > 0,
        _ => true,
    };

    /// <summary><c>x||0</c> as a number.</summary>
    public static double Or0(object? value) => Truthy(value) ? Num(value) : 0;

    /// <summary>===: same type and value; objects by identity; NaN never equal.</summary>
    public static bool StrictEquals(object? a, object? b) => (a, b) switch
    {
        (null, null) => true,
        (double x, double y) => x == y,
        (string x, string y) => x == y,
        (bool x, bool y) => x == y,
        (JsUndefined, JsUndefined) => true,
        _ => a is not null && ReferenceEquals(a, b) && a is not double,
    };

    /// <summary>String concatenation of a state value (only strings and numbers reach text in the game).</summary>
    public static string Str(object? value) => value switch
    {
        string s => s,
        double d => Canon.Number(d),
        null => "null",
        JsUndefined => "undefined",
        bool b => b ? "true" : "false",
        _ => throw new InvalidOperationException("Str of " + value.GetType().Name),
    };

    /// <summary>Math.max of two numbers: NaN if either is NaN (as .NET Core 3.0+ Math.Max).</summary>
    public static double Max(double a, double b) => Math.Max(a, b);

    /// <summary>Math.pow as V8 computes it (<see cref="JsMath.Pow"/>), the one shared power helper (GODOT_PLAN §8 rule 5).</summary>
    public static double Pow(double x, double y) => JsMath.Pow(x, y);

    /// <summary>Math.min of two numbers: NaN if either is NaN.</summary>
    public static double Min(double a, double b) => Math.Min(a, b);
}

/// <summary>The exported data tables (data/export), loaded once from the repository on first use.</summary>
public static class Tables
{
    private static readonly Lazy<Data> Shared = new(() => Data.Load(Data.FindExportDir(AppContext.BaseDirectory)));

    public static Data Data => Shared.Value;

    public static object Get(string name) => Data[name] ?? throw new KeyNotFoundException(name);

    public static List<object?> List(string name) => (List<object?>)Get(name);
}
