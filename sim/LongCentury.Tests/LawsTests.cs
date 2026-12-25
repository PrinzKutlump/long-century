#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>
/// L1 (#2224): the LAWS table of data/game against docs/specs/LAWS_DESIGN.md — the 15 laws of sections 4, 6 and 12
/// with their tabs, steps, first years, the interest of every group and the gain and price text. Read-only: nothing
/// in play uses the table yet.
/// </summary>
public sealed class LawsTests
{
    /// <summary>(id, name, tab, steps, first year; 0 where section 6 gives none.)</summary>
    private static readonly (string Id, string Name, string Tab, int Steps, int Year)[] Rows =
    {
        ("relief", "Poor relief", "social", 3, 1836), ("school", "Schools", "social", 4, 1850),
        ("pension", "Pensions", "social", 4, 1880), ("health", "Health care", "social", 4, 1880),
        ("hours", "Working hours", "work", 4, 1860), ("wage", "Minimum wage", "work", 4, 1860),
        ("safety", "Safety at work", "work", 4, 1870), ("child", "Child labour", "work", 3, 1840),
        ("vote", "Franchise", "power", 3, 0), ("system", "Secret ballot", "power", 1, 0),
        ("meet", "Public meetings", "power", 1, 0), ("press", "Press", "power", 2, 0),
        ("unions", "Trade unions", "power", 2, 0), ("parties", "Political parties", "power", 3, 0),
        ("slavery", "Slavery", "power", 2, 0)
    };

    /// <summary>Section 4, "Interest in one step up": land, owners, church, army, town, workers, farmers.</summary>
    private static readonly Dictionary<string, int[]> Interest = new()
    {
        ["relief"] = new[] { -1, -1, 1, 0, -1, 2, 1 },
        ["school"] = new[] { -1, 1, -1, 0, 2, 1, -1 },
        ["pension"] = new[] { -1, -1, 0, 1, 1, 1, 1 },
        ["health"] = new[] { -1, 0, 1, 1, 1, 1, 1 },
        ["hours"] = new[] { 0, -2, 1, 0, 0, 2, 0 },
        ["wage"] = new[] { -1, -2, 1, 0, -1, 2, 0 },
        ["safety"] = new[] { 0, -1, 1, 0, 0, 2, 0 },
        ["child"] = new[] { 0, -1, 2, 0, 1, 0, -1 },
        ["vote"] = new[] { -2, 1, -1, -1, 2, 1, 0 },
        ["system"] = new[] { -2, -1, -1, 0, 1, 2, 2 },
        ["meet"] = new[] { -1, 0, -1, -1, 1, 2, 1 },
        ["press"] = new[] { -1, 1, -2, -1, 2, 1, 0 },
        ["unions"] = new[] { 0, -2, 0, -1, 0, 2, 0 },
        ["parties"] = new[] { -1, 1, -1, -1, 2, 1, 0 },
        ["slavery"] = new[] { -2, 0, 1, 0, 1, 1, 0 }
    };

    /// <summary>Section 4, "Franchise, later steps": the only interestLater row.</summary>
    private static readonly int[] VoteLater = { -2, -1, -1, -1, 1, 2, 1 };

    private static List<JsObject> Table() => Laws.All().Cast<JsObject>().ToList();

    [Fact]
    public void FifteenRowsInTableOrderWithTabsStepsAndYears()
    {
        var laws = Table();
        Assert.Equal(15, laws.Count);
        Assert.Equal(15, laws.Select(l => Js.Str(l["id"])).Distinct().Count());
        for (var i = 0; i < Rows.Length; i++)
        {
            var (id, name, tab, steps, year) = Rows[i];
            var law = laws[i];
            Assert.True(Js.Str(law["id"]) == id, $"row {i} is {Js.Str(law["id"])}, expected {id}");
            Assert.Equal(name, Js.Str(law["n"]));
            Assert.Equal(tab, Js.Str(law["tab"]));
            Assert.Equal(steps, Laws.Steps(law));
            Assert.Equal(year, Laws.FirstYear(law));
        }
    }

    [Fact]
    public void StepsAddToFortyFour()
    {
        Assert.Equal(44, Rows.Sum(r => r.Steps));
        Assert.Equal(44, Table().Sum(Laws.Steps));
    }

    [Fact]
    public void EveryRowHoldsAllSevenInterestNumbersOfSection4()
    {
        foreach (var law in Table())
        {
            var id = Js.Str(law["id"]);
            var values = Assert.IsType<JsObject>(law["interest"]);
            Assert.Equal(Laws.Groups.Length, values.Count);
            for (var g = 0; g < Laws.Groups.Length; g++)
            {
                Assert.True(values.ContainsKey(Laws.Groups[g]), id + ": interest key " + Laws.Groups[g] + " missing");
                Assert.Equal(Interest[id][g], Laws.Interest(law, Laws.Groups[g], 1));
            }
        }
    }

    [Fact]
    public void FranchiseAloneUsesTheLaterRowFromTheSecondStep()
    {
        var vote = Laws.ById("vote")!;
        for (var g = 0; g < Laws.Groups.Length; g++)
        {
            Assert.Equal(Interest["vote"][g], Laws.Interest(vote, Laws.Groups[g], 1));
            Assert.Equal(VoteLater[g], Laws.Interest(vote, Laws.Groups[g], 2));
            Assert.Equal(VoteLater[g], Laws.Interest(vote, Laws.Groups[g], 3));
        }
        foreach (var law in Table().Where(l => Js.Str(l["id"]) != "vote"))
        {
            Assert.False(law.ContainsKey("interestLater"), Js.Str(law["id"]) + " must not have interestLater");
            for (var g = 0; g < Laws.Groups.Length; g++)
                Assert.Equal(Interest[Js.Str(law["id"])][g], Laws.Interest(law, Laws.Groups[g], Laws.Steps(law)));
        }
    }

    [Fact]
    public void GainAndGiveTextIsNotEmptyForEveryRow()
    {
        foreach (var law in Table())
        {
            var id = Js.Str(law["id"]);
            Assert.True(law["gain"] is string gain && gain.Length > 0, id + ": gain text is missing");
            Assert.True(law["give"] is string give && give.Length > 0, id + ": give text is missing");
        }
        var relief = Laws.ById("relief")!;
        Assert.Equal("Workers and farmers 0.3 calmer; hunger kills a third fewer", Js.Str(relief["gain"]));
        Assert.Equal("2.5% of normal income", Js.Str(relief["give"]));
        Assert.Equal("0.2 calmer; at \"Free\" elections are fair", Js.Str(Laws.ById("parties")!["gain"]));
        var slavery = Laws.ById("slavery")!;
        Assert.Equal("Freed people join farms and mills; other powers warm to you by 15", Js.Str(slavery["gain"]));
        Assert.Equal("Pay the planters: 5 years of payments, each year 1% of normal income for every 1% of the people who are " +
                     "slaves. The landowners only lean 1 against. Do not pay: free, but planters' provinces gain 3 anger, plantation " +
                     "output falls 15% for five years, and a nation whose slave provinces could stand alone faces the same secession " +
                     "card as the American Civil War. Abolition no longer cancels that war for nothing.", Js.Str(slavery["give"]));
    }

    [Fact]
    public void ByIdFindsEveryLawAndIsNullForAnUnknownOne()
    {
        foreach (var (id, _, _, steps, _) in Rows)
        {
            var law = Laws.ById(id);
            Assert.NotNull(law);
            Assert.Same(law, Table().Single(l => Js.Str(l["id"]) == id));
            Assert.Equal(steps, Laws.Steps(law!));
        }
        Assert.Null(Laws.ById("nolanewiththisid"));
        Assert.Null(Laws.ById(""));
    }

    [Fact]
    public void PowerLawsHaveNoFirstYearAndReadAsZero()
    {
        Assert.Equal(1836, Laws.FirstYear(Laws.ById("relief")!));
        foreach (var law in Table().Where(l => Js.Str(l["tab"]) == "power"))
        {
            Assert.False(law.ContainsKey("y"), Js.Str(law["id"]) + " must have no first year");
            Assert.Equal(0, Laws.FirstYear(law));
        }
    }
}
