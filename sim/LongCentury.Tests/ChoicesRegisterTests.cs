#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>O21 (#2211): every law, reform, building, great work, decision, invention and budget slider has one line in
/// data/choices.csv (gain, price, mark). A missing or double line, an empty gain or price, a strange mark, or a table effect no rule reads fails here.</summary>
public sealed class ChoicesRegisterTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    /// <summary>May only shrink.</summary>
    private static readonly string[] KnownWeak = { "law:system", "decision:republic", "tech:banking",
        "tech:exchange", "tech:joint", "tech:limited", "tech:assembly", "tech:romantic", "tech:realism", "tech:modernism" };

    private sealed record Row(string Kind, string Id, string Gain, string Price, string Mark);
    private static List<Row> Rows()
    {
        var lines = File.ReadAllLines(Path.GetFullPath(Path.Combine(Here(), "..", "..", "data", "choices.csv")));
        Assert.Equal("kind,id,gain,price,mark", lines[0]);
        return lines.Skip(1).Select(l => l.Trim('"').Split("\",\"")).Select(f => new Row(f[0], f[1], f[2], f[3], f[4])).ToList();
    }
    private static List<string> Items()
    {
        var items = new List<string>();
        foreach (var r in Tables.List("REFORMS").Cast<JsObject>()) items.Add("law:" + (string)r["id"]!);
        foreach (var r in Tables.List("MOD_REFORMS").Cast<JsObject>()) items.Add("modern:" + (string)r["id"]!);
        foreach (var k in ((JsObject)Tables.Get("BLD")).Keys) items.Add("building:" + k);
        foreach (var r in Tables.List("GW").Cast<JsObject>()) items.Add("work:" + (string)r["id"]!);
        foreach (var r in Tables.List("DEC").Cast<JsObject>()) items.Add("decision:" + (string)r["id"]!);
        foreach (var r in Tables.List("TECHS").Cast<JsObject>()) items.Add("tech:" + (string)r["id"]!);
        var budget = File.ReadAllText(Path.GetFullPath(Path.Combine(Here(), "..", "LongCentury.Sim", "CommandsBudget.cs")));
        foreach (Match m in Regex.Matches(budget, @"\[""(\w+)""\] = """)) items.Add("slider:" + m.Groups[1].Value);
        return items;
    }
    private static string SimSource() =>
        string.Join("\n", Directory.EnumerateFiles(Path.GetFullPath(Path.Combine(Here(), "..", "LongCentury.Sim")), "*.cs").Select(File.ReadAllText));

    [Fact]
    public void EveryChoiceHasOneRow()
    {
        var rows = Rows();
        Assert.Equal(174, rows.Count);
        Assert.Empty(Problems(rows, Items()));
    }

    [Fact]
    public void AMissingRowIsReported()
    {
        var first = Rows()[0];
        Assert.Equal(first.Kind + ":" + first.Id + " has no row", Assert.Single(Problems(Rows().Skip(1).ToList(), Items())));
    }

    [Fact]
    public void WeakMarksMatchTheKnownList()
    {
        Assert.Equal(KnownWeak.OrderBy(n => n, StringComparer.Ordinal), Rows().Where(r => r.Mark == "weak")
            .Select(r => r.Kind + ":" + r.Id).OrderBy(n => n, StringComparer.Ordinal));
    }

    [Fact]
    public void EveryPromisedInventionEffectIsRead()
    {
        var techs = Tables.List("TECHS").Cast<JsObject>().ToList();
        Assert.Equal(new[] { "inv", "pres" }, UnreadEffects(techs.SelectMany(t => ((JsObject)t["fx"]!).Keys).Distinct(), SimSource()));
        foreach (var t in techs)
            if (((JsObject)t["fx"]!).ContainsKey("inv") || ((JsObject)t["fx"]!).ContainsKey("pres"))
                Assert.Contains("tech:" + (string)t["id"]!, KnownWeak);
    }

    [Fact]
    public void AMadeUpEffectIsReported()
    {
        Assert.Equal(new[] { "madeup" }, UnreadEffects(new[] { "atk", "madeup" }, SimSource()));
    }

    /// <summary>An item with no row, a row with no item, a double row, an empty gain or price, a strange mark.</summary>
    static List<string> Problems(List<Row> rows, List<string> items)
    {
        var problems = new List<string>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in rows)
        {
            var name = r.Kind + ":" + r.Id;
            if (!names.Add(name)) problems.Add(name + " has two rows");
            if (!items.Contains(name)) problems.Add(name + " has no item");
            if (r.Gain.Length == 0 || r.Price.Length == 0) problems.Add(name + " has an empty gain or price");
            if (r.Mark != "ok" && r.Mark != "weak") problems.Add(name + " has mark " + r.Mark);
        }
        foreach (var item in items) if (!names.Contains(item)) problems.Add(item + " has no row");
        return problems;
    }
    /// <summary>The keys no line of the rules reads. colony, rail, unit and good are read another way.</summary>
    static List<string> UnreadEffects(IEnumerable<string> keys, string source) =>
        keys.Where(k => !source.Split('\n').Any(l => ReadOn(l, k))).ToList();

    /// <summary>A key is read when the line has TechFx( followed on the same line by "key".</summary>
    private static bool TechFxOn(string line, string key)
    {
        var at = line.IndexOf("TechFx(", StringComparison.Ordinal);
        return at >= 0 && line.IndexOf("\"" + key + "\"", at + 7, StringComparison.Ordinal) >= 0;
    }
    private static bool ReadOn(string line, string key) => key switch
    {
        "colony" => line.Contains(".Get(\"colonial\")"), "rail" => line.Contains("fx?.Get(\"rail\")"),
        "unit" => line.Contains(".Get(\"unit\")"), "good" => line.Contains("\"GOOD_TECHS\""), _ => TechFxOn(line, key),
    };
}
