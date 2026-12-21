#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class TechPrereqsNavyTests
{
    private static (string Id, string[] Pre)[] NavyRows()
    {
        var type = typeof(State).Assembly.GetType("LongCentury.Sim.TechPrereqs")
            ?? throw new InvalidOperationException("TechPrereqs type not found");
        var field = type.GetField("Navy", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("TechPrereqs.Navy field not found");
        return ((string Id, string[] Pre)[])field.GetValue(null)!;
    }

    private static List<JsObject> Techs() => Tables.List("TECHS").Cast<JsObject>().ToList();

    [Fact]
    public void NavyTableMatchesTheSpecExactly()
    {
        var expected = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["steamer"] = ["clipper", "steam_eng"],
            ["shell"] = ["steamer"],
            ["ironclad"] = ["shell", "steam_eng"],
            ["turret"] = ["ironclad"],
            ["cruiser"] = ["turret", "bessemer"],
            ["torpedo"] = ["cruiser"],
            ["dread"] = ["torpedo", "turret"],
            ["radio"] = ["dread", "telegraph"],
            ["plane"] = ["radio", "combust"],
            ["carrier"] = ["plane"],
        };
        var rows = NavyRows();
        Assert.Equal(expected.Count, rows.Length);
        Assert.Equal(expected.Keys.OrderBy(x => x, StringComparer.Ordinal), rows.Select(r => r.Id).OrderBy(x => x, StringComparer.Ordinal));
        foreach (var (id, pre) in rows)
        {
            Assert.True(expected.ContainsKey(id), "Unexpected navy row: " + id);
            Assert.Equal(expected[id], pre);
        }
    }

    [Fact]
    public void EveryNavyIdIsANavyTechAndEveryParentExistsInAnEarlierOrSameYear()
    {
        var techs = Techs();
        var byId = techs.ToDictionary(t => Js.Str(t.Get("id")), StringComparer.Ordinal);
        var navy = techs.Where(t => Js.Str(t.Get("f")) == "navy").ToList();
        Assert.Equal(11, navy.Count);
        var rows = NavyRows();
        var ids = rows.Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var (id, pre) in rows)
        {
            Assert.True(byId.ContainsKey(id), "Unknown tech id: " + id);
            Assert.Equal("navy", Js.Str(byId[id].Get("f")));
            Assert.DoesNotContain(id, pre);
            foreach (var parent in pre)
            {
                Assert.True(byId.ContainsKey(parent), "Unknown parent tech: " + parent);
                Assert.True(Js.Num(byId[parent].Get("y")) <= Js.Num(byId[id].Get("y")),
                    $"{id} ({Js.Num(byId[id].Get("y"))}) has later parent {parent} ({Js.Num(byId[parent].Get("y"))})");
            }
        }
        var roots = navy.Select(t => Js.Str(t.Get("id"))).Where(id => !ids.Contains(id)).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "clipper" }, roots);
    }
}
