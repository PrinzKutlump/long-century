#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B539: pin the joined technology prerequisite lookup in TechPrereqs.cs.</summary>
public sealed class TechPrereqsTests
{
    [Fact]
    public void OfReturnsEmptyArrayForUnknownAndRootTechnologies()
    {
        var missing = TechPrereqs.Of("unknown");
        Assert.NotNull(missing);
        Assert.Empty(missing);
        Assert.Same(Array.Empty<string>(), missing);
        Assert.Empty(TechPrereqs.Of("mil_drill"));
        Assert.Empty(TechPrereqs.Of("army_mass"));
        Assert.Empty(TechPrereqs.Of("banking"));
        Assert.Empty(TechPrereqs.Of("mercantile"));
        Assert.Empty(TechPrereqs.Of("romantic"));
        Assert.Empty(TechPrereqs.Of("water"));
        Assert.Empty(TechPrereqs.Of("clipper"));
        Assert.Empty(TechPrereqs.Of("PERCUSSION"));
    }

    [Fact]
    public void OfReturnsArmyAndNavyPrerequisitesInListedOrder()
    {
        Assert.Equal(new[] { "mil_drill" }, TechPrereqs.Of("percussion"));
        Assert.Equal(new[] { "percussion" }, TechPrereqs.Of("mil_eng"));
        Assert.Equal(new[] { "breech", "rail2" }, TechPrereqs.Of("rail_mil"));
        Assert.Equal(new[] { "trench", "combust" }, TechPrereqs.Of("tank"));
        Assert.Equal(new[] { "infiltration", "tank" }, TechPrereqs.Of("mech"));
        Assert.Equal(new[] { "clipper", "steam_eng" }, TechPrereqs.Of("steamer"));
        Assert.Equal(new[] { "shell", "steam_eng" }, TechPrereqs.Of("ironclad"));
        Assert.Equal(new[] { "radio", "combust" }, TechPrereqs.Of("plane"));
        Assert.Equal(new[] { "plane" }, TechPrereqs.Of("carrier"));
    }

    [Fact]
    public void OfReturnsCommerceCultureAndIndustryPrerequisitesInListedOrder()
    {
        Assert.Equal(new[] { "banking" }, TechPrereqs.Of("exchange"));
        Assert.Equal(new[] { "joint", "banking" }, TechPrereqs.Of("central"));
        Assert.Equal(new[] { "freight", "telegraph" }, TechPrereqs.Of("stats"));
        Assert.Equal(new[] { "telephone", "assembly_line" }, TechPrereqs.Of("assembly"));
        Assert.Equal(new[] { "ideal", "empiric" }, TechPrereqs.Of("vaccin"));
        Assert.Equal(new[] { "antisep", "telegraph" }, TechPrereqs.Of("mass_school"));
        Assert.Equal(new[] { "psych", "germ" }, TechPrereqs.Of("antibio"));
        Assert.Equal(new[] { "water" }, TechPrereqs.Of("rail1"));
        Assert.Equal(new[] { "rail2", "steam_eng" }, TechPrereqs.Of("refine"));
        Assert.Equal(new[] { "chem", "refine" }, TechPrereqs.Of("combust"));
        Assert.Equal(new[] { "chem", "electrify" }, TechPrereqs.Of("synth"));
        Assert.Equal(new[] { "chem", "combust" }, TechPrereqs.Of("tractor"));
    }

    [Fact]
    public void AllFiveFieldTablesJoinWithExpectedCountsAndNoDuplicateIds()
    {
        Assert.Equal(13, TechPrereqs.Army.Length);
        Assert.Equal(10, TechPrereqs.Navy.Length);
        Assert.Equal(11, TechPrereqs.Commerce.Length);
        Assert.Equal(12, TechPrereqs.Culture.Length);
        Assert.Equal(15, TechPrereqs.Industry.Length);
        var all = TechPrereqs.Army.Concat(TechPrereqs.Navy).Concat(TechPrereqs.Commerce)
            .Concat(TechPrereqs.Culture).Concat(TechPrereqs.Industry).ToList();
        Assert.Equal(61, all.Count);
        Assert.Equal(all.Count, all.Select(row => row.Id).Distinct(StringComparer.Ordinal).Count());
        foreach (var (id, pre) in all)
        {
            Assert.NotEmpty(pre);
            Assert.Same(pre, TechPrereqs.Of(id));
            Assert.All(pre, parent => Assert.False(string.IsNullOrEmpty(parent)));
        }
    }
}
