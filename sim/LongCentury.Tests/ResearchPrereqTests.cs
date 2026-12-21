#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>RES2c (#1453, B342): prerequisite checks in Research.Ready, Pick and ChainOk.</summary>
public sealed class ResearchPrereqTests
{
    private static JsObject AllTechs() => new();
    private static IEnumerable<JsObject> Rows() => Tables.List("TECHS").Cast<JsObject>();

    private static State MakeState(double t, params string[] owned)
    {
        var tech = AllTechs();
        foreach (var id in owned) tech[id] = 1.0;
        var country = new JsObject
        {
            ["tag"] = "TST", ["n"] = "Testland", ["alive"] = true, ["ai"] = false, ["civ"] = true,
            ["gov"] = "abs", ["reforms"] = new JsObject(), ["stat"] = new JsObject { ["pop"] = 100.0 },
            ["tech"] = tech, ["resQ"] = new List<object?>(), ["res"] = null,
        };
        var core = new JsObject
        {
            ["t"] = t, ["seed"] = 7.0, ["player"] = "TST",
            ["c"] = new JsObject { ["TST"] = country }, ["prov"] = new JsObject(),
            ["nextArmyId"] = 1.0, ["saveSchema"] = 3.0, ["ruleset"] = "classic",
        };
        return State.FromCore(Canon.Write(core));
    }

    [Fact]
    public void JoinedTableHasEveryParentAndNoCycle()
    {
        var ids = Rows().Select(t => Js.Str(t.Get("id"))).ToHashSet(StringComparer.Ordinal);
        Assert.Equal(new[] { "breech", "rail2" }, TechPrereqs.Of("rail_mil"));
        Assert.Empty(TechPrereqs.Of("mil_drill"));
        var edges = ids.ToDictionary(id => id, id => TechPrereqs.Of(id), StringComparer.Ordinal);
        foreach (var (id, parents) in edges)
            foreach (var parent in parents)
            {
                Assert.Contains(parent, ids);
                Assert.NotEqual(id, parent);
            }
        var done = new HashSet<string>(StringComparer.Ordinal);
        var active = new HashSet<string>(StringComparer.Ordinal);
        void Visit(string id)
        {
            if (done.Contains(id)) return;
            Assert.True(active.Add(id), "cycle through " + id);
            foreach (var parent in edges[id]) Visit(parent);
            active.Remove(id);
            done.Add(id);
        }
        foreach (var id in ids) Visit(id);
    }

    [Fact]
    public void ReadyRequiresEachParentOwnedOrQueuedAhead()
    {
        var state = MakeState(1200);
        var country = Helpers.C(state, "TST")!;
        Assert.False(Research.Ready(state, country, "rail1", Array.Empty<string>()));

        var owned = MakeState(1200, "water");
        Assert.True(Research.Ready(owned, Helpers.C(owned, "TST")!, "rail1", Array.Empty<string>()));

        Assert.True(Research.Ready(state, country, "rail1", new[] { "water" }));
        Assert.False(Research.Ready(state, country, "tank", new[] { "trench" }));
    }

    [Fact]
    public void ChainOkAndOrderRefuseAMissingParent()
    {
        var state = MakeState(1200);
        var country = Helpers.C(state, "TST")!;
        Assert.False(Research.ChainOk(state, country, null, new[] { "rail1" }));
        Assert.True(Research.ChainOk(state, country, "water", new[] { "rail1" }));

        var refused = Research.Order(state, country, new JsObject { ["tech"] = "rail1" }, true);
        Assert.Equal(false, refused["ok"]);
        Assert.Null(country["res"]);

        var ready = MakeState(1200, "water");
        var readyCountry = Helpers.C(ready, "TST")!;
        var accepted = Research.Order(ready, readyCountry, new JsObject { ["tech"] = "rail1" }, true);
        Assert.Equal(true, accepted["ok"]);
        Assert.Equal("rail1", readyCountry["res"]);
    }

    [Fact]
    public void PickNeverChoosesALockedTechnology()
    {
        var all = Rows().Select(t => Js.Str(t.Get("id"))).ToList();
        var owned = all.Where(id => id != "ideal" && id != "romantic").ToArray();
        var state = MakeState(1200, owned);
        var country = Helpers.C(state, "TST")!;
        Assert.Equal("romantic", Research.Pick(state, country));

        var parentOwned = MakeState(1200, owned.Append("romantic").ToArray());
        Assert.Equal("ideal", Research.Pick(parentOwned, Helpers.C(parentOwned, "TST")!));
    }

    [Fact]
    public void OwnedChildAtStartIsKeptWithoutItsParent()
    {
        var state = MakeState(1200, "rail1");
        var country = Helpers.C(state, "TST")!;
        Research.Month(state);
        Assert.True(Js.Truthy(((JsObject)country["tech"]!).Get("rail1")));
        Assert.False(Research.Ready(state, country, "rail2", Array.Empty<string>()));
    }
}
