#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-EventsFormation (B528): pins Events.Formation.cs (famine month, unification month, FormNation).</summary>
[Collection("Static event tables")]
public sealed class EventsFormationTests
{
    private static string Nation(string name) => NationTags.Of(name);

    private static string ProvinceId(string name)
    {
        foreach (var row in ((List<object?>)((JsObject)Tables.Get("WORLD"))["provs"]!).Cast<JsObject>())
            if (Js.StrictEquals(row.Get("n"), name)) return Js.Str(row.Get("id"));
        throw new InvalidOperationException("No province " + name);
    }

    private static List<object?> DormantRow(string name) =>
        Tables.List("DORMANT").Cast<List<object?>>().First(row => Js.StrictEquals(row[1], name));

    private static JsObject UnifyRule(string target) => (JsObject)((JsObject)Tables.Get("UNIFY"))[target]!;

    private static List<string> UnifyNeed(string target) =>
        ((List<object?>)UnifyRule(target)["need"]!).Cast<string>().ToList();

    private static void Invoke(string name, params object?[] args) =>
        typeof(Events).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, args);

    private static JsObject Country(string tag, string? sphere = null, string cul = "test", double pres = 10) => new()
    {
        ["tag"] = tag, ["n"] = tag, ["adj"] = "Test", ["col"] = "#fff", ["alive"] = true, ["ai"] = true,
        ["formed"] = null, ["pres"] = pres, ["cul"] = cul, ["acc"] = new List<object?>(), ["sphere"] = sphere,
        ["reforms"] = new JsObject(), ["tech"] = new JsObject(),
    };
    // Province and pop fixtures use List<object?> as the port's casts require.
    private static JsObject Province(string id, string? owner = null, params JsObject[] pops) => new()
    {
        ["id"] = id, ["n"] = id, ["o"] = owner, ["ctl"] = owner, ["core"] = owner is null ? new List<object?>() : new List<object?> { owner },
        ["build"] = new List<object?>(), ["pop"] = 100.0, ["f"] = "", ["pops"] = pops.Cast<object?>().ToList(),
    };
    private static JsObject Pop(string type, string culture, double n, double ld = .5, double lit = .5) => new()
    {
        ["t"] = type, ["c"] = culture, ["n"] = n, ["lit"] = lit, ["mil"] = 1.0, ["con"] = 2.0, ["cash"] = 0.0, ["inc"] = 0.0,
        ["ld"] = ld, ["ed"] = .5, ["xd"] = .1, ["job"] = 1.0, ["id"] = new JsObject { ["rad"] = 1.0 },
    };
    private static State MakeState(double t, params JsObject[] countries)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = t, ["seed"] = 7.0, ["player"] = null, ["price"] = new JsObject(), ["msgs"] = new List<object?>(),
            ["log"] = new List<object?>(), ["armies"] = new List<object?>(), ["wars"] = new List<object?>(),
            ["ev"] = new JsObject(), ["unif"] = new JsObject(), ["gp"] = new List<object?>(), ["c"] = nations, ["prov"] = new JsObject(),
        });
    }
    private static void Add(State state, params JsObject[] provinces)
    {
        var map = (JsObject)state.G["prov"]!;
        foreach (var province in provinces) map[Js.Str(province.Get("id"))] = province;
        state.RebuildPList();
    }
    private static void OpenUnify(State state, string target, string tag) => ((JsObject)state.G["unif"]!)[target] = tag;

    private static State UnifyState(string target, string tag, string other, int owned)
    {
        var state = MakeState(100, Country(tag), Country(other));
        OpenUnify(state, target, tag);
        var need = UnifyNeed(target);
        Add(state, need.Select((id, i) => Province(id, i < owned ? tag : other)).ToArray());
        return state;
    }

    private static int UnifyMin(string target) => (int)Js.Num(UnifyRule(target).Get("min"));

    private static List<object?> Msgs(State state) => (List<object?>)state.G["msgs"]!;

    [Fact]
    public void FamineMonthSkipsWithoutFamineAndClearsExpiredFamine()
    {
        var none = MakeState(3);
        var untouched = Pop(NationTags.FarPop, "irish", 100, .9);
        Add(none, Province("P1", null, untouched));
        Invoke("FamineMonth", none);
        Assert.False(Js.Truthy(none.G.Get("famine")));
        Assert.Equal(100.0, Js.Num(untouched.Get("n")));
        Assert.Equal(.9, Js.Num(untouched.Get("ld")));
        var expired = MakeState(10);
        var pop = Pop(NationTags.FarPop, "irish", 100, .9);
        Add(expired, Province("P1", null, pop));
        expired.G["famine"] = new JsObject { ["p"] = "P1", ["until"] = 9.0 };
        Invoke("FamineMonth", expired);
        Assert.False(Js.Truthy(expired.G.Get("famine")));
        Assert.Equal(100.0, Js.Num(pop.Get("n")));
        Assert.Equal(.9, Js.Num(pop.Get("ld")));
    }
    [Fact]
    public void FamineMonthStaysActiveThroughUntilMonth()
    {
        var state = MakeState(8);
        var pop = Pop(NationTags.FarPop, "irish", 100, .9);
        Add(state, Province("P1", null, pop));
        state.G["famine"] = new JsObject { ["p"] = "P1", ["until"] = 8.0 };
        Invoke("FamineMonth", state);
        Assert.True(Js.Truthy(state.G.Get("famine")));
        Assert.Equal(.35, Js.Num(pop.Get("ld")));
        Assert.Equal(100.0, Js.Num(pop.Get("n")));
    }
    [Fact]
    public void FamineMonthClampsFarmersAndLabourersToSiloLevel()
    {
        var state = MakeState(4);
        var far = Pop(NationTags.FarPop, "irish", 100, .9);
        var lab = Pop(NationTags.LabPop, "irish", 80, .95);
        var cra = Pop(NationTags.CraPop, "irish", 60, .8);
        var poor = Pop(NationTags.FarPop, "irish", 40, .2);
        var province = Province("P1", null, far, lab, cra, poor);
        province["bx"] = new JsObject { ["silo"] = 2.0 };
        Add(state, province);
        state.G["famine"] = new JsObject { ["p"] = "P1", ["until"] = 6.0 };
        Invoke("FamineMonth", state);
        var silo = .35 + .1 * 2;
        Assert.Equal(silo, Js.Num(far.Get("ld")));
        Assert.Equal(silo, Js.Num(lab.Get("ld")));
        Assert.Equal(.8, Js.Num(cra.Get("ld")));
        Assert.Equal(.2, Js.Num(poor.Get("ld")));
        Assert.Equal(100.0, Js.Num(far.Get("n")));
    }
    [Fact]
    public void FamineMonthMovesPeopleEveryThirdMonthToNewYorkTargets()
    {
        var usa = Nation("United States");
        var nyc = ProvinceId("New York & Pennsylvania");
        var state = MakeState(3);
        var farSrc = Pop(NationTags.FarPop, "irish", 100, .9);
        var labSrc = Pop(NationTags.LabPop, "other", 50, .9);
        Add(state, Province("P1", null, farSrc, labSrc));
        var craTarget = Pop(NationTags.CraPop, "irish", 10);
        var farTarget = Pop(NationTags.FarPop, "other", 20);
        Add(state, Province(nyc, usa, craTarget, farTarget));
        state.G["famine"] = new JsObject { ["p"] = "P1", ["until"] = 6.0 };
        Invoke("FamineMonth", state);
        var movedFar = 100 * .006;
        var movedLab = 50 * .006;
        Assert.Equal(100 - movedFar, Js.Num(farSrc.Get("n")));
        Assert.Equal(10 + movedFar * .6, Js.Num(craTarget.Get("n")));
        Assert.Equal(50 - movedLab, Js.Num(labSrc.Get("n")));
        Assert.Equal(20 + movedLab * .6, Js.Num(farTarget.Get("n")));
    }
    [Fact]
    public void FamineMonthPrefersCraftsmenAndCreatesMissingFarmerPop()
    {
        var usa = Nation("United States");
        var nyc = ProvinceId("New York & Pennsylvania");
        var state = MakeState(6);
        var source = Pop(NationTags.FarPop, "irish", 100);
        Add(state, Province("P1", null, source));
        var cra = Pop(NationTags.CraPop, "irish", 7);
        var far = Pop(NationTags.FarPop, "irish", 5);
        Add(state, Province(nyc, usa, cra, far));
        state.G["famine"] = new JsObject { ["p"] = "P1", ["until"] = 9.0 };
        Invoke("FamineMonth", state);
        var moved = 100 * .006;
        Assert.Equal(7 + moved * .6, Js.Num(cra.Get("n")));
        Assert.Equal(5.0, Js.Num(far.Get("n")));
        var fresh = MakeState(3);
        var newcomer = Pop(NationTags.FarPop, "malagasy", 100, .9, .2);
        Add(fresh, Province("P1", null, newcomer));
        var destination = Province(nyc, usa);
        Add(fresh, destination);
        fresh.G["famine"] = new JsObject { ["p"] = "P1", ["until"] = 6.0 };
        Invoke("FamineMonth", fresh);
        var created = Assert.IsType<JsObject>(Assert.Single((List<object?>)destination["pops"]!));
        Assert.Equal(NationTags.FarPop, Js.Str(created.Get("t")));
        Assert.Equal("malagasy", Js.Str(created.Get("c")));
        Assert.Equal(100 * .006 * .6, Js.Num(created.Get("n")));
        Assert.Equal(.2, Js.Num(created.Get("lit")));
        Assert.Equal(1.0, Js.Num(created.Get("mil")));
        Assert.Equal(.8, Js.Num(created.Get("con")));
        Assert.Equal(1.0, Js.Num(created.Get("ld")));
        Assert.Equal(1.0, Js.Num(((JsObject)created["id"]!).Get("rad")));
    }
    [Fact]
    public void FamineMonthTakesPeopleBeforeCheckingNewYorkOwner()
    {
        var gbr = Nation("United Kingdom");
        var nyc = ProvinceId("New York & Pennsylvania");
        var state = MakeState(3);
        var source = Pop(NationTags.FarPop, "irish", 100);
        Add(state, Province("P1", null, source));
        var destination = Province(nyc, gbr);
        Add(state, destination);
        state.G["famine"] = new JsObject { ["p"] = "P1", ["until"] = 6.0 };
        Invoke("FamineMonth", state);
        Assert.Equal(100 - 100 * .006, Js.Num(source.Get("n")));
        Assert.Empty((List<object?>)destination["pops"]!);
    }
    [Fact]
    public void UnifyMonthFormsItalyAtThresholdWithOpenRoute()
    {
        var row = DormantRow("Italy");
        var italy = Js.Str(row[0]);
        var sar = Nation("Sardinia-Piedmont");
        var other = Nation("United Kingdom");
        var state = UnifyState(italy, sar, other, UnifyMin(italy));
        Invoke("UnifyMonth", state);
        var country = Helpers.C(state, sar)!;
        Assert.Equal(italy, Js.Str(country.Get("formed")));
        Assert.Equal(Js.Str(row[1]), Js.Str(country.Get("n")));
        Assert.Equal(Js.Str(row[2]), Js.Str(country.Get("adj")));
        Assert.Equal(Js.Str(row[3]), Js.Str(country.Get("col")));
        Assert.Equal(10.0 + 25, Js.Num(country.Get("pres")));
        Assert.Contains(Js.Str(row[5]), (List<object?>)country["acc"]!);
        var message = (JsObject)Msgs(state)[0]!;
        Assert.Equal("politics", Js.Str(message.Get("cat")));
        Assert.Equal("Unification! The Kingdom of Italy is proclaimed.", Js.Str(message.Get("txt")));
        Assert.Equal(100.0, Js.Num(message.Get("t")));
        var entry = (JsObject)((List<object?>)state.G["log"]!)[0]!;
        Assert.Equal("Unification! The Kingdom of Italy is proclaimed.", Js.Str(entry.Get("txt")));
    }
    [Fact]
    public void UnifyMonthSkipsBelowThresholdAndWithoutUsableRoute()
    {
        var italy = Js.Str(DormantRow("Italy")[0]);
        var sar = Nation("Sardinia-Piedmont");
        var other = Nation("United Kingdom");
        var min = UnifyMin(italy);
        var low = UnifyState(italy, sar, other, min - 1);
        Invoke("UnifyMonth", low);
        Assert.False(Js.Truthy(Helpers.C(low, sar)!.Get("formed")));
        Assert.Equal(10.0, Js.Num(Helpers.C(low, sar)!.Get("pres")));
        Assert.Empty(Msgs(low));
        var mismatched = UnifyState(italy, sar, other, min);
        OpenUnify(mismatched, italy, other);
        Invoke("UnifyMonth", mismatched);
        Assert.False(Js.Truthy(Helpers.C(mismatched, sar)!.Get("formed")));
        var missing = UnifyState(italy, sar, other, min);
        missing.G.Remove("unif");
        Invoke("UnifyMonth", missing);
        Assert.False(Js.Truthy(Helpers.C(missing, sar)!.Get("formed")));
        var formed = UnifyState(italy, sar, other, min);
        Helpers.C(formed, sar)!["formed"] = true;
        Invoke("UnifyMonth", formed);
        Assert.Equal(10.0, Js.Num(Helpers.C(formed, sar)!.Get("pres")));
    }
    [Fact]
    public void PrussiaGermany3SeenAllowsOneFewerProvinceAndFormsGermany()
    {
        var row = DormantRow("Germany");
        var ger = Js.Str(row[0]);
        var pru = Nation("Prussia");
        var other = Nation("United Kingdom");
        var min = UnifyMin(ger);
        var state = UnifyState(ger, pru, other, min - 1);
        ((JsObject)state.G["ev"]!)["germany3"] = true;
        Invoke("UnifyMonth", state);
        var country = Helpers.C(state, pru)!;
        Assert.Equal(ger, Js.Str(country.Get("formed")));
        Assert.Equal(Js.Str(row[1]), Js.Str(country.Get("n")));
        Assert.Equal(10.0 + 25, Js.Num(country.Get("pres")));
        Assert.Contains(Js.Str(row[5]), (List<object?>)country["acc"]!);
        var message = (JsObject)Msgs(state)[0]!;
        Assert.Equal("Unification! The German Empire is proclaimed.", Js.Str(message.Get("txt")));
        var full = UnifyState(ger, pru, other, min - 1);
        Invoke("UnifyMonth", full);
        Assert.False(Js.Truthy(Helpers.C(full, pru)!.Get("formed")));
        Assert.Equal(10.0, Js.Num(Helpers.C(full, pru)!.Get("pres")));
        Assert.Empty(Msgs(full));
    }
    [Fact]
    public void FormNationSkipsFormedTargetAndKeepsAcceptedCultureOnce()
    {
        var row = DormantRow("Italy");
        var italy = Js.Str(row[0]);
        var sar = Nation("Sardinia-Piedmont");
        var other = Nation("United Kingdom");
        var taken = MakeState(50, Country(sar), Country(other));
        Helpers.C(taken, other)!["formed"] = italy;
        Invoke("FormNation", taken, Helpers.C(taken, sar)!, italy);
        Assert.False(Js.Truthy(Helpers.C(taken, sar)!.Get("formed")));
        Assert.Equal(10.0, Js.Num(Helpers.C(taken, sar)!.Get("pres")));
        Assert.Empty(Msgs(taken));
        var accepted = MakeState(50, Country(sar, cul: "sardinian"));
        Add(accepted, UnifyNeed(italy).Select(id => Province(id, sar)).ToArray());
        ((List<object?>)Helpers.C(accepted, sar)!["acc"]!).Add(Js.Str(row[5]));
        Invoke("FormNation", accepted, Helpers.C(accepted, sar)!, italy);
        var country = Helpers.C(accepted, sar)!;
        Assert.Equal(italy, Js.Str(country.Get("formed")));
        Assert.Equal(1, ((List<object?>)country["acc"]!).Count(item => Js.Str(item) == Js.Str(row[5])));
        Assert.Single((List<object?>)accepted.G["log"]!);
    }
}
