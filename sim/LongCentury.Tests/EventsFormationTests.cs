#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-EventsFormation (B560): pins Events.Formation.cs (famine, unification, FormNation).</summary>
[Collection("Static event tables")]
public sealed class EventsFormationTests
{
    private static State MakeState(double t)
    {
        return new State(new JsObject
        {
            ["t"] = t, ["seed"] = 7.0, ["player"] = null, ["price"] = new JsObject(),
            ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
            ["armies"] = new List<object?>(), ["wars"] = new List<object?>(),
            ["ev"] = new JsObject(), ["gp"] = new List<object?>(), ["c"] = new JsObject(), ["prov"] = new JsObject(),
            ["unif"] = new JsObject(),
        });
    }

    private static void Call(string name, State state) =>
        typeof(Events).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, new object?[] { state });

    private static JsObject Country(string tag, string? culture = null) => new()
    {
        ["tag"] = tag, ["n"] = tag, ["adj"] = "Test", ["col"] = "#fff", ["alive"] = true,
        ["formed"] = null, ["cul"] = culture ?? "test", ["acc"] = new List<object?>(),
        ["pres"] = 10.0, ["sphere"] = null, ["rel"] = new JsObject(), ["stat"] = new JsObject(),
        ["tech"] = new JsObject(), ["reforms"] = new JsObject(), ["war"] = new List<object?>(),
        ["truce"] = new JsObject(), ["ally"] = new List<object?>(), ["tr"] = 100.0,
    };

    private static JsObject Pop(string kind, string culture, double n, double ld, double lit = .5) => new()
    {
        ["t"] = kind, ["c"] = culture, ["n"] = n, ["ld"] = ld, ["lit"] = lit, ["mil"] = 1.0,
        ["con"] = 2.0, ["cash"] = 0.0, ["inc"] = 0.0, ["ed"] = .5, ["xd"] = .1, ["job"] = 1.0,
        ["id"] = new JsObject(),
    };

    private static void AddProvince(State state, string id, string? owner, params JsObject[] pops)
    {
        state.Prov[id] = new JsObject
        {
            ["id"] = id, ["n"] = id, ["o"] = owner, ["ctl"] = owner, ["core"] = new List<object?>(),
            ["build"] = new List<object?>(), ["pop"] = 0.0, ["f"] = "", ["pops"] = pops.Cast<object?>().ToList(),
        };
        state.RebuildPList();
    }

    private static string ProvinceId(string name)
    {
        foreach (var row in ((List<object?>)((JsObject)Tables.Get("WORLD"))["provs"]!).Cast<JsObject>())
            if (Js.StrictEquals(row.Get("n"), name)) return Js.Str(row.Get("id"));
        throw new InvalidOperationException("No province " + name);
    }

    private static string Ptype(string label)
    {
        foreach (var (key, value) in (JsObject)Tables.Get("PTYPES"))
            if (value is JsObject row && Js.StrictEquals(row.Get("n"), label)) return key;
        throw new InvalidOperationException("No pop type " + label);
    }

    private static List<object?> DormantRow(string name) =>
        Tables.List("DORMANT").Cast<List<object?>>().First(row => Js.StrictEquals(row[1], name));

    private static List<string> Need(string target) =>
        ((List<object?>)UnifyRule(target)["need"]!).Select(id => Js.Str(id)).ToList();

    private static JsObject UnifyRule(string target) => (JsObject)((JsObject)Tables.Get("UNIFY"))[target]!;

    private static double Num(JsObject country, string key) => Js.Num(country.Get(key));

    private static string MsgText(State state, int index) =>
        Js.Str(((JsObject)((List<object?>)state.G["msgs"]!)[index]!).Get("txt"));

    [Fact]
    public void FamineClampsLivingConditionsOnlyForFarmersAndLabourers()
    {
        var state = MakeState(4);
        var usa = NationTags.Of("United States");
        var ire = ProvinceId("Ireland");
        var nyc = ProvinceId("New York & Pennsylvania");
        AddProvince(state, ire, "owner", Pop(Ptype("Farmers"), "test", 100, .8),
            Pop(Ptype("Labourers"), "test", 200, .6), Pop(Ptype("Craftsmen"), "test", 300, .9));
        AddProvince(state, nyc, usa);
        Helpers.P(state, ire)!["bx"] = new JsObject { ["silo"] = 2.0 };
        state.G["famine"] = new JsObject { ["p"] = ire, ["until"] = 10.0 };

        Call("FamineMonth", state);

        var pops = ((List<object?>)Helpers.P(state, ire)!["pops"]!).Cast<JsObject>().ToList();
        Assert.Equal(.55, Js.Num(pops[0].Get("ld")), 10);
        Assert.Equal(.55, Js.Num(pops[1].Get("ld")), 10);
        Assert.Equal(.9, Js.Num(pops[2].Get("ld")), 10);
        Assert.Equal(100.0, Js.Num(pops[0].Get("n")));
        Assert.NotNull(state.G.Get("famine"));
    }

    [Fact]
    public void FamineOnThirdMonthMovesFarmersToMatchingCraftsmenInUsaNewYork()
    {
        var state = MakeState(3);
        var usa = NationTags.Of("United States");
        var far = Ptype("Farmers");
        var cra = Ptype("Craftsmen");
        var ire = ProvinceId("Ireland");
        var nyc = ProvinceId("New York & Pennsylvania");
        AddProvince(state, ire, "owner", Pop(far, "irish", 100, .8));
        AddProvince(state, nyc, usa, Pop(cra, "irish", 10, .9), Pop(far, "irish", 5, .9));
        state.G["famine"] = new JsObject { ["p"] = ire, ["until"] = 10.0 };

        Call("FamineMonth", state);

        var source = (JsObject)((List<object?>)Helpers.P(state, ire)!["pops"]!)[0]!;
        Assert.Equal(99.4, Js.Num(source.Get("n")), 10);
        Assert.Equal(.35, Js.Num(source.Get("ld")), 10);
        var target = ((List<object?>)Helpers.P(state, nyc)!["pops"]!).Cast<JsObject>().ToList();
        Assert.Equal(10.36, Js.Num(target[0].Get("n")), 10);
        Assert.Equal(5.0, Js.Num(target[1].Get("n")), 10);
    }

    [Fact]
    public void FamineStillShrinksFarmersWhenNewYorkIsNotUsaOwned()
    {
        var state = MakeState(3);
        var ire = ProvinceId("Ireland");
        var nyc = ProvinceId("New York & Pennsylvania");
        AddProvince(state, ire, "owner", Pop(Ptype("Farmers"), "irish", 100, .8));
        AddProvince(state, nyc, "otherland");
        state.G["famine"] = new JsObject { ["p"] = ire, ["until"] = 10.0 };

        Call("FamineMonth", state);

        var source = (JsObject)((List<object?>)Helpers.P(state, ire)!["pops"]!)[0]!;
        Assert.Equal(99.4, Js.Num(source.Get("n")), 10);
        Assert.Empty((List<object?>)Helpers.P(state, nyc)!["pops"]!);
    }

    [Fact]
    public void FamineCreatesFarPopInNewYorkWhenNoMatchingGroupExists()
    {
        var state = MakeState(3);
        var usa = NationTags.Of("United States");
        var ire = ProvinceId("Ireland");
        var nyc = ProvinceId("New York & Pennsylvania");
        var pop = Pop(Ptype("Farmers"), "irish", 100, .8, .6);
        ((JsObject)pop["id"]!)["LIB"] = 1.0;
        AddProvince(state, ire, "owner", pop);
        AddProvince(state, nyc, usa);
        state.G["famine"] = new JsObject { ["p"] = ire, ["until"] = 10.0 };

        Call("FamineMonth", state);

        var arrived = Assert.Single(((List<object?>)Helpers.P(state, nyc)!["pops"]!).Cast<JsObject>());
        Assert.Equal(Ptype("Farmers"), Js.Str(arrived.Get("t")));
        Assert.Equal("irish", Js.Str(arrived.Get("c")));
        Assert.Equal(.36, Js.Num(arrived.Get("n")), 10);
        Assert.Equal(.6, Js.Num(arrived.Get("lit")), 10);
        Assert.Equal(1.0, Js.Num(((JsObject)arrived["id"]!).Get("LIB")));
    }

    [Fact]
    public void FamineClearsWhenMonthPassesUntil()
    {
        var state = MakeState(10);
        var ire = ProvinceId("Ireland");
        AddProvince(state, ire, "owner", Pop(Ptype("Farmers"), "irish", 100, .8));
        state.G["famine"] = new JsObject { ["p"] = ire, ["until"] = 9.0 };

        Call("FamineMonth", state);

        Assert.Null(state.G.Get("famine"));
        Assert.Equal(.8, Js.Num(((JsObject)((List<object?>)Helpers.P(state, ire)!["pops"]!)[0]!).Get("ld")), 10);
    }

    [Fact]
    public void FormNationItalyCopiesDormantFieldsAddsCulturePrestigeMessageAndLog()
    {
        var state = MakeState(5);
        var country = Country("testland", "old");
        state.Nations["testland"] = country;
        var row = DormantRow("Italy");
        var target = Js.Str(row[0]);
        foreach (var id in Need(target)) AddProvince(state, id, "testland");

        Events.FormNation(state, country, target);

        Assert.Equal(Js.Str(row[1]), Js.Str(country.Get("n")));
        Assert.Equal(Js.Str(row[2]), Js.Str(country.Get("adj")));
        Assert.Equal(Js.Str(row[3]), Js.Str(country.Get("col")));
        Assert.Equal(target, Js.Str(country.Get("formed")));
        Assert.Equal(Js.Str(row[5]), Assert.Single(((List<object?>)country["acc"]!).Cast<object?>()));
        Assert.Equal(35.0, Num(country, "pres"));
        Assert.Equal("Unification! The Kingdom of Italy is proclaimed.", MsgText(state, 0));
        var log = Assert.Single(((List<object?>)state.G["log"]!).Cast<JsObject>());
        Assert.Equal(5.0, Js.Num(log.Get("t")));
        Assert.Equal("Unification! The Kingdom of Italy is proclaimed.", Js.Str(log.Get("txt")));
    }

    [Fact]
    public void FormNationGermanySkipsCultureWhenAlreadyOwnedAndStopsIfTargetAlreadyFormed()
    {
        var state = MakeState(6);
        var country = Country("testland", "german");
        state.Nations["testland"] = country;
        var row = DormantRow("Germany");
        var target = Js.Str(row[0]);
        foreach (var id in Need(target)) AddProvince(state, id, "testland");

        Events.FormNation(state, country, target);

        Assert.Empty((List<object?>)country["acc"]!);
        Assert.Equal(35.0, Num(country, "pres"));
        Assert.Equal("Unification! The German Empire is proclaimed.", MsgText(state, 0));

        var second = Country("otherland", "other");
        state.Nations["otherland"] = second;
        Events.FormNation(state, second, target);
        Assert.Equal(10.0, Num(second, "pres"));
        Assert.Null(second.Get("formed"));
        Assert.Single((List<object?>)state.G["msgs"]!);
    }

    [Fact]
    public void UnifyMonthFormsItalyWhenOpenAndNeedsMet()
    {
        var state = MakeState(7);
        var sardinia = NationTags.Of("Sardinia-Piedmont");
        var italy = Js.Str(DormantRow("Italy")[0]);
        var country = Country(sardinia, "sardinian");
        state.Nations[sardinia] = country;
        foreach (var id in Need(italy)) AddProvince(state, id, sardinia);
        ((JsObject)state.G["unif"]!)[italy] = sardinia;

        Call("UnifyMonth", state);

        Assert.Equal(italy, Js.Str(country.Get("formed")));
        Assert.Equal(35.0, Num(country, "pres"));
        Assert.Equal("Unification! The Kingdom of Italy is proclaimed.", MsgText(state, 0));
    }

    [Fact]
    public void UnifyMonthNeedsOpenRouteAndEnoughProvinces()
    {
        var state = MakeState(7);
        var sardinia = NationTags.Of("Sardinia-Piedmont");
        var italy = Js.Str(DormantRow("Italy")[0]);
        var country = Country(sardinia);
        state.Nations[sardinia] = country;
        var need = Need(italy);
        for (var i = 0; i < need.Count; i++) AddProvince(state, need[i], i < 3 ? sardinia : "otherland");

        ((JsObject)state.G["unif"]!)[italy] = sardinia;
        Call("UnifyMonth", state);
        Assert.Null(country.Get("formed"));

        for (var i = 3; i < need.Count; i++) AddProvince(state, need[i], sardinia);
        ((JsObject)state.G["unif"]!).Remove(italy);
        Call("UnifyMonth", state);
        Assert.Null(country.Get("formed"));
        Assert.Equal(10.0, Num(country, "pres"));
    }

    [Fact]
    public void UnifyMonthPrussiaFormsWithFiveProvincesOnlyAfterGermany3Seen()
    {
        var state = MakeState(8);
        var prussia = NationTags.Of("Prussia");
        var germany = Js.Str(DormantRow("Germany")[0]);
        var country = Country(prussia, "german");
        state.Nations[prussia] = country;
        var need = Need(germany);
        for (var i = 0; i < need.Count; i++) AddProvince(state, need[i], i < 5 ? prussia : "otherland");
        ((JsObject)state.G["unif"]!)[germany] = prussia;

        Call("UnifyMonth", state);
        Assert.Null(country.Get("formed"));

        ((JsObject)state.G["ev"]!)["germany3"] = true;
        Call("UnifyMonth", state);
        Assert.Equal(germany, Js.Str(country.Get("formed")));
        Assert.Equal(35.0, Num(country, "pres"));
        Assert.Equal("Unification! The German Empire is proclaimed.", MsgText(state, 0));
    }
}
