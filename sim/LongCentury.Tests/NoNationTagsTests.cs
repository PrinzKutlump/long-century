#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>
/// H3e (B321, ticket #1432): CLAUDE.md rule 1 says the simulation must never test a nation tag.
/// This grep gate fails when a non-comment line in sim/LongCentury.Sim compares a quoted
/// three-letter literal that is a nation key of State.NewGame(7) (==, !=, StrictEquals, case, is).
/// Call arguments ("Alive(s, \"XXX\")"), data tables and pop-type codes ("CAP", "LAB") are not flagged.
/// Province ids such as "BOG" and "GUA" (BuildingsGreatWorks.cs, PanamaEligible) are not nation keys,
/// so they are not flagged and need no allow-list entry. The allow-list is empty on purpose: add an
/// entry only for a flagged line that is a province id or pop-type code, with a reason.
/// </summary>
public sealed class NoNationTagsTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    /// <summary>(File, LineText, Reason): reviewed exceptions. Keep empty unless a reviewed province or pop-type line is flagged.</summary>
    private static readonly (string File, string LineText, string Reason)[] AllowList = Array.Empty<(string, string, string)>();

    private static readonly Regex Literal = new("\"([A-Z]{3})\"", RegexOptions.Compiled);

    private static readonly Regex[] ComparisonForms =
    {
        new("(==|!=)\\s*\"([A-Z]{3})\"", RegexOptions.Compiled),          // x == "XXX"
        new("\"([A-Z]{3})\"\\s*(==|!=)", RegexOptions.Compiled),          // "XXX" == x
        new("(StrictEquals|Equals)\\([^()]*\"([A-Z]{3})\"[^()]*\\)", RegexOptions.Compiled), // Js.StrictEquals(a, "XXX")
        new("\\bcase\\s+\"([A-Z]{3})\"", RegexOptions.Compiled),          // case "XXX":
        new("\\bis\\s+\"([A-Z]{3})\"", RegexOptions.Compiled),            // x is "XXX"
    };

    [Fact]
    public void NoNationTagLiteralSitsInAComparison()
    {
        var nationKeys = new HashSet<string>(State.NewGame(7).Nations.Keys, StringComparer.Ordinal);
        Assert.NotEmpty(nationKeys);
        Assert.Contains("GBR", nationKeys);

        var simRoot = Path.GetFullPath(Path.Combine(Here(), "..", "LongCentury.Sim"));
        var hits = new List<string>();
        foreach (var file in Directory.EnumerateFiles(simRoot, "*.cs", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(simRoot, file).Replace('\\', '/');
            if (rel.StartsWith("obj/", StringComparison.Ordinal) || rel.StartsWith("bin/", StringComparison.Ordinal)) continue;

            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var text = lines[i];
                var trimmed = text.TrimStart();
                if (trimmed.StartsWith("//", StringComparison.Ordinal)) continue; // comments and doc comments

                if (!Literal.IsMatch(text)) continue;
                if (!ComparisonForms.Any(rx => rx.Matches(text).Any(m => nationKeys.Contains(FirstGroupWithTag(m))))) continue;
                if (AllowList.Any(a => a.File == rel && a.LineText == text.Trim())) continue;

                hits.Add($"sim/LongCentury.Sim/{rel}:{i + 1}: {text.Trim()}");
            }
        }

        if (hits.Count > 0)
        {
            var message = new StringBuilder();
            message.AppendLine($"{hits.Count} nation-tag comparison(s) found in sim logic (CLAUDE.md rule 1):");
            foreach (var h in hits) message.AppendLine("  " + h);
            Assert.Fail(message.ToString());
        }
    }

    /// <summary>Returns the tag captured by the match (the last group that holds a three-letter code).</summary>
    private static string FirstGroupWithTag(Match m)
    {
        for (var g = m.Groups.Count - 1; g >= 1; g--)
        {
            if (m.Groups[g].Success && m.Groups[g].Value.Length == 3 && m.Groups[g].Value == m.Groups[g].Value.ToUpperInvariant())
                return m.Groups[g].Value;
        }
        return string.Empty;
    }
}
