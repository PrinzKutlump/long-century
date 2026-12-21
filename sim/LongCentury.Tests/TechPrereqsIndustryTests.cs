#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class TechPrereqsIndustryTests
{
    private static (string Id, string[] Pre)[] IndustryRows()
    {
        var type = typeof(State).Assembly.GetType("LongCentury.Sim.TechPrereqs")
            ?? throw new InvalidOperationException("TechPrereqs type not found");
        var field = type.GetField("Industry", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("TechPrereqs.Industry field not found");
        return ((string Id, string[] Pre)[])field.GetValue(null)!;
    }

    private static List<JsObject> Techs() => Tables.List("TECHS").Cast<JsObject>().ToList();

    [Fact]
    public void IndustryTableMatchesTheSpecExactly()
    {
        var expected = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["rail1"] = ["water"],
            ["steam_eng"] = ["rail1"],
            ["canning"] = ["rail1"],
            ["bessemer"] = ["steam_eng"],
            ["rail2"] = ["bessemer"],
            ["mech_farm"] = ["bessemer"],
            ["refine"] = ["rail2", "steam_eng"],
            ["dynamo"] = ["steam_eng"],
            ["rail3"] = ["rail2"],
            ["chem"] = ["mech_farm", "bessemer"],
            ["combust"] = ["chem", "refine"],
            ["electrify"] = ["combust", "dynamo"],
            ["assembly_line"] = ["electrify"],
            ["tractor"] = ["chem", "combust"],
            ["synth"] = ["chem", "electrify"],
        };
        var rows = IndustryRows();
        Assert.Equal(expected.Count, rows.Length);
        Assert.Equal(expected.Keys.OrderBy(x => x, StringComparer.Ordinal), rows.Select(r => r.Id).OrderBy(x => x, StringComparer.Ordinal));
        foreach (var (id, pre) in rows)
        {
            Assert.True(expected.ContainsKey(id), "Unexpected industry row: " + id);
            Assert.Equal(expected[id], pre);
        }
    }

    [Fact]
    public void EveryIndustryIdIsAnIndustryTechAndEveryParentExistsInAnEarlierOrSameYear()
    {
        var techs = Techs();
        var byId = techs.ToDictionary(t => Js.Str(t.Get("id")), StringComparer.Ordinal);
        var industry = techs.Where(t => Js.Str(t.Get("f")) == "ind").ToList();
        Assert.Equal(17, industry.Count);
        var rows = IndustryRows();
        var ids = rows.Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var (id, pre) in rows)
        {
            Assert.True(byId.ContainsKey(id), "Unknown tech id: " + id);
            Assert.Equal("ind", Js.Str(byId[id].Get("f")));
            Assert.DoesNotContain(id, pre);
            foreach (var parent in pre)
            {
                Assert.True(byId.ContainsKey(parent), "Unknown parent tech: " + parent);
                Assert.True(Js.Num(byId[parent].Get("y")) <= Js.Num(byId[id].Get("y")),
                    $"{id} ({Js.Num(byId[id].Get("y"))}) has later parent {parent} ({Js.Num(byId[parent].Get("y"))})");
            }
        }
        var roots = industry.Select(t => Js.Str(t.Get("id"))).Where(id => !ids.Contains(id)).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "mech_spin", "water" }, roots);
    }
}
