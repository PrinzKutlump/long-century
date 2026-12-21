#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>RES2b3 (#1451): the culture prerequisite table matches the spec and TECHS rows.</summary>
public sealed class TechPrereqsCultureTests
{
    private static (string Id, string[] Pre)[] Rows()
    {
        var type = typeof(Techs).Assembly.GetType("LongCentury.Sim.TechPrereqs", throwOnError: true)!;
        var field = type.GetField("Culture", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            ?? throw new InvalidOperationException("missing Culture table");
        var table = (Array)field.GetValue(null)!;
        var rows = new List<(string, string[])>();
        foreach (var item in table)
        {
            var itemType = item!.GetType();
            var id = (string)itemType.GetField("Item1")!.GetValue(item)!;
            var parents = (string[])itemType.GetField("Item2")!.GetValue(item)!;
            rows.Add((id, parents));
        }
        return rows.ToArray();
    }

    private static Dictionary<string, JsObject> TechsById() =>
        Tables.List("TECHS").Cast<JsObject>().ToDictionary(t => Js.Str(t.Get("id")), t => t);

    [Fact]
    public void CultureTableMatchesSpec()
    {
        var expected = new (string Id, string[] Pre)[]
        {
            ("ideal", ["romantic"]),
            ("empiric", ["ideal"]),
            ("vaccin", ["ideal", "empiric"]),
            ("realism", ["empiric"]),
            ("darwin", ["realism"]),
            ("antisep", ["darwin"]),
            ("mass_school", ["antisep", "telegraph"]),
            ("sociology", ["mass_school"]),
            ("germ", ["sociology", "antisep"]),
            ("modernism", ["germ"]),
            ("psych", ["modernism"]),
            ("antibio", ["psych", "germ"]),
        };
        var rows = Rows();
        Assert.Equal(expected.Select(row => row.Id), rows.Select(row => row.Id));
        for (var i = 0; i < expected.Length; i++)
            Assert.Equal(expected[i].Pre, rows[i].Pre);
    }

    [Fact]
    public void CulturePrerequisitesAreValid()
    {
        var techs = TechsById();
        var field = techs.Values.Where(t => Js.Str(t.Get("f")) == "cul").ToList();
        Assert.Equal(13, field.Count);
        var rows = Rows();
        var rowIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (id, parents) in rows)
        {
            Assert.True(rowIds.Add(id), "duplicate row id " + id);
            var own = techs[id];
            Assert.Equal("cul", Js.Str(own.Get("f")));
            Assert.NotEmpty(parents);
            foreach (var parent in parents)
            {
                Assert.True(techs.TryGetValue(parent, out var parentRow), "missing parent " + parent);
                Assert.True(Js.Num(parentRow!.Get("y")) <= Js.Num(own.Get("y")),
                    "parent later than child: " + parent + " -> " + id);
                Assert.NotEqual(id, parent);
            }
        }
        var roots = field.Select(t => Js.Str(t.Get("id"))).Where(id => !rowIds.Contains(id))
            .OrderBy(id => id, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "romantic" }, roots);
    }
}
