#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class MilitaryMobilizationTests
{
    private const string Tag = "TST";
    private const string Other = "OTH";
    private const string Province = "IRE";

    [Fact]
    public void MobilizeChargesCostAndStartsTwoPhasePlan()
    {
        var state = State.FromCore("""
            {"t":0,"msgs":[],"armies":[],"price":{"arms":2,"clothes":1},
             "prov":{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0,
             "pops":[{"t":"FAR","n":150},{"t":"LAB","n":50}]}},
             "c":{"TST":{"tag":"TST","n":"Testland","tech":{},"tr":100},
                  "OTH":{"tag":"OTH","n":"Otherland","alive":true,"rel":{"TST":20}}}}
            """);
        var country = (JsObject)state.Nations[Tag]!;
        var other = (JsObject)state.Nations[Other]!;
        var result = Military.Mobilize(state, country);
        Assert.Equal(true, result["ok"]);
        Assert.Equal("Mobilization ordered: 1 brigades will be raised over two months.", result["txt"]);
        Assert.Equal(88.0, country["tr"]);
        var mob = (JsObject)country["mob"]!;
        Assert.Equal(1.0, mob["st"]);
        Assert.Equal(0.0, mob["t0"]);
        Assert.Equal(0.0, mob["ph"]);
        Assert.Equal(12.0, mob["cost"]);
        Assert.Equal(1.0, mob["n"]);
        Assert.Equal(1.0, ((JsObject)mob["tg"]!)[Province]);
        Assert.Empty((JsObject)mob["tk"]!);
        var message = (JsObject)((List<object?>)state.G["msgs"]!)[0]!;
        Assert.Equal("war", message["cat"]);
        Assert.Equal("Testland is mobilizing its army.", message["txt"]);
        Assert.Equal(19.0, ((JsObject)other["rel"]!)[Tag]);
    }

    [Fact]
    public void MobilizeRejectsWhenTreasuryTooSmall()
    {
        var state = State.FromCore("""
            {"t":0,"armies":[],"price":{"arms":2,"clothes":1},
             "prov":{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0,
             "pops":[{"t":"FAR","n":150},{"t":"LAB","n":50}]}},
             "c":{"TST":{"tag":"TST","n":"Testland","tech":{},"tr":5}}}
            """);
        var country = (JsObject)state.Nations[Tag]!;
        var result = Military.Mobilize(state, country);
        Assert.Equal(false, result["ok"]);
        Assert.Equal("We cannot afford the uniforms and rifles: £12 needed.", result["txt"]);
        Assert.Equal(5.0, country["tr"]);
        Assert.Equal(0.0, ((JsObject)country["mob"]!)["st"]);
    }

    [Fact]
    public void MobilizeRejectsWhenNoProvinceHasRoom()
    {
        var state = State.FromCore("""
            {"t":0,"armies":[{"id":1,"o":"TST","loc":"IRE","path":[],"u":[
              {"k":"inf","str":.6,"org":.5},{"k":"inf","str":.6,"org":.5},{"k":"inf","str":.6,"org":.5},
              {"k":"inf","str":.6,"org":.5},{"k":"inf","str":.6,"org":.5},{"k":"inf","str":.6,"org":.5},
              {"k":"inf","str":.6,"org":.5},{"k":"inf","str":.6,"org":.5},{"k":"inf","str":.6,"org":.5},
              {"k":"inf","str":.6,"org":.5}]}],"price":{"arms":2,"clothes":1},
             "prov":{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0,
             "pops":[{"t":"FAR","n":150},{"t":"LAB","n":50}]}},
             "c":{"TST":{"tag":"TST","n":"Testland","tech":{},"tr":100}}}
            """);
        var country = (JsObject)state.Nations[Tag]!;
        var result = Military.Mobilize(state, country);
        Assert.Equal(false, result["ok"]);
        Assert.Equal("No province has room to feed more troops.", result["txt"]);
        Assert.Equal(100.0, country["tr"]);
    }

    [Fact]
    public void MobilizeRejectsWhenAlreadyMobilized()
    {
        var state = State.FromCore("""
            {"t":0,"armies":[],"price":{"arms":2,"clothes":1},"prov":{},
             "c":{"TST":{"tag":"TST","tech":{},"tr":100,"mob":{"st":2,"tg":{},"tk":{}}}}}
            """);
        var result = Military.Mobilize(state, (JsObject)state.Nations[Tag]!);
        Assert.Equal(false, result["ok"]);
        Assert.Equal("Already mobilized.", result["txt"]);
    }

    [Fact]
    public void MobilizeRejectsWhileDemobilizationIsUnderWay()
    {
        var state = State.FromCore("""
            {"t":0,"armies":[],"price":{"arms":2,"clothes":1},"prov":{},
             "c":{"TST":{"tag":"TST","tech":{},"tr":100,"mob":{"st":3,"tg":{},"tk":{}}}}}
            """);
        var result = Military.Mobilize(state, (JsObject)state.Nations[Tag]!);
        Assert.Equal(false, result["ok"]);
        Assert.Equal("Demobilization is still under way.", result["txt"]);
    }

    [Fact]
    public void MobilizeRejectsSoonAfterDemobilization()
    {
        var state = State.FromCore("""
            {"t":11,"armies":[],"price":{"arms":2,"clothes":1},"prov":{},
             "c":{"TST":{"tag":"TST","tech":{},"tr":100,"mobT":10}}}
            """);
        var result = Military.Mobilize(state, (JsObject)state.Nations[Tag]!);
        Assert.Equal(false, result["ok"]);
        Assert.Equal("The army has only just gone home; wait a few months.", result["txt"]);
    }

    [Fact]
    public void DemobilizeMarksActiveMobilizationAndRejectsIdleOrDone()
    {
        var state = State.FromCore("""
            {"t":0,"armies":[],"prov":{},"c":{"TST":{"tag":"TST","mob":{"st":1}}}}
            """);
        var country = (JsObject)state.Nations[Tag]!;
        var result = Military.Demobilize(country);
        Assert.Equal(true, result["ok"]);
        Assert.Equal("Demobilizing: the men go home next month.", result["txt"]);
        Assert.Equal(3.0, ((JsObject)country["mob"]!)["st"]);
        var again = Military.Demobilize(country);
        Assert.Equal(false, again["ok"]);
        Assert.Equal("We are not mobilized.", again["txt"]);
        Assert.Equal(3.0, ((JsObject)country["mob"]!)["st"]);
    }

    [Fact]
    public void DemobilizeCreatesIdleMobRecordOnUnmobilizedCountry()
    {
        var state = State.FromCore("""
            {"t":0,"armies":[],"prov":{},"c":{"TST":{"tag":"TST"}}}
            """);
        var country = (JsObject)state.Nations[Tag]!;
        var result = Military.Demobilize(country);
        Assert.Equal(false, result["ok"]);
        Assert.Equal("We are not mobilized.", result["txt"]);
        var mob = (JsObject)country["mob"]!;
        Assert.Equal(0.0, mob["st"]);
        Assert.Empty((JsObject)mob["tg"]!);
        Assert.Empty((JsObject)mob["tk"]!);
    }

    [Fact]
    public void MobilizationMonthIgnoresMissingOrIdleMob()
    {
        var state = State.FromCore("""
            {"t":0,"armies":[],"prov":{},"c":{"TST":{"tag":"TST"}}}
            """);
        var country = (JsObject)state.Nations[Tag]!;
        Military.MobilizationMonth(state, country);
        Assert.False(country.ContainsKey("mob"));
        country["mob"] = new JsObject { ["st"] = 0.0, ["ph"] = 0.0 };
        Military.MobilizationMonth(state, country);
        Assert.Equal(0.0, ((JsObject)country["mob"]!)["ph"]);
    }

    [Fact]
    public void MobilizationMonthRaisesTwoWavesAndBoostsMilitancy()
    {
        var state = State.FromCore("""
            {"t":0,"armies":[],
             "prov":{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0,
             "pops":[{"t":"FAR","n":100,"mil":1},{"t":"LAB","n":100,"mil":1}]}},
             "c":{"TST":{"tag":"TST","mob":{"st":1,"t0":0,"ph":0,"tg":{"IRE":2},"tk":{},"n":2}}}}
            """);
        var country = (JsObject)state.Nations[Tag]!;
        var mob = (JsObject)country["mob"]!;
        Military.MobilizationMonth(state, country);
        Assert.Equal(1.0, mob["ph"]);
        Assert.Equal(1.0, mob["st"]);
        var army = (JsObject)Assert.Single((List<object?>)state.G["armies"]!)!;
        var firstUnit = (JsObject)Assert.Single((List<object?>)army["u"]!)!;
        Assert.Equal("inf", firstUnit["k"]);
        Assert.Equal(.7, firstUnit["str"]);
        Assert.Equal(.35, firstUnit["org"]);
        Assert.Equal(1.0, firstUnit["mob"]);
        Assert.Equal(Province, firstUnit["h"]);
        var pops = (List<object?>)((JsObject)state.Prov[Province]!)["pops"]!;
        Assert.Equal(98.5, ((JsObject)pops[0]!)["n"]);
        Assert.Equal(1.08, ((JsObject)pops[0]!)["mil"]);
        Assert.Equal(98.5, ((JsObject)pops[1]!)["n"]);
        state.G["t"] = 1.0;
        Military.MobilizationMonth(state, country);
        Assert.Equal(2.0, mob["ph"]);
        Assert.Equal(2.0, mob["st"]);
        Assert.Equal(2, ((List<object?>)army["u"]!).Count);
        Assert.Equal(97.0, ((JsObject)pops[0]!)["n"]);
        Assert.Equal(1.16, Js.Num(((JsObject)pops[0]!)["mil"]), 10);
    }

    [Fact]
    public void MobilizationMonthReturnsWorkersAndResetsRecord()
    {
        var state = State.FromCore("""
            {"t":2,"player":"TST","msgs":[],"armies":[{"id":1,"o":"TST","loc":"IRE","path":[],
             "u":[{"k":"inf","str":.7,"org":.35,"mob":1,"h":"IRE"}]}],
             "prov":{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0,
             "pops":[{"t":"FAR","n":100,"mil":1,"lit":.5}]}},
             "c":{"TST":{"tag":"TST","mob":{"st":3,"t0":0,"tg":{},"tk":{},"n":1}}}}
            """);
        var country = (JsObject)state.Nations[Tag]!;
        Military.MobilizationMonth(state, country);
        Assert.Empty((List<object?>)state.G["armies"]!);
        var mob = (JsObject)country["mob"]!;
        Assert.Equal(0.0, mob["st"]);
        Assert.Empty((JsObject)mob["tg"]!);
        Assert.Empty((JsObject)mob["tk"]!);
        var last = (JsObject)mob["last"]!;
        Assert.Equal(0.0, last["t0"]);
        Assert.Equal(2.0, last["t1"]);
        Assert.Equal(1.0, last["n"]);
        Assert.Equal(2.0, country["mobT"]);
        var pop = (JsObject)((List<object?>)((JsObject)state.Prov[Province]!)["pops"]!)[0]!;
        Assert.Equal(102.1, pop["n"]);
        var message = (JsObject)((List<object?>)state.G["msgs"]!)[0]!;
        Assert.Equal("Our army is demobilized; the survivors are back at work.", message["txt"]);
    }

    [Fact]
    public void AiMobilizeDemobilizesAfterTwoMonthsWithoutWar()
    {
        var state = State.FromCore("""
            {"t":2,"armies":[],"prov":{},
             "c":{"TST":{"tag":"TST","war":[],"mob":{"st":2,"t0":0,"tg":{},"tk":{}}}}}
            """);
        var country = (JsObject)state.Nations[Tag]!;
        Military.AiMobilize(state, country);
        Assert.Equal(3.0, ((JsObject)country["mob"]!)["st"]);
        var waiting = State.FromCore("""
            {"t":2,"armies":[],"prov":{},
             "c":{"TST":{"tag":"TST","war":[],"mob":{"st":2,"t0":1,"tg":{},"tk":{}}}}}
            """);
        var idle = (JsObject)waiting.Nations[Tag]!;
        Military.AiMobilize(waiting, idle);
        Assert.Equal(2.0, ((JsObject)idle["mob"]!)["st"]);
    }

    [Fact]
    public void AiMobilizeIgnoresDemobilizingStatus()
    {
        var state = State.FromCore("""
            {"t":0,"armies":[],"prov":{},
             "c":{"TST":{"tag":"TST","war":[1],"mob":{"st":3,"t0":0,"tg":{},"tk":{}}}}}
            """);
        var country = (JsObject)state.Nations[Tag]!;
        Military.AiMobilize(state, country);
        Assert.Equal(3.0, ((JsObject)country["mob"]!)["st"]);
        Assert.False(country.ContainsKey("mobT"));
    }

    [Fact]
    public void AiMobilizeOrdersMobilizationAgainstStrongerFoe()
    {
        var state = State.FromCore("""
            {"t":0,"msgs":[],"price":{"arms":2,"clothes":1},
             "armies":[{"id":1,"o":"OTH","loc":"IRE","path":[],
               "u":[{"k":"inf","str":.7,"org":.5}]}],
             "wars":[{"id":1,"att":["TST"],"def":["OTH"]}],
             "prov":{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0,
             "pops":[{"t":"FAR","n":150},{"t":"LAB","n":50}]}},
             "c":{"TST":{"tag":"TST","n":"Testland","tech":{},"tr":100,"war":[1]},
                  "OTH":{"tag":"OTH","n":"Otherland","tech":{},"alive":true}}}
            """);
        var country = (JsObject)state.Nations[Tag]!;
        Military.AiMobilize(state, country);
        var mob = (JsObject)country["mob"]!;
        Assert.Equal(1.0, mob["st"]);
        Assert.Equal(88.0, country["tr"]);
    }
}
