#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD16a-1 (#1093): bldCan, startBld, bqAdd, slots and orderRegionalBuilding.</summary>
public sealed class BuildingsTests
{
    private const string Base = "{\"t\":24,\"player\":\"AAA\",\"msgs\":[],\"log\":[]," +
        "\"c\":{\"AAA\":{\"tag\":\"AAA\",\"n\":\"Aland\",\"tech\":{},\"cap\":\"P1\"}}," +
        "\"prov\":{\"P1\":{\"id\":\"P1\",\"n\":\"Port\",\"o\":\"AAA\",\"ctl\":\"AAA\",\"col\":1,\"pop\":5000," +
        "\"build\":[],\"factories\":[],\"pops\":[{\"n\":1,\"lit\":0.5}]}}}";

    private static State NewState() => new((JsObject)Canon.Parse(Base)!);

    private static string Why(State s, string k) =>
        Js.Str(Buildings.BldCan(s, Helpers.C(s, "AAA")!, Helpers.P(s, "P1")!, k).Get("why"));

    private static List<object?> Build(JsObject p) => (List<object?>)p["build"]!;

    [Fact]
    public void SlotsAndActiveFollowOwnedProvinces()
    {
        var s = NewState();
        var c = Helpers.C(s, "AAA")!;
        Assert.Equal(2.0, Buildings.BuildSlots(s, c));
        Build(Helpers.P(s, "P1")!).Add(new JsObject { ["k"] = "bld" });
        Assert.Equal(1.0, Buildings.BldActive(s, c));
    }

    [Fact]
    public void StartSchoolCreatesTheProject()
    {
        var s = NewState();
        var c = Helpers.C(s, "AAA")!;
        var p = Helpers.P(s, "P1")!;
        Assert.True(Js.Truthy(Buildings.BldCan(s, c, p, "school").Get("ok")));
        var r = Buildings.StartBld(s, c, p, "school");
        Assert.Equal("Work begins on a school in Port.", Js.Str(r.Get("txt")));
        Assert.Equal("{\"k\":\"bld\",\"b\":\"school\",\"left\":{\"timber\":150,\"cement\":60,\"paper\":80}," +
            "\"cost\":{\"timber\":150,\"cement\":60,\"paper\":80},\"state\":true,\"pid\":\"p1\"}",
            Canon.Write((JsObject)Build(p)[0]!));
    }

    [Fact]
    public void CostScalesWithLevel()
    {
        var s = NewState();
        var p = Helpers.P(s, "P1")!;
        p["bx"] = new JsObject { ["school"] = 1.0 };
        Assert.Equal("{\"timber\":210,\"cement\":84,\"paper\":112}", Canon.Write(Buildings.BldCost(p, "school")));
    }

    [Fact]
    public void RefusalsMatchTheJs()
    {
        var s = NewState();
        var c = Helpers.C(s, "AAA")!;
        var p = Helpers.P(s, "P1")!;
        p["o"] = "BBB";
        Assert.Equal("Only in provinces we hold.", Why(s, "school"));
        p["o"] = "AAA";
        p["waste"] = true;
        Assert.Equal("Not possible here.", Why(s, "school"));
        p.Remove("waste");
        p["bx"] = new JsObject { ["school"] = 3.0 };
        Assert.Equal("At the highest level.", Why(s, "school"));
        p["bx"] = new JsObject();
        Assert.StartsWith("Needs ", Why(s, "depot"));
        ((JsObject)c["tech"]!)["rail1"] = true;
        p["rail"] = 0.0;
        Assert.Equal("Needs a railway here first.", Why(s, "depot"));
        ((JsObject)c["tech"]!)["ironclad"] = true;
        Assert.Equal("Needs a coast.", Why(s, "dock"));
        p["sea"] = true;
        Assert.Equal("Needs a naval base of level 2 here first.", Why(s, "dock"));
        Assert.Equal("Needs the central bank decision.", Why(s, "bank"));
        s.G["decDone"] = new JsObject { ["AAA"] = new List<object?> { "bank" } };
        Assert.True(Js.Truthy(Buildings.BldCan(s, c, p, "bank").Get("ok")));
        ((JsObject)c["tech"]!)["exchange"] = true;
        c["cap"] = "P2";
        Assert.Equal("Only in the capital.", Why(s, "exchange"));
        ((JsObject)c["tech"]!)["steam_eng"] = true;
        p["pops"] = new List<object?> { new JsObject { ["n"] = 1.0, ["lit"] = .2 } };
        Assert.Equal("Needs a literacy of 35% here.", Why(s, "college"));
        ((JsObject)c["tech"]!)["antisep"] = true;
        p["pop"] = 1000.0;
        Assert.Equal("Only in cities of two million people or more.", Why(s, "water"));
        ((JsObject)c["tech"]!)["dynamo"] = true;
        Assert.Equal("Needs a factory here.", Why(s, "power"));
        Build(p).Add(new JsObject { ["k"] = "bld", ["b"] = "school" });
        Assert.Equal("Already under construction.", Why(s, "school"));
    }

    [Fact]
    public void BqAddQueuesAndRefusesDuplicates()
    {
        var s = NewState();
        var c = Helpers.C(s, "AAA")!;
        Assert.Equal("School in Port is queued.", Js.Str(Buildings.BqAdd(s, c, "P1", "school").Get("txt")));
        Assert.Equal("Already in the queue.", Js.Str(Buildings.BqAdd(s, c, "P1", "school").Get("txt")));
        var t = NewState();
        var tc = Helpers.C(t, "AAA")!;
        Helpers.P(t, "P1")!["bx"] = new JsObject { ["school"] = 3.0 };
        Assert.Equal("At the highest level.", Js.Str(Buildings.BqAdd(t, tc, "P1", "school").Get("txt")));
    }

    [Fact]
    public void OrderRegionalStartsThenQueues()
    {
        var s = NewState();
        var c = Helpers.C(s, "AAA")!;
        var p = Helpers.P(s, "P1")!;
        Assert.Equal("Work begins on a school in Port.",
            Js.Str(Buildings.OrderRegional(s, c, p, "school").Get("txt")));
        var t = NewState();
        var tc = Helpers.C(t, "AAA")!;
        var tp = Helpers.P(t, "P1")!;
        Build(tp).Add(new JsObject { ["k"] = "bld", ["b"] = "school" });
        Build(tp).Add(new JsObject { ["k"] = "bld", ["b"] = "fort" });
        Assert.Equal("Hospital in Port is queued.",
            Js.Str(Buildings.OrderRegional(t, tc, tp, "hosp").Get("txt")));
        Assert.Equal("Already in the queue.",
            Js.Str(Buildings.OrderRegional(t, tc, tp, "hosp").Get("txt")));
    }

    [Fact]
    public void BqMonthDrainsTheQueue()
    {
        var s = NewState();
        var c = Helpers.C(s, "AAA")!;
        var p = Helpers.P(s, "P1")!;
        c["bq"] = new List<object?>
            { new JsObject { ["p"] = "P1", ["b"] = "school", ["id"] = "q1", ["orderId"] = 5.0 } };
        Buildings.BqMonth(s, c);
        Assert.Equal(1, Build(p).Count);
        var project = (JsObject)Build(p)[0]!;
        Assert.Equal("AAA/q1", Js.Str(project.Get("pid")));
        Assert.Equal(5.0, Js.Num(project.Get("orderId")));
        Assert.Empty((List<object?>)c["bq"]!);
        Assert.Equal("Work begins on a school in Port.",
            Js.Str(((JsObject)((List<object?>)s.G["msgs"]!)[0]!).Get("txt")));
    }

    [Fact]
    public void BxAggTotalsBonuses()
    {
        var s = NewState();
        var c = Helpers.C(s, "AAA")!;
        c["alive"] = true;
        Helpers.P(s, "P1")!["bx"] = new JsObject
            { ["telegraph"] = 2.0, ["school"] = 1.0, ["college"] = 1.0 };
        s.Prov["P2"] = (JsObject)Canon.Parse(
            "{\"id\":\"P2\",\"o\":\"AAA\",\"ctl\":\"BBB\",\"bx\":{\"telegraph\":1}}")!;
        s.RebuildPList();
        Buildings.BxAgg(s);
        var bx = (JsObject)c["_bx"]!;
        Assert.Equal(.04, Js.Num(bx.Get("admin")));
        Assert.Equal(3.0, Js.Num(bx.Get("rp")));
        JsObject Row(string k) => (JsObject)((JsObject)Tables.Get("BLD"))[k]!;
        Assert.Equal(Js.Num(Row("telegraph").Get("upk")) * 3 + Js.Num(Row("school").Get("upk")) +
            Js.Num(Row("college").Get("upk")), Js.Num(bx.Get("up")));
    }

    [Fact]
    public void RailCanChecksTechnologyOwnershipAndBuilds()
    {
        var s = NewState();
        var c = Helpers.C(s, "AAA")!;
        var p = Helpers.P(s, "P1")!;
        p["rail"] = 0.0;
        Assert.Equal("We need railway technology.", Js.Str(Buildings.RailCan(c, p).Get("why")));
        c["civ"] = true;
        Assert.True(Js.Truthy(Buildings.RailCan(c, p).Get("ok")));
        p["rail"] = 1.0;
        Assert.Equal("Our technology allows railways up to level 1.", Js.Str(Buildings.RailCan(c, p).Get("why")));
        ((JsObject)c["tech"]!)["rail2"] = true;
        Assert.Equal(2.0, Buildings.RailMax(c));
        Assert.True(Js.Truthy(Buildings.RailCan(c, p).Get("ok")));
        p["o"] = "BBB";
        Assert.Equal("Only in provinces we hold.", Js.Str(Buildings.RailCan(c, p).Get("why")));
        p["o"] = "AAA";
        p["ctl"] = "BBB";
        Assert.Equal("Only in provinces we hold.", Js.Str(Buildings.RailCan(c, p).Get("why")));
        p["ctl"] = "AAA";
        p["rail"] = 0.0;
        Build(p).Add(new JsObject { ["k"] = "rail" });
        Assert.Equal("Already under construction.", Js.Str(Buildings.RailCan(c, p).Get("why")));
    }

    [Fact]
    public void RailCanRequiresALandLink()
    {
        var s = NewState();
        var c = Helpers.C(s, "AAA")!;
        c["civ"] = true;
        Assert.Equal("These provinces are not joined by land, and railways do not cross the sea.",
            Js.Str(Buildings.RailCan(c, Helpers.P(s, "P1")!, "P2").Get("why")));
    }

    [Fact]
    public void RailMaxUsesCivReformAndTech()
    {
        var c = (JsObject)Canon.Parse("{\"tag\":\"AAA\",\"tech\":{}}")!;
        Assert.Equal(0.0, Buildings.RailMax(c));
        c["civ"] = true;
        Assert.Equal(1.0, Buildings.RailMax(c));
        ((JsObject)c["tech"]!)["rail3"] = true;
        Assert.Equal(3.0, Buildings.RailMax(c));
        c["civ"] = false;
        c["modRef"] = new List<object?> { "e3" };
        Assert.Equal(3.0, Buildings.RailMax(c));
    }

    [Fact]
    public void BldValAndPaySamples()
    {
        var s = new State((JsObject)Canon.Parse("{\"t\":24,\"player\":\"AAA\"," +
            "\"price\":{\"grain\":2,\"timber\":1,\"cement\":1,\"paper\":1}," +
            "\"c\":{\"AAA\":{\"tag\":\"AAA\",\"n\":\"Aland\",\"tech\":{},\"cap\":\"P1\"," +
            "\"stat\":{\"inc\":10,\"tariffs\":100},\"war\":[],\"rel\":{}}}," +
            "\"prov\":{\"P1\":{\"id\":\"P1\",\"n\":\"Port\",\"o\":\"AAA\",\"ctl\":\"AAA\",\"col\":1," +
            "\"pop\":5000,\"sea\":true,\"build\":[],\"factories\":[],\"pops\":[{\"n\":1,\"lit\":0.5,\"mil\":5}]}}}")!);
        var c = Helpers.C(s, "AAA")!;
        var p = Helpers.P(s, "P1")!;
        p["_out"] = new JsObject { ["farm"] = 1000.0 };
        AssertValue(s, c, p, "school", 50, "more people who can read");
        AssertValue(s, c, p, "uni", 105, "research");
        AssertValue(s, c, p, "irr", 240, "farm output");
        AssertValue(s, c, p, "fort", 8, "a safe stronghold");
        var pay = Buildings.BldPay(s, c, p, "school");
        Assert.Equal(290.0, Js.Num(pay.Get("cost")));
        Assert.Equal(50.0, Js.Num(pay.Get("val")));
        Assert.Equal(50.0 - Js.Num(((JsObject)((JsObject)Tables.Get("BLD"))["school"]!).Get("upk")),
            Js.Num(pay.Get("net")));
    }

    [Fact]
    public void BldBestRanksProvinces()
    {
        var s = NewState();
        s.G["price"] = new JsObject
            { ["timber"] = 1.0, ["cement"] = 1.0, ["paper"] = 1.0, ["grain"] = 1.0, ["coal"] = 1.0 };
        s.G["armies"] = new List<object?>();
        var c = Helpers.C(s, "AAA")!;
        var best = Buildings.BldBest(s, c, "school");
        Assert.NotNull(best);
        Assert.Equal("school", Js.Str(best!.Get("k")));
        Assert.Equal("P1", Js.Str(((JsObject)best!["p"]!).Get("id")));
        Assert.True(Js.Num(((JsObject)best["y"]!).Get("net")) > 0);
        Assert.NotEmpty(Buildings.BldBestAll(s, c));
        Assert.Single(Buildings.BldBestAll(s, c, 1));
    }

    [Fact]
    public void NavBldAsksForAPort()
    {
        var s = AiState();
        var nb = Buildings.NavBld(s, Helpers.C(s, "AAA")!);
        Assert.NotNull(nb);
        var entry = nb!;
        Assert.Equal("P1", Js.Str(((JsObject)entry["p"]!).Get("id")));
        Assert.Equal("port", Js.Str(entry.Get("k")));
    }

    [Fact]
    public void AiBldEmitsOneOrder()
    {
        var s = AiState();
        var commands = new List<JsObject>();
        Buildings.AiBld(s, Helpers.C(s, "AAA")!, commands.Add);
        Assert.Single(commands);
        Assert.Equal("{\"kind\":\"building\",\"province\":\"P1\",\"building\":\"port\"}", Canon.Write(commands[0]));
    }

    private static State AiState() => new((JsObject)Canon.Parse("{\"t\":5,\"seed\":7,\"player\":\"AAA\"," +
        "\"price\":{\"timber\":1,\"cement\":1,\"machinery\":1,\"paper\":1,\"grain\":1,\"coal\":1}," +
        "\"c\":{\"AAA\":{\"tag\":\"AAA\",\"n\":\"Aland\",\"tech\":{\"ironclad\":true},\"cap\":\"P1\"," +
        "\"civ\":true,\"stat\":{\"inc\":10},\"tr\":10000,\"fill\":{\"machinery\":1}}}," +
        "\"armies\":[{\"o\":\"AAA\",\"naval\":true,\"u\":[1,2,3,4,5,6]}]," +
        "\"prov\":{\"P1\":{\"id\":\"P1\",\"n\":\"Port\",\"o\":\"AAA\",\"ctl\":\"AAA\",\"col\":1,\"pop\":5000," +
        "\"sea\":true,\"port\":0,\"build\":[],\"factories\":[],\"pops\":[{\"n\":1,\"lit\":0.5,\"mil\":5}]}}}")!);

    private const string GwBase = """
        {"t":0,"player":"AAA","msgs":[],"log":[],"gp":["AAA"],
         "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":false,"civ":true,"rel":{},"tech":{},
              "cap":"P1","pres":0,"rp":0,"tr":100000,"stat":{"inc":10}}},
         "prov":{"P1":{"id":"P1","n":"Port","o":"AAA","pop":5000,"build":[],"pops":[]}}}
        """;

    private static JsObject Gw(string id) =>
        Tables.List("GW").OfType<JsObject>().First(w => Js.Str(w.Get("id")) == id);

    [Fact]
    public void GwStateMovesThroughItsStages()
    {
        var s = new State((JsObject)Canon.Parse(GwBase)!);
        var c = Helpers.C(s, "AAA")!;
        Assert.Equal("ok", Buildings.GwState(s, c, Gw("univ")));
        c["gw"] = new JsObject { ["univ"] = new JsObject { ["left"] = 30.0 } };
        Assert.Equal("building", Buildings.GwState(s, c, Gw("univ")));
        c.Remove("gw");
        s.G["gwDone"] = new JsObject { ["univ"] = new List<object?> { "AAA" } };
        Assert.Equal("done", Buildings.GwState(s, c, Gw("univ")));
        Assert.Equal("date", Buildings.GwState(s, c, Gw("exhib")));
        s.G["t"] = 168.0;
        s.G["gwDone"] = new JsObject();
        Assert.Equal("ok", Buildings.GwState(s, c, Gw("exhib")));
        s.G["gwDone"] = new JsObject { ["exhib"] = new List<object?> { "BBB" } };
        Assert.Equal("done", Buildings.GwState(s, c, Gw("exhib")));
    }

    [Fact]
    public void GwStartSetsTheMonthlyPay()
    {
        var s = new State((JsObject)Canon.Parse(GwBase)!);
        var c = Helpers.C(s, "AAA")!;
        var r = Buildings.GwStart(s, c, "univ");
        Assert.True(Js.Truthy(r.Get("ok")));
        Assert.Equal("A national university: work begins. 30 months.", Js.Str(r.Get("txt")));
        var work = (JsObject)((JsObject)c["gw"]!)["univ"]!;
        Assert.Equal(30.0, Js.Num(work.Get("left")));
        Assert.Equal(50000.0 / 30, Js.Num(work.Get("pay")));
        Assert.Equal("Already under way.", Js.Str(Buildings.GwStart(s, c, "univ").Get("txt")));
        Assert.Equal("Not before 1850.", Js.Str(Buildings.GwStart(s, c, "exhib").Get("txt")));
        s.G["t"] = 168.0;
        s.G["gp"] = new List<object?>();
        c["ai"] = true;
        Helpers.P(s, "P1")!["pop"] = 1000.0;
        Assert.Equal("We do not meet the conditions.", Js.Str(Buildings.GwStart(s, c, "exhib").Get("txt")));
    }

    [Fact]
    public void GwConditionsReadTechLandAndFairHistory()
    {
        var s = new State((JsObject)Canon.Parse(GwBase)!);
        var c = Helpers.C(s, "AAA")!;
        s.G["t"] = 252.0;
        Assert.Equal("cond", Buildings.GwState(s, c, Gw("mtcenis")));
        ((JsObject)c["tech"]!)["rail1"] = true;
        s.Prov["PIE"] = new JsObject { ["id"] = "PIE", ["o"] = "AAA", ["pop"] = 1000.0 };
        Assert.Equal("ok", Buildings.GwState(s, c, Gw("mtcenis")));
        s.G["t"] = 408.0;
        s.G["gwDone"] = new JsObject { ["fair1860"] = new List<object?> { "AAA" } };
        Assert.Equal("cond", Buildings.GwState(s, c, Gw("fair1870")));
        s.G["gwDone"] = new JsObject();
        Assert.Equal("ok", Buildings.GwState(s, c, Gw("fair1870")));
    }

    [Fact]
    public void GwMonthCompletesAWork()
    {
        var s = new State((JsObject)Canon.Parse("""
            {"t":600,"player":"AAA","msgs":[],"log":[],"gp":["AAA"],
             "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":false,"civ":true,"rel":{},"tech":{},
                  "cap":"P1","pres":0,"rp":0,"tr":100000,"stat":{"inc":10},"gw":{"univ":{"left":1,"pay":1000}}},
                  "BBB":{"tag":"BBB","n":"Bland","alive":true,"ai":false,"civ":true,"rel":{},"tr":1000}},
             "prov":{"P1":{"id":"P1","n":"Port","o":"AAA","pop":5000,"build":[],"pops":[]}}}
            """)!);
        var c = Helpers.C(s, "AAA")!;
        Buildings.GwMonth(s);
        Assert.Empty((JsObject)c["gw"]!);
        var done = (JsObject)s.G["gwDone"]!;
        Assert.Equal("AAA", Js.Str(((List<object?>)done["univ"]!)[0]));
        Assert.Equal(600.0, Js.Num(c.Get("projectDoneAt")));
        Assert.Equal(1.0, Js.Num(Helpers.P(s, "P1")!.Get("uni")));
        Assert.Equal(.15, Js.Num(((JsObject)c["gwx"]!).Get("research")));
        Assert.Equal(99000.0, Js.Num(c.Get("tr")));
        Assert.Equal("Aland completes A national university.",
            Js.Str(((JsObject)((List<object?>)s.G["msgs"]!)[0]!).Get("txt")));
    }

    [Fact]
    public void GwMonthPaysCanalTolls()
    {
        var s = new State((JsObject)Canon.Parse("""
            {"t":600,"player":"AAA","msgs":[],"log":[],"gp":[],"canal":{"suez":"AAA","panama":"BBB"},
             "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":false,"civ":true,"rel":{},"tr":1000},
                  "BBB":{"tag":"BBB","n":"Bland","alive":true,"ai":false,"civ":true,"rel":{},"tr":1000}},
             "prov":{}}
            """)!);
        Buildings.GwMonth(s);
        Assert.Equal(4000.0, Js.Num(Helpers.C(s, "AAA")!.Get("tr")));
        Assert.Equal(5000.0, Js.Num(Helpers.C(s, "BBB")!.Get("tr")));
    }

    [Fact]
    public void GwMonthAbandonsAUniqueWork()
    {
        var s = new State((JsObject)Canon.Parse("""
            {"t":600,"player":"AAA","msgs":[],"log":[],"gp":[],
             "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":false,"civ":true,"rel":{},"tr":100000,
                  "gw":{"exhib":{"left":18,"pay":1000}}}},
             "gwDone":{"exhib":["BBB"]},"prov":{}}
            """)!);
        var c = Helpers.C(s, "AAA")!;
        Buildings.GwMonth(s);
        Assert.Empty((JsObject)c["gw"]!);
        Assert.Contains("Another nation finished",
            Js.Str(((JsObject)((List<object?>)s.G["msgs"]!)[0]!).Get("txt")));
    }

    [Fact]
    public void GwMonthPaysTheFirstToFinishBonus()
    {
        var s = new State((JsObject)Canon.Parse("""
            {"t":600,"player":"AAA","msgs":[],"log":[],"gp":[],
             "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":false,"civ":true,"rel":{},"tr":100000,"pres":0,
                  "gw":{"cpr":{"left":1,"pay":1000}}}},
             "prov":{"TOR":{"id":"TOR","o":"AAA","rail":0},"RUP":{"id":"RUP","o":"AAA","rail":0,"farmCap":100},
                      "ORG":{"id":"ORG","o":"AAA","rail":0},"QUE":{"id":"QUE","o":"AAA","rail":0}}}
            """)!);
        var c = Helpers.C(s, "AAA")!;
        Buildings.GwMonth(s);
        Assert.Equal(18.0, Js.Num(c.Get("pres")));
        Assert.Equal(2.0, Js.Num(Helpers.P(s, "RUP")!.Get("rail")));
        Assert.Equal(1.0, Js.Num(Helpers.P(s, "QUE")!.Get("rail")));
        Assert.Equal(108.0, Js.Num(Helpers.P(s, "RUP")!.Get("farmCap")), 6);
    }

    private const string FacBase = """
        {"t":0,"player":"AAA","msgs":[],"log":[],
         "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":false,"civ":true,"cul":"AAA","acc":[],"tech":{},
              "rel":{},"cap":"P1","fill":{},"stat":{"inc":10},"tr":1000}},
         "prov":{"P1":{"id":"P1","n":"Port","o":"AAA","ctl":"AAA","col":1,"pop":1000,"build":[],"factories":[],
              "pops":[{"t":"CRA","n":1000,"lit":1,"c":"AAA"}]}}}
        """;

    [Fact]
    public void FactoryCanAcceptsAndRefuses()
    {
        var s = new State((JsObject)Canon.Parse(FacBase)!);
        var c = Helpers.C(s, "AAA")!;
        var p = Helpers.P(s, "P1")!;
        Assert.True(Js.Truthy(Buildings.FactoryCan(c, p, "clothes").Get("ok")));
        p["o"] = "BBB";
        Assert.Equal("Only in provinces we hold.", Js.Str(Buildings.FactoryCan(c, p, "clothes").Get("why")));
        p["o"] = "AAA";
        c["civ"] = false;
        Assert.Equal("We need State workshops and a first mill (a modernisation reform).",
            Js.Str(Buildings.FactoryCan(c, p, "clothes").Get("why")));
        c["civ"] = true;
        Assert.StartsWith("We lack the technology to make",
            Js.Str(Buildings.FactoryCan(c, p, "canned").Get("why")));
        p["col"] = 0.0;
        Assert.Equal("Colonies have too few business people to run a factory.",
            Js.Str(Buildings.FactoryCan(c, p, "clothes").Get("why")));
        p["col"] = 1.0;
        Build(p).Add(new JsObject { ["k"] = "fac", ["g"] = "clothes" });
        Assert.Equal("One is already being built here.", Js.Str(Buildings.FactoryCan(c, p, "clothes").Get("why")));
        Build(p).Clear();
        p["pops"] = new List<object?> { new JsObject { ["t"] = "CRA", ["n"] = 1000.0, ["lit"] = 0.0, ["c"] = "AAA" } };
        Assert.Equal("No literate workers here: people must learn to read first (build a school).",
            Js.Str(Buildings.FactoryCan(c, p, "clothes").Get("why")));
        p["pops"] = new List<object?> { new JsObject { ["t"] = "CRA", ["n"] = 1000.0, ["lit"] = 1.0, ["c"] = "AAA" } };
        p["factories"] = new List<object?> { new JsObject { ["lv"] = 10.0 } };
        Assert.StartsWith("No literate workers to spare",
            Js.Str(Buildings.FactoryCan(c, p, "clothes").Get("why")));
        p["factories"] = new List<object?>();
        p["pops"] = new List<object?> { new JsObject { ["t"] = "ARI", ["n"] = 1000.0, ["lit"] = 1.0, ["c"] = "AAA" } };
        Assert.Equal("No free craftsmen: everyone here who can work a mill is already employed.",
            Js.Str(Buildings.FactoryCan(c, p, "clothes").Get("why")));
        p["pops"] = new List<object?> { new JsObject { ["t"] = "CRA", ["n"] = 1000.0, ["lit"] = 1.0, ["c"] = "AAA" } };
        c["fill"] = new JsObject { ["fabric"] = .5 };
        Assert.StartsWith("Not enough fabric", Js.Str(Buildings.FactoryCan(c, p, "clothes").Get("why")));
        c["fill"] = new JsObject { ["fabric"] = .2 };
        Assert.StartsWith("No fabric", Js.Str(Buildings.FactoryCan(c, p, "clothes").Get("why")));
        c["fill"] = new JsObject { ["machinery"] = .5 };
        Assert.Equal("Machine parts are too scarce to build with.",
            Js.Str(Buildings.FactoryCan(c, p, "clothes").Get("why")));
    }

    private static void AssertValue(State s, JsObject c, JsObject p, string k, double value, string why)
    {
        var w = Buildings.BldVal(s, c, p, k);
        Assert.Equal(value, Js.Num(w.Get("v")));
        Assert.Equal(why, Js.Str(w.Get("t")));
    }
}
