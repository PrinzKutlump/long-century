#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class TechPrereqsArmyTests
{
    private static Dictionary<string, JsObject> TechsById() =>
        Tables.List("TECHS").Cast<JsObject>().ToDictionary(t => Js.Str(t.Get("id")), t => t);

    [Fact]
    public void ArmyIdsAndParentsMatchTheSpec()
    {
        var techs = TechsById();
        var armyIds = techs.Values.Where(t => Js.Str(t.Get("f")) == "army")
            .Select(t => Js.Str(t.Get("id"))).ToHashSet();
        var rows = TechPrereqs.Army;
        Assert.Equal(13, rows.Length);
        Assert.Equal(rows.Length, rows.Select(r => r.Id).Distinct().Count());
        foreach (var (id, parents) in rows)
        {
            Assert.Contains(id, armyIds);
            Assert.NotEmpty(parents);
            Assert.DoesNotContain(id, parents);
            foreach (var parent in parents)
            {
                Assert.True(techs.ContainsKey(parent), $"Missing parent {parent}");
                Assert.True(Js.Num(techs[parent].Get("y")) <= Js.Num(techs[id].Get("y")),
                    $"{id} needs a later parent {parent}");
            }
        }
        var roots = armyIds.Except(rows.Select(r => r.Id)).OrderBy(id => id).ToArray();
        Assert.Equal(new[] { "army_mass", "mil_drill" }, roots);
    }
}
