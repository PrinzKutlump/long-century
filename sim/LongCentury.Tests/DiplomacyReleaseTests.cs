#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class DiplomacyReleaseTests
{
    private static JsObject Province(string id, string owner, double pop, params (string Culture, double Size)[] groups)
    {
        var pops = new List<object?>();
        foreach (var (culture, size) in groups)
            pops.Add(new JsObject { ["t"] = "LAB", ["c"] = culture, ["n"] = size });
        return new JsObject { ["id"] = id, ["o"] = owner, ["pop"] = pop, ["pops"] = pops };
    }

    private static JsObject Country(string tag, string culture, bool alive = true, params string[] accepted)
    {
        var list = new List<object?>();
        foreach (var item in accepted) list.Add(item);
        return new JsObject { ["tag"] = tag, ["alive"] = alive, ["cul"] = culture, ["acc"] = list };
    }

    private static State NewState(IEnumerable<JsObject> countries, params JsObject[] provinces)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        var prov = new JsObject();
        foreach (var province in provinces) prov[Js.Str(province.Get("id"))] = province;
        return new State(new JsObject
        {
            ["t"] = 0.0, ["seed"] = 7.0, ["player"] = null, ["c"] = nations, ["prov"] = prov,
        });
    }

    private static List<object?> DormantRow(string culture) =>
        Tables.List("DORMANT").Cast<List<object?>>().Single(row => Js.Str(row[5]) == culture);

    [Fact]
    public void ReleaseOptionsReturnsNoneForUnknownDeadOrFullyAcceptedStates()
    {
        var empty = NewState(new[] { Country("realm", "english") });
        Assert.Empty(Diplomacy.ReleaseOptions(empty, new object?[] { "missing" }));

        var dead = NewState(new[] { Country("deadland", "english", alive: false) },
            Province("P1", "deadland", 100, ("irish", 90), ("english", 10)));
        Assert.Empty(Diplomacy.ReleaseOptions(dead, new object?[] { "deadland" }));

        var accepted = NewState(new[] { Country("realm", "english", alive: true, "irish", "polish") },
            Province("P1", "realm", 100, ("irish", 90), ("english", 10)));
        Assert.Empty(Diplomacy.ReleaseOptions(accepted, new object?[] { "realm" }));
    }

    [Fact]
    public void ReleaseOptionsFindsCultureAboveFortyPercentAndComputesFields()
    {
        var state = NewState(new[] { Country("realm", "english") },
            Province("P1", "realm", 100, ("irish", 60), ("english", 40)),
            Province("P2", "realm", 100, ("irish", 50), ("english", 50)),
            Province("P3", "realm", 100, ("hungarian", 40), ("english", 60)));
        var options = Diplomacy.ReleaseOptions(state, new object?[] { "realm" });
        var option = Assert.Single(options);
        Assert.Equal(new[] { "from", "cul", "name", "pop", "n", "share" }, option.Keys.ToArray());
        Assert.Equal("realm", Js.Str(option.Get("from")));
        Assert.Equal("irish", Js.Str(option.Get("cul")));
        Assert.Equal("Ireland", Js.Str(option.Get("name")));
        Assert.Equal(200.0, Js.Num(option.Get("pop")), 9);
        Assert.Equal(2.0, Js.Num(option.Get("n")), 9);
        Assert.Equal(200.0 / 300.0, Js.Num(option.Get("share")), 12);
    }

    [Fact]
    public void ReleaseOptionsSkipsDormantNationWhenItIsAlreadyAlive()
    {
        var tag = Js.Str(DormantRow("irish")[0]);
        var state = NewState(new[] { Country("realm", "english"), Country(tag, "irish") },
            Province("P1", "realm", 100, ("irish", 60), ("english", 40)));
        Assert.Empty(Diplomacy.ReleaseOptions(state, new object?[] { "realm" }));

        ((JsObject)state.Nations[tag]!)["alive"] = false;
        var option = Assert.Single(Diplomacy.ReleaseOptions(state, new object?[] { "realm" }));
        Assert.Equal("irish", Js.Str(option.Get("cul")));
        Assert.Equal(tag, Js.Str(DormantRow("irish")[0]));
    }

    [Fact]
    public void ReleaseOptionsSkipsOwnCultureAndAcceptedCultures()
    {
        var own = NewState(new[] { Country("realm", "irish") },
            Province("P1", "realm", 100, ("irish", 80), ("english", 20)));
        Assert.Empty(Diplomacy.ReleaseOptions(own, new object?[] { "realm" }));

        var accepted = NewState(new[] { Country("realm", "english", alive: true, "irish") },
            Province("P1", "realm", 100, ("irish", 80), ("english", 20)));
        Assert.Empty(Diplomacy.ReleaseOptions(accepted, new object?[] { "realm" }));
    }

    [Fact]
    public void ReleaseOptionsReturnsMultipleCulturesInEncounterOrder()
    {
        var state = NewState(new[] { Country("realm", "english") },
            Province("P1", "realm", 100, ("irish", 60), ("english", 40)),
            Province("P2", "realm", 100, ("hungarian", 60), ("english", 40)),
            Province("P3", "realm", 100, ("atlantean", 90), ("english", 10)));
        var options = Diplomacy.ReleaseOptions(state, new object?[] { "realm" });
        Assert.Equal(2, options.Count);
        Assert.Equal("irish", Js.Str(options[0].Get("cul")));
        Assert.Equal("hungarian", Js.Str(options[1].Get("cul")));
        Assert.Equal("Hungary", Js.Str(options[1].Get("name")));
        Assert.Equal(100.0, Js.Num(options[0].Get("pop")), 9);
        Assert.Equal(1.0, Js.Num(options[0].Get("n")), 9);
        Assert.Equal(100.0 / 300.0, Js.Num(options[0].Get("share")), 12);
        Assert.Equal(100.0 / 300.0, Js.Num(options[1].Get("share")), 12);
    }
}
