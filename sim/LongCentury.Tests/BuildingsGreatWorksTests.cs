#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B527: pin the current behaviour of BuildingsGreatWorks (src/build.js 174-195).</summary>
public sealed class BuildingsGreatWorksTests
{
    private const string Base = """
        {"t":0,"player":"AAA","msgs":[],"log":[],"gp":["AAA"],
         "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":false,"civ":true,"rel":{},"tech":{},
              "cap":"P1","pres":0,"tr":100000,"stat":{"inc":10}}},
         "prov":{"P1":{"id":"P1","n":"Port","o":"AAA","pop":5000,"build":[]}}}
        """;

    private static State NewState() => new((JsObject)Canon.Parse(Base)!);

    private static JsObject Country(State s, string tag) => (JsObject)s.Nations[tag]!;

    private static JsObject Gw(string id) =>
        Tables.List("GW").OfType<JsObject>().First(w => Js.Str(w.Get("id")) == id);

    [Fact]
    public void GwStateReportsDoneBuildingDateAndCondition()
    {
        var s = NewState();
        var c = Country(s, "AAA");
        Assert.Equal("ok", Buildings.GwState(s, c, Gw("univ")));
        c["gw"] = new JsObject { ["univ"] = new JsObject { ["left"] = 3.0 } };
        Assert.Equal("building", Buildings.GwState(s, c, Gw("univ")));
        c.Remove("gw");
        s.G["gwDone"] = new JsObject { ["exhib"] = new List<object?> { "BBB" } };
        Assert.Equal("done", Buildings.GwState(s, c, Gw("exhib")));
        s.G["gwDone"] = new JsObject { ["univ"] = new List<object?> { "AAA" } };
        Assert.Equal("done", Buildings.GwState(s, c, Gw("univ")));
        s.G["gwDone"] = new JsObject();
        Assert.Equal("date", Buildings.GwState(s, c, Gw("exhib")));
        s.G["t"] = 168.0;
        Assert.Equal("ok", Buildings.GwState(s, c, Gw("exhib")));
        c["civ"] = false;
        Assert.Equal("cond", Buildings.GwState(s, c, Gw("exhib")));
        c["civ"] = true;
        s.G["t"] = 408.0;
        s.G["gwDone"] = new JsObject { ["fair1860"] = new List<object?> { "AAA" } };
        Assert.Equal("cond", Buildings.GwState(s, c, Gw("fair1870")));
        s.G["gwDone"] = new JsObject();
        Assert.Equal("ok", Buildings.GwState(s, c, Gw("fair1870")));
    }

    [Fact]
    public void GwStateReadsSuezAndPanamaEligibility()
    {
        var s = NewState();
        var c = Country(s, "AAA");
        s.G["t"] = 276.0;
        Assert.Equal("cond", Buildings.GwState(s, c, Gw("suez")));
        s.Prov["CAI"] = new JsObject { ["id"] = "CAI", ["o"] = "BBB" };
        Assert.Equal("cond", Buildings.GwState(s, c, Gw("suez")));
        s.Nations["BBB"] = new JsObject
            { ["tag"] = "BBB", ["alive"] = false, ["rel"] = new JsObject(), ["sphere"] = "AAA" };
        Assert.Equal("ok", Buildings.GwState(s, c, Gw("suez")));
        s.Prov["CAI"] = new JsObject { ["id"] = "CAI", ["o"] = "AAA" };
        Assert.Equal("ok", Buildings.GwState(s, c, Gw("suez")));
        s.G["t"] = 528.0;
        Assert.Equal("cond", Buildings.GwState(s, c, Gw("panama")));
        s.Prov["GUA"] = new JsObject { ["id"] = "GUA", ["o"] = "AAA" };
        Assert.Equal("ok", Buildings.GwState(s, c, Gw("panama")));
        s.Prov["GUA"] = new JsObject { ["id"] = "GUA", ["o"] = "BBB" };
        Assert.Equal("cond", Buildings.GwState(s, c, Gw("panama")));
        s.Prov["BOG"] = new JsObject { ["id"] = "BOG", ["o"] = "BBB" };
        Assert.Equal("ok", Buildings.GwState(s, c, Gw("panama")));
        s.Nations["BBB"] = new JsObject { ["tag"] = "BBB", ["alive"] = false, ["rel"] = new JsObject() };
        Assert.Equal("cond", Buildings.GwState(s, c, Gw("panama")));
    }

    [Fact]
    public void GwStartRejectsAndRecordsWorks()
    {
        var s = NewState();
        var c = Country(s, "AAA");
        var early = Buildings.GwStart(s, c, "exhib");
        Assert.False(Js.Truthy(early.Get("ok")));
        Assert.Equal("Not before 1850.", Js.Str(early.Get("txt")));
        s.G["t"] = 168.0;
        c["civ"] = false;
        var cond = Buildings.GwStart(s, c, "exhib");
        Assert.False(Js.Truthy(cond.Get("ok")));
        Assert.Equal("We do not meet the conditions.", Js.Str(cond.Get("txt")));
        c["civ"] = true;
        var started = Buildings.GwStart(s, c, "exhib");
        Assert.True(Js.Truthy(started.Get("ok")));
        Assert.Equal("The Great Exhibition: work begins. 18 months.", Js.Str(started.Get("txt")));
        var works = (JsObject)c["gw"]!;
        var exhib = (JsObject)works["exhib"]!;
        Assert.Equal(18.0, Js.Num(exhib.Get("left")));
        Assert.Equal(60000.0 / 18, Js.Num(exhib.Get("pay")));
        Assert.Equal("Already under way.", Js.Str(Buildings.GwStart(s, c, "exhib").Get("txt")));
        var second = Buildings.GwStart(s, c, "univ");
        Assert.True(Js.Truthy(second.Get("ok")));
        Assert.Same(works, c["gw"]);
        Assert.True(works.ContainsKey("univ"));
        s.G["gwDone"] = new JsObject { ["exhib"] = new List<object?> { "AAA" } };
        works.Remove("exhib");
        Assert.Equal("Already built.", Js.Str(Buildings.GwStart(s, c, "exhib").Get("txt")));
    }

    [Fact]
    public void GwMonthPaysProgressesAndCompletesAWork()
    {
        var s = new State((JsObject)Canon.Parse("""
            {"t":600,"player":"AAA","msgs":[],"log":[],"gp":["AAA"],
             "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":false,"civ":true,"rel":{},"tech":{},
                  "cap":"P1","pres":0,"tr":100000,"stat":{"inc":10},
                  "gw":{"univ":{"left":2,"pay":1000}}}},
             "prov":{"P1":{"id":"P1","n":"Port","o":"AAA","pop":5000,"build":[]}}}
            """)!);
        var c = Country(s, "AAA");
        Buildings.GwMonth(s);
        var work = (JsObject)((JsObject)c["gw"]!)["univ"]!;
        Assert.Equal(1.0, Js.Num(work.Get("left")));
        Assert.Equal(99000.0, Js.Num(c.Get("tr")));
        Assert.False(s.G.ContainsKey("gwDone"));
        Buildings.GwMonth(s);
        Assert.Empty((JsObject)c["gw"]!);
        Assert.Equal(98000.0, Js.Num(c.Get("tr")));
        Assert.Equal(600.0, Js.Num(c.Get("projectDoneAt")));
        Assert.Equal(1.0, Js.Num(Helpers.P(s, "P1")!.Get("uni")));
        Assert.Equal(.15, Js.Num(((JsObject)c["gwx"]!).Get("research")));
        var done = (JsObject)s.G["gwDone"]!;
        Assert.Equal("AAA", Js.Str(((List<object?>)done["univ"]!)[0]));
        var msgs = (List<object?>)s.G["msgs"]!;
        Assert.Equal("Aland completes A national university.",
            Js.Str(((JsObject)msgs[0]!).Get("txt")));
        var log = (List<object?>)s.G["log"]!;
        Assert.Single(log);
        Assert.Equal("Aland completes A national university.", Js.Str(((JsObject)log[0]!).Get("txt")));
        Assert.Equal(600.0, Js.Num(((JsObject)log[0]!).Get("t")));
    }

    [Fact]
    public void GwMonthAbandonsUniqueWorkAndPaysFirstBonus()
    {
        var s = new State((JsObject)Canon.Parse("""
            {"t":600,"player":"AAA","msgs":[],"log":[],"gp":[],
             "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":false,"civ":true,"rel":{},"tech":{},
                  "pres":0,"tr":100000,
                  "gw":{"exhib":{"left":5,"pay":1000},"cpr":{"left":1,"pay":1000}}}},
             "gwDone":{"exhib":["BBB"]},
             "prov":{"TOR":{"id":"TOR","o":"AAA","rail":0},"RUP":{"id":"RUP","o":"AAA","rail":0,"farmCap":100},
                     "ORG":{"id":"ORG","o":"AAA","rail":0},"QUE":{"id":"QUE","o":"AAA","rail":0}}}
            """)!);
        var c = Country(s, "AAA");
        Buildings.GwMonth(s);
        Assert.Empty((JsObject)c["gw"]!);
        Assert.Equal(99000.0, Js.Num(c.Get("tr")));
        Assert.Equal(18.0, Js.Num(c.Get("pres")));
        Assert.Equal(2.0, Js.Num(Helpers.P(s, "RUP")!.Get("rail")));
        Assert.Equal(108.0, Js.Num(Helpers.P(s, "RUP")!.Get("farmCap")), 6);
        Assert.Equal(1.0, Js.Num(Helpers.P(s, "QUE")!.Get("rail")));
        var done = (JsObject)s.G["gwDone"]!;
        Assert.Equal("AAA", Js.Str(((List<object?>)done["cpr"]!)[0]));
        Assert.Equal("BBB", Js.Str(((List<object?>)done["exhib"]!)[0]));
        var msgs = (List<object?>)s.G["msgs"]!;
        Assert.Equal(2, msgs.Count);
        Assert.Contains("Another nation finished The Great Exhibition first",
            Js.Str(((JsObject)msgs[1]!).Get("txt")));
        Assert.Equal("Aland completes The Canadian Pacific Railway.",
            Js.Str(((JsObject)msgs[0]!).Get("txt")));
        Assert.Equal("Aland completes The Canadian Pacific Railway.",
            Js.Str(((JsObject)((List<object?>)s.G["log"]!)[0]!).Get("txt")));
    }

    [Fact]
    public void GwMonthAddsPrestigeBonusAndCanalTolls()
    {
        var s = new State((JsObject)Canon.Parse("""
            {"t":600,"player":"AAA","msgs":[],"log":[],"gp":[],
             "canal":{"suez":"AAA","panama":"BBB"},
             "c":{"AAA":{"tag":"AAA","alive":true,"ai":false,"civ":true,"rel":{},"tech":{},
                  "pres":0,"tr":1000,"_bx":{"pres":5},"stat":{"inc":10}},
                  "BBB":{"tag":"BBB","alive":true,"ai":false,"civ":true,"rel":{},"tech":{},"pres":0,"tr":1000}},
             "prov":{}}
            """)!);
        Buildings.GwMonth(s);
        Assert.Equal(5.0, Js.Num(Country(s, "AAA").Get("pres")));
        Assert.Equal(4000.0, Js.Num(Country(s, "AAA").Get("tr")));
        Assert.Equal(5000.0, Js.Num(Country(s, "BBB").Get("tr")));
        Assert.IsType<JsObject>(Country(s, "AAA")["gwx"]);
        Assert.IsType<JsObject>(Country(s, "BBB")["gwx"]);
    }

    [Fact]
    public void GwMonthLetsAiStartTheMostExpensiveEligibleWork()
    {
        var s = new State((JsObject)Canon.Parse("""
            {"t":605,"player":"BBB","msgs":[],"log":[],"gp":[],
             "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":true,"civ":true,"rel":{},"tech":{},
                  "cap":"P1","pres":0,"tr":1000000,"stat":{"inc":10}}},
             "prov":{"P1":{"id":"P1","n":"Port","o":"AAA","pop":5000,"build":[]},
                     "BOG":{"id":"BOG","n":"Bogota","o":"AAA","pop":5000}}}
            """)!);
        var c = Country(s, "AAA");
        Buildings.GwMonth(s);
        var works = (JsObject)c["gw"]!;
        Assert.Single(works);
        Assert.True(works.ContainsKey("panama"));
        var panama = (JsObject)works["panama"]!;
        Assert.Equal(120.0, Js.Num(panama.Get("left")));
        Assert.Equal(5000.0, Js.Num(panama.Get("pay")));
        Assert.Equal(1000000.0, Js.Num(c.Get("tr")));
        Assert.Equal(0.0, Js.Num(c.Get("pres")));
        var off = new State((JsObject)Canon.Parse("""
            {"t":604,"player":"BBB","msgs":[],"log":[],"gp":[],
             "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":true,"civ":true,"rel":{},"tech":{},
                  "cap":"P1","pres":0,"tr":1000000,"stat":{"inc":10}}},
             "prov":{"P1":{"id":"P1","n":"Port","o":"AAA","pop":5000,"build":[]},
                     "BOG":{"id":"BOG","n":"Bogota","o":"AAA","pop":5000}}}
            """)!);
        Buildings.GwMonth(off);
        Assert.False(Js.Truthy(Country(off, "AAA").Get("gw")));
    }

    [Fact]
    public void GwMonthHalvesPaymentAndStartsNothingWhileBroke()
    {
        var s = new State((JsObject)Canon.Parse("""
            {"t":605,"player":"BBB","msgs":[],"log":[],"gp":[],
             "c":{"AAA":{"tag":"AAA","n":"Aland","alive":true,"ai":true,"civ":true,"rel":{},"tech":{},"brokeUntil":620,
                  "cap":"P1","pres":0,"tr":1000000,"stat":{"inc":10},"gw":{"univ":{"left":2,"pay":1000}}}},
             "prov":{"P1":{"id":"P1","n":"Port","o":"AAA","pop":5000,"build":[]},
                     "BOG":{"id":"BOG","n":"Bogota","o":"AAA","pop":5000}}}
            """)!);
        var c = Country(s, "AAA");
        Buildings.GwMonth(s);
        var works = (JsObject)c["gw"]!;
        Assert.Equal(999500.0, Js.Num(c.Get("tr")));
        Assert.Equal(1.5, Js.Num(((JsObject)works["univ"]!).Get("left")));
        works.Remove("univ");
        Buildings.GwMonth(s);
        Assert.Empty(works);
    }
}
