#nullable enable
using System.Collections.Generic;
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
}
