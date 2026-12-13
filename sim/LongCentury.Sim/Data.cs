#nullable enable
using System;
using System.Collections.Generic;
using System.IO;

namespace LongCentury.Sim;

/// <summary>A JS Set: insertion-ordered values (data tables only; the game state has none).</summary>
public sealed class JsSet(List<object?> items)
{
    public List<object?> Items { get; } = items;
    public bool Contains(object? value) => Items.Exists(x => Equals(x, value));
}

/// <summary>A JS Map: insertion-ordered key/value pairs.</summary>
public sealed class JsMap(List<KeyValuePair<object?, object?>> pairs)
{
    public List<KeyValuePair<object?, object?>> Pairs { get; } = pairs;
}

/// <summary>A JS function inside a table: rule code, ported by hand; the source is kept for reference.</summary>
public sealed record JsFunction(string Source);

/// <summary>JS undefined where it must be kept apart from null (inside exported arrays).</summary>
public sealed class JsUndefined
{
    public static readonly JsUndefined Value = new();
    private JsUndefined() { }
}

/// <summary>
/// The JS engine's data tables from data/export (GD6, conventions in data/export/README.md), decoded the way
/// tools/export_data.mjs decodes them: $ref entries become the same C# object, so shared rows stay shared.
/// </summary>
public sealed class Data
{
    public sealed record Table(string Name, string File, string Kind, string? Out);

    public List<Table> Tables { get; } = new();
    public Dictionary<string, object?> Values { get; } = new(StringComparer.Ordinal);

    public object? this[string name] => Values[name];

    /// <summary>Reads data/export/index.json, every table in engine order and constants.json.</summary>
    public static Data Load(string dir) => Load(file => File.ReadAllText(Path.Combine(dir, file)));

    internal static Data LoadEmbedded() => Load(file =>
    {
        using var stream = typeof(Data).Assembly.GetManifestResourceStream($"CampaignData.{file}")
            ?? throw new FileNotFoundException($"Simulation resource {file} was not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    private static Data Load(Func<string, string> read)
    {
        var data = new Data();
        var manifest = (JsObject)Canon.Parse(read("index.json"))!;
        var made = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var item in (List<object?>)manifest["tables"]!)
        {
            var t = (JsObject)item!;
            var table = new Table((string)t["name"]!, (string)t["file"]!, (string)t["kind"]!, t["out"] as string);
            data.Tables.Add(table);
            if (table.Kind == "constant") continue;
            data.Values[table.Name] = Decode(Canon.Parse(read(table.Out!)), table.Name, made);
        }
        var constants = (JsObject)Canon.Parse(read("constants.json"))!;
        foreach (var (name, value) in constants) data.Values[name] = Decode(value, name, made);
        return data;
    }

    /// <summary>The repository's data/export folder, found by walking up from a start folder.</summary>
    public static string FindExportDir(string start)
    {
        for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "data", "export");
            if (File.Exists(Path.Combine(candidate, "index.json"))) return candidate;
        }
        throw new DirectoryNotFoundException("data/export not found above " + start);
    }

    private static object? Decode(object? json, string path, Dictionary<string, object> made)
    {
        if (json is List<object?> list)
        {
            var arr = new List<object?>(list.Count);
            made[path] = arr;
            for (var i = 0; i < list.Count; i++) arr.Add(Decode(list[i], $"{path}/{i}", made));
            return arr;
        }
        if (json is not JsObject o) return json;
        if (o.ContainsKey("$fn")) return new JsFunction((string)o["$fn"]!);
        if (o.ContainsKey("$num")) return (string)o["$num"]! switch
        {
            "Infinity" => double.PositiveInfinity,
            "-Infinity" => double.NegativeInfinity,
            _ => double.NaN,
        };
        if (o.ContainsKey("$undef")) return JsUndefined.Value;
        if (o.ContainsKey("$ref"))
        {
            var target = (string)o["$ref"]!;
            return made.TryGetValue(target, out var shared) ? shared : throw new FormatException($"{path}: $ref {target} not decoded yet");
        }
        if (o.ContainsKey("$set"))
        {
            var set = new JsSet(new List<object?>());
            made[path] = set;
            var items = (List<object?>)o["$set"]!;
            for (var i = 0; i < items.Count; i++) set.Items.Add(Decode(items[i], $"{path}/$set/{i}", made));
            return set;
        }
        if (o.ContainsKey("$map"))
        {
            var map = new JsMap(new List<KeyValuePair<object?, object?>>());
            made[path] = map;
            var pairs = (List<object?>)o["$map"]!;
            for (var i = 0; i < pairs.Count; i++)
            {
                var pair = (List<object?>)pairs[i]!;
                map.Pairs.Add(new(pair[0], Decode(pair[1], $"{path}/$map/{i}", made)));
            }
            return map;
        }
        var obj = new JsObject();
        made[path] = obj;
        foreach (var (key, value) in o) obj[key] = Decode(value, $"{path}/{key}", made);
        return obj;
    }

    /// <summary>
    /// Encodes the tables back to the export form, as tools/export_data.mjs does (shared objects as $ref to the first
    /// place they appear, tables in engine order). Used by the tests to prove the decode loses nothing.
    /// </summary>
    public (Dictionary<string, object?> Files, JsObject Constants) Encode()
    {
        var seen = new Dictionary<object, string>(ReferenceEqualityComparer.Instance);
        var files = new Dictionary<string, object?>(StringComparer.Ordinal);
        var constants = new JsObject();
        foreach (var t in Tables)
        {
            if (t.Kind == "constant") constants[t.Name] = Encode(Values[t.Name], t.Name, seen);
            else files[t.Out!] = Encode(Values[t.Name], t.Name, seen);
        }
        return (files, constants);
    }

    private static object? Encode(object? value, string path, Dictionary<object, string> seen)
    {
        switch (value)
        {
            case JsFunction f: return new JsObject { ["$fn"] = f.Source };
            case double d when !double.IsFinite(d):
                return new JsObject { ["$num"] = double.IsNaN(d) ? "NaN" : d > 0 ? "Infinity" : "-Infinity" };
            case JsUndefined: return new JsObject { ["$undef"] = 1.0 };
            case null or bool or double or string: return value;
        }
        if (seen.TryGetValue(value, out var first)) return new JsObject { ["$ref"] = first };
        seen[value] = path;
        switch (value)
        {
            case JsSet set:
                var items = new List<object?>();
                for (var i = 0; i < set.Items.Count; i++) items.Add(Encode(set.Items[i], $"{path}/$set/{i}", seen));
                return new JsObject { ["$set"] = items };
            case JsMap map:
                var pairs = new List<object?>();
                for (var i = 0; i < map.Pairs.Count; i++)
                    pairs.Add(new List<object?> { map.Pairs[i].Key, Encode(map.Pairs[i].Value, $"{path}/$map/{i}", seen) });
                return new JsObject { ["$map"] = pairs };
            case List<object?> list:
                var arr = new List<object?>(list.Count);
                for (var i = 0; i < list.Count; i++) arr.Add(Encode(list[i], $"{path}/{i}", seen));
                return arr;
            case JsObject o:
                var obj = new JsObject();
                foreach (var (key, item) in o) obj[key] = Encode(item, $"{path}/{key}", seen);
                return obj;
            default: throw new ArgumentException("Not a table value: " + value.GetType().Name);
        }
    }
}
