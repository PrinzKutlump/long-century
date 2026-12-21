#nullable enable
using System.Collections.Generic;
using System;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD14c: historyDispatch, advice, publicProgramme, historicalRelations and financialPanic.</summary>
[Collection("Static event tables")]
public sealed class HistoryEngineTests : IDisposable
{
    // Dispatch and FinancialPanic add rows to the shared EVENTS table and handlers to Events.Handlers. Put them back
    // after each test, so later games (for example the native hash pins) do not fire test-only events.
    private readonly int _eventRows = Tables.List("EVENTS").Count;
    private readonly HashSet<string> _handlerIds = new(Events.Handlers.Keys);
    private readonly HashSet<string> _choiceIds = new(Events.EventChoiceBuilders.Keys);

    public void Dispose()
    {
        var rows = Tables.List("EVENTS");
        if (rows.Count > _eventRows) rows.RemoveRange(_eventRows, rows.Count - _eventRows);
        foreach (var id in Events.Handlers.Keys.Where(id => !_handlerIds.Contains(id)).ToList()) Events.Handlers.Remove(id);
        foreach (var id in Events.EventChoiceBuilders.Keys.Where(id => !_choiceIds.Contains(id)).ToList())
            Events.EventChoiceBuilders.Remove(id);
    }

    private static State MakeState(string tag, string other, int month = 768)
    {
        var template = """
        {"t":MONTH,"seed":1,"player":null,"price":{},"msgs":[],"log":[],"armies":[],"ev":{},"gp":[],"c":{
         "TAG":{"tag":"TAG","n":"Aland","alive":true,"ai":true,"cap":"P1","tr":100,"pres":10,"rp":5,
                "rel":{"OTHER":5},"stat":{"inc":10},"reforms":{"slavery":1},"tech":{},
                "acc":[],"war":[],"truce":{}},
         "OTHER":{"tag":"OTHER","n":"Bland","alive":true,"ai":true,"cap":"P2","tr":100,"pres":10,"rp":5,
                  "rel":{"TAG":5},"stat":{"inc":10},"reforms":{},"tech":{},
                  "acc":[],"war":[],"truce":{}}},
         "prov":{
          "P1":{"id":"P1","n":"One","o":"TAG","ctl":"TAG","core":["TAG"],"build":[],"pop":10,"f":"",
                "pops":[{"t":"LAB","c":"x","n":10,"lit":.5,"mil":5,"con":2,"cash":0,"inc":0,
                         "ld":1,"ed":.5,"xd":.1,"job":1,"id":{}}]},
          "P2":{"id":"P2","n":"Two","o":"OTHER","ctl":"OTHER","core":["OTHER"],"build":[],"pop":1,"f":""}}}
        """;
        var json = template.Replace("TAG", tag).Replace("OTHER", other)
            .Replace("MONTH", month.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return new State((JsObject)Canon.Parse(json)!);
    }

    [Theory]
    [InlineData("chartism", "GBR", "BEL", 28, "tr", 95.0)]
    [InlineData("belgianNeutrality", "GBR", "BEL", 39, "rel.BEL", 30.0)]
    [InlineData("tanzimatEdict", "OTT", "GBR", 46, "prog.tanzimat.momentum", 100.0)]
    [InlineData("opiumCrisis", "CHI", "GBR", 41, "rel.GBR", -25.0)]
    [InlineData("oregon", "USA", "GBR", 125, "rel.GBR", 35.0)]
    [InlineData("cornLawsDispatch", "GBR", "BEL", 125, "tariff", .05)]
    [InlineData("sonderbund", "SWI", "FRA", 142, "pres", 13.0)]
    [InlineData("secondRepublic", "FRA", "SWI", 145, "gov", "dem")]
    [InlineData("californiaGold", "USA", "GBR", 156, "tr", 90.0)]
    [InlineData("perry", "JAP", "USA", 210, "rp", 65.0)]
    public void EarlyDecisionsRegisterAndRun(string id, string tag, string other, int month, string effect, object expected)
    {
        var state = MakeState(tag, other, month);
        var country = Helpers.C(state, tag)!;
        Helpers.P(state, "P1")!["n"] = "California";
        country["prog"] = Canon.Parse("""
            {"tanzimat":{"phase":0,"done":false,"momentum":96,"support":{"bureaucrats":0}}}
            """);

        var row = Assert.Single(Tables.List("EVENTS").OfType<JsObject>(), row => Equals(row.Get("id"), id));
        Assert.Equal((double)month, row.Get("date"));
        var handler = Events.Handlers[id];
        Assert.Equal(new[] { tag }, handler.Who!(state));
        Assert.True(handler.Condition!(state));
        Assert.Equal(2, ((List<object?>)Events.EventChoiceBuilders[id](state)!["opts"]!).Count);

        handler.Run(state);

        object? actual = country;
        foreach (var field in effect.Split('.'))
            actual = ((JsObject)actual!).Get(field);
        Assert.Equal(expected, actual);
        if (id == "cornLawsDispatch")
            Assert.False(handler.Condition(state));
    }

    [Theory]
    [InlineData("perryReturn", "JAP", "USA", 217, "pres", 8.0)]
    [InlineData("kansasNebraska", "USA", "GBR", 220, "mil", 5.6)]
    [InlineData("serfEmancipation", "RUS", "GBR", 302, "farmCap", 110.0)]
    [InlineData("selfStrengthening", "CHI", "GBR", 307, "rp", 165.0)]
    [InlineData("ausgleich", "AUS", "GBR", 373, "mil", 4.0)]
    [InlineData("iwakura", "JAP", "USA", 431, "rp", 185.0)]
    [InlineData("parisCommune", "FRA", "PRU", 422, "tr", 90.0)]
    [InlineData("ottomanDebt", "OTT", "GBR", 477, "pres", 13.0)]
    [InlineData("ottomanConstitution", "OTT", "GBR", 491, "gov", "const")]
    [InlineData("egyptDebt", "EGY", "FRA", 484, "pres", 7.0)]
    [InlineData("suezShares", "GBR", "EGY", 478, "tr", 70.0)]
    public void MidCenturyDecisionsRegisterAndRun(string id, string tag, string other, int month, string effect, object expected)
    {
        var state = MakeState(tag, other, month);
        var country = Helpers.C(state, tag)!;
        var province = Helpers.P(state, "P1")!;
        var pop = (JsObject)((List<object?>)province["pops"]!)[0]!;
        var handler = Events.Handlers[id];
        if (id is "perryReturn" or "ausgleich" or "ottomanDebt" or "suezShares")
            Assert.False(handler.Condition!(state));

        state.G["perryRefused"] = true;
        state.G["gwDone"] = new JsObject { ["suez"] = true };
        country["gov"] = id == "parisCommune" ? "dem" : "abs";
        country["debt"] = 31.0;
        province["farmCap"] = 100.0;
        pop["c"] = "hungarian";
        pop["t"] = "FAR";

        var row = Assert.Single(Tables.List("EVENTS").OfType<JsObject>(), row => Equals(row.Get("id"), id));
        Assert.Equal((double)month, row.Get("date"));
        Assert.Equal(new[] { tag }, handler.Who!(state));
        Assert.True(handler.Condition!(state));
        Assert.Equal(2, ((List<object?>)Events.EventChoiceBuilders[id](state)!["opts"]!).Count);

        handler.Run(state);

        var actual = effect switch
        {
            "mil" => pop.Get(effect),
            "farmCap" => province.Get(effect),
            _ => country.Get(effect),
        };
        if (expected is double number)
            Assert.Equal(number, Js.Num(actual), 10);
        else
            Assert.Equal(expected, actual);

        if (id == "serfEmancipation")
        {
            Assert.Equal(3.0, pop.Get("mil"));
            Assert.False(handler.Condition(state));
        }
        if (id == "ausgleich")
            Assert.Contains("hungarian", (List<object?>)country["acc"]!);
        if (id is "egyptDebt" or "perryReturn")
            Assert.Equal(5.0 + (id == "egyptDebt" ? 20 : 25), ((JsObject)country["rel"]!).Get(other));
        if (id == "suezShares")
        {
            Assert.Equal(20.0, ((JsObject)country["rel"]!).Get(other));
            Assert.Equal(other, Helpers.P(state, "P2")!.Get("o"));
        }
    }

    [Fact]
    public void SuspendingOttomanPaymentsUsesVoluntaryDefault()
    {
        var state = MakeState("OTT", "GBR", 477);
        var country = Helpers.C(state, "OTT")!;
        country["debt"] = 100.0;
        var card = Events.EventChoiceBuilders["ottomanDebt"](state)!;
        var suspend = (JsObject)((List<object?>)card["opts"]!)[1]!;

        ((Action)suspend["run"]!)();

        Assert.Equal(0.0, country.Get("debt"));
        Assert.Equal(597.0, country.Get("noBorrow"));
        Assert.Equal(0.0, country.Get("pres"));
    }

    [Theory]
    [InlineData("brazilAbolition", "BRA", "GBR", 628, "slavery", 2.0)]
    [InlineData("brazilRepublic", "BRA", "GBR", 646, "gov", "dem")]
    [InlineData("dreyfus", "FRA", "GBR", 707, "tr", 95.0)]
    [InlineData("adwa", "ETH", "SAR", 722, "pres", 16.0)]
    [InlineData("fashoda", "FRA", "GBR", 752, "pres", 8.0)]
    [InlineData("russian1905", "RUS", "GBR", 837, "gov", "const")]
    [InlineData("persianConstitution", "PER", "GBR", 847, "gov", "const")]
    [InlineData("youngTurks", "OTT", "GBR", 870, "gov", "const")]
    [InlineData("mexicanRevolution", "MEX", "GBR", 898, "vote", 1.0)]
    [InlineData("xinhai", "CHI", "GBR", 909, "gov", "dem")]
    [InlineData("texasAdmission", "USA", "TEX", 110, "owner", "USA")]
    public void LateDecisionsRegisterAndRun(string id, string tag, string other, int month, string effect, object expected)
    {
        var state = MakeState(tag, other, month);
        var country = Helpers.C(state, tag)!;
        var neighbour = Helpers.C(state, other)!;
        var handler = Events.Handlers[id];
        country["gov"] = "abs";
        if (id is "adwa" or "texasAdmission")
            Assert.False(handler.Condition!(state));

        if (id == "adwa")
        {
            neighbour["formed"] = "ITA";
            state.G["regionalChoices"] = new JsObject { ["wichale"] = "signed" };
        }
        if (id == "fashoda")
        {
            country["war"] = new List<object?> { 1.0 };
            neighbour["war"] = new List<object?> { 1.0 };
            Assert.False(handler.Condition!(state));
            ((List<object?>)neighbour["war"]!).Clear();
        }

        if (id == "texasAdmission")
        {
            var province = Helpers.P(state, "P2")!;
            province["id"] = "TEX";
            province["build"] = new List<object?>();
            state.Prov.Remove("P2");
            state.Prov["TEX"] = province;
            neighbour["cap"] = "TEX";
            state.RebuildPList();
        }

        var row = Assert.Single(Tables.List("EVENTS").OfType<JsObject>(), row => Equals(row.Get("id"), id));
        Assert.Equal((double)month, row.Get("date"));
        Assert.Equal(new[] { tag }, handler.Who!(state));
        Assert.True(handler.Condition!(state));
        Assert.Equal(2, ((List<object?>)Events.EventChoiceBuilders[id](state)!["opts"]!).Count);

        handler.Run(state);

        var actual = effect switch
        {
            "slavery" or "vote" => ((JsObject)country["reforms"]!).Get(effect),
            "owner" => Helpers.P(state, "TEX")!.Get("o"),
            _ => country.Get(effect),
        };
        Assert.Equal(expected, actual);
        if (id == "fashoda")
            Assert.Equal(30.0, ((JsObject)country["rel"]!).Get("GBR"));
        if (id == "texasAdmission")
        {
            Assert.Equal(false, neighbour.Get("alive"));
            Assert.False(handler.Condition(state));
        }
    }

    [Theory]
    [InlineData("mexicanSettlement", "USA", "MEX", 124, 0)]
    [InlineData("reconstruction", "USA", "GBR", 351, 0)]
    [InlineData("korea1894", "JAP", "CHI", 702, 0)]
    [InlineData("hague1899", "RUS", "GBR", 760, 0)]
    [InlineData("norway1905", "SWE", "GBR", 833, 0)]
    [InlineData("tripoli1911", "OTT", "SAR", 908, 1)]
    [InlineData("july1914", "AUS", "SER", 942, 1)]
    [InlineData("suffrage", "GBR", "FRA", 985, 0)]
    public void FinalDecisionsRegisterAndApplyTheirEffects(string id, string tag, string other, int month, int option)
    {
        var state = MakeState(tag, other, month);
        var country = Helpers.C(state, tag)!;
        var neighbour = Helpers.C(state, other)!;
        var reforms = (JsObject)country["reforms"]!;
        reforms["vote"] = 2.0;
        state.G["wars"] = new List<object?>();
        country["ally"] = new List<object?>();
        neighbour["ally"] = new List<object?>();
        var handler = Events.Handlers[id];

        switch (id)
        {
            case "mexicanSettlement":
                Assert.False(handler.Condition!(state));
                MoveTestProvince(state, "P1", "TEX");
                MoveTestProvince(state, "P2", "SFO");
                country["cap"] = "TEX";
                neighbour["cap"] = "SFO";
                break;
            case "reconstruction":
                Assert.False(handler.Condition!(state));
                MoveTestProvince(state, "P1", "RIC");
                country["cap"] = "RIC";
                ((JsObject)state.G["ev"]!)["civilwar"] = 1.0;
                reforms["slavery"] = 2.0;
                break;
            case "korea1894":
                Assert.False(handler.Condition!(state));
                state.Nations["KOR"] = new JsObject { ["tag"] = "KOR", ["alive"] = true, ["rel"] = new JsObject() };
                break;
            case "norway1905":
            case "tripoli1911":
                Assert.False(handler.Condition!(state));
                neighbour["formed"] = "ITA";
                var provinceId = id == "norway1905" ? "NOR" : "TRP";
                var province = MoveTestProvince(state, "P2", provinceId);
                province["o"] = tag;
                province["ctl"] = tag;
                break;
        }

        var row = Assert.Single(Tables.List("EVENTS").OfType<JsObject>(), row => Equals(row.Get("id"), id));
        Assert.Equal((double)month, row.Get("date"));
        if (id == "reconstruction")
            Assert.Equal((double)month + 120, row.Get("until"));
        if (id == "july1914")
            Assert.Equal((double)month + 11, row.Get("until"));
        Assert.Equal(new[] { tag }, handler.Who!(state));
        Assert.True(handler.Condition!(state));
        var options = (List<object?>)Events.EventChoiceBuilders[id](state)!["opts"]!;
        Assert.Equal(2, options.Count);

        ((Action)((JsObject)options[option]!)["run"]!)();

        switch (id)
        {
            case "mexicanSettlement":
                var war = (JsObject)Assert.Single((List<object?>)state.G["wars"]!)!;
                Assert.Equal("SFO", ((JsObject)war["goal"]!).Get("prov"));
                Assert.Equal(new object?[] { "MEX" }, (List<object?>)war["def"]!);
                break;
            case "reconstruction":
                var richmond = Helpers.P(state, "RIC")!;
                Assert.Equal(4.0, ((JsObject)((List<object?>)richmond["pops"]!)[0]!).Get("mil"));
                Assert.Equal(80.0, country.Get("tr"));
                break;
            case "korea1894":
                Assert.Equal(-25.0, ((JsObject)country["rel"]!).Get("CHI"));
                Assert.Equal(15.0, ((JsObject)country["rel"]!).Get("KOR"));
                break;
            case "hague1899":
                Assert.Equal(15.0, country.Get("pres"));
                Assert.Equal(95.0, country.Get("tr"));
                break;
            case "norway1905":
                Assert.True(Events.Alive(state, "NOR"));
                Assert.Equal("const", Helpers.C(state, "NOR")!.Get("gov"));
                Assert.Equal("NOR", Helpers.P(state, "NOR")!.Get("o"));
                break;
            case "tripoli1911":
                Assert.Equal("SAR", Helpers.P(state, "TRP")!.Get("o"));
                break;
            case "july1914":
                var julyWar = (JsObject)Assert.Single((List<object?>)state.G["wars"]!)!;
                var july = (JsObject)julyWar["july"]!;
                Assert.Equal(false, july.Get("general"));
                Assert.Empty((JsObject)july["answers"]!);
                Assert.Equal(new[] { "AUS", "SER" }, ((JsObject)july["wear"]!).Keys);
                break;
            case "suffrage":
                Assert.Equal(3.0, reforms.Get("vote"));
                Assert.False(handler.Condition(state));
                break;
        }
    }

    private static JsObject MoveTestProvince(State state, string from, string to)
    {
        var province = Helpers.P(state, from)!;
        state.Prov.Remove(from);
        state.Prov[to] = province;
        province["id"] = to;
        province["build"] = new List<object?>();
        state.RebuildPList();
        return province;
    }

    [Theory]
    [InlineData("panic1837", 16, 12, .18, false)]
    [InlineData("panic1857", 259, 10, .16, true)]
    [InlineData("panic1873", 452, 18, .24, true)]
    [InlineData("panic1893", 688, 14, .22, false)]
    [InlineData("panic1907", 861, 8, .20, false)]
    [InlineData("crash1929", 1125, 30, .34, true)]
    public void FinancialPanicRowsPreserveOrderAndApplyRelief(string id, int month, int duration, double rate, bool worldwide)
    {
        var state = MakeState("USA", "GBR", month);
        var rows = Tables.List("EVENTS");
        var panic = Assert.Single(rows.OfType<JsObject>(), row => Equals(row.Get("id"), id));
        var relief = Assert.Single(rows.OfType<JsObject>(), row => Equals(row.Get("id"), id + "Relief"));
        Assert.Equal(rows.IndexOf(panic) + 1, rows.IndexOf(relief));
        Assert.Equal((double)month, panic.Get("date"));
        Assert.Equal((double)(month + 11), panic.Get("until"));
        Assert.Equal((double)(month + duration - 1), relief.Get("until"));

        var reliefHandler = Events.Handlers[id + "Relief"];
        Assert.False(reliefHandler.Condition!(state));
        Events.Handlers[id].Run(state);

        var shock = (JsObject)state.G["creditShock"]!;
        Assert.Equal((double)(month + duration), shock.Get("until"));
        Assert.Equal(rate, shock.Get("rate"));
        Assert.Equal(worldwide, shock.Get("worldwide"));
        Assert.True(reliefHandler.Condition(state));

        reliefHandler.Run(state);
        var country = Helpers.C(state, "USA")!;
        Assert.Equal(90.0, country.Get("tr"));
        Assert.Equal((double)(month + duration), country.Get("creditRelief"));
    }

    [Fact]
    public void SterlingRequiresAnActiveWorldwideShock()
    {
        var state = MakeState("GBR", "USA", 1148);
        var shock = new JsObject { ["until"] = 1149.0, ["worldwide"] = false };
        state.G["creditShock"] = shock;
        var handler = Events.Handlers["gold1931"];
        Assert.False(handler.Condition!(state));
        shock["worldwide"] = true;
        Assert.True(handler.Condition(state));

        handler.Run(state);

        var country = Helpers.C(state, "GBR")!;
        Assert.Equal(90.0, country.Get("tr"));
        Assert.Equal(1149.0, country.Get("creditRelief"));
        state.G["t"] = 1149.0;
        Assert.False(handler.Condition(state));
    }

    [Fact]
    public void NewDealRequiresTheCrashAndReducesCapitalMilitancy()
    {
        var state = MakeState("USA", "GBR", 1166);
        var handler = Events.Handlers["newDeal"];
        Assert.False(handler.Condition!(state));
        ((JsObject)state.G["ev"]!)["crash1929"] = 1125.0;
        Assert.True(handler.Condition(state));

        handler.Run(state);

        Assert.Equal(80.0, Helpers.C(state, "USA")!.Get("tr"));
        Assert.Equal(3.5, ((JsObject)((List<object?>)Helpers.P(state, "P1")!["pops"]!)[0]!).Get("mil"));
    }

    [Theory]
    [InlineData("zollverein", "PRU", "SAX", 0)]
    [InlineData("polish1863", "RUS", "PRU", 324)]
    [InlineData("meijiChoice", "JAP", "GBR", 384)]
    [InlineData("congoReform", "BEL", "GBR", 874)]
    [InlineData("washingtonNaval", "JAP", "USA", 1033)]
    public void PoliticalDispatchesApplyTheirReferenceEffects(string id, string tag, string other, int month)
    {
        var state = MakeState(tag, other, month);
        var country = Helpers.C(state, tag)!;
        var neighbour = Helpers.C(state, other)!;
        var province = Helpers.P(state, "P1")!;
        var pop = (JsObject)((List<object?>)province["pops"]!)[0]!;
        var row = Assert.Single(Tables.List("EVENTS").OfType<JsObject>(), row => Equals(row.Get("id"), id));
        Assert.Equal((double)month, row.Get("date"));
        var handler = Events.Handlers[id];

        switch (id)
        {
            case "zollverein":
                neighbour["cul"] = "german";
                break;
            case "polish1863":
                Assert.False(handler.Condition!(state));
                MoveTestProvince(state, "P1", "WAR");
                country["cap"] = "WAR";
                pop["c"] = "polish";
                break;
            case "congoReform":
                Assert.False(handler.Condition!(state));
                province["n"] = "Upper Congo";
                break;
            case "washingtonNaval":
                Assert.False(handler.Condition!(state));
                country["civ"] = true;
                state.Nations["GBR"] = new JsObject
                {
                    ["tag"] = "GBR", ["alive"] = true, ["rel"] = new JsObject(),
                };
                break;
        }

        Assert.True(handler.Condition!(state));
        handler.Run(state);

        switch (id)
        {
            case "zollverein":
                Assert.Equal(30.0, ((JsObject)neighbour["inf"]!).Get(tag));
                Assert.Equal(25.0, ((JsObject)neighbour["rel"]!).Get(tag));
                Assert.False(handler.Condition(state));
                break;
            case "polish1863":
                Assert.Equal(90.0, country.Get("tr"));
                Assert.Equal(4.0, pop.Get("mil"));
                break;
            case "meijiChoice":
                Assert.Equal("const", country.Get("gov"));
                Assert.Equal(30.0, country.Get("modern"));
                Assert.False(handler.Condition(state));
                break;
            case "congoReform":
                Assert.Equal(80.0, country.Get("tr"));
                Assert.Equal(4.0, pop.Get("mil"));
                break;
            case "washingtonNaval":
                Assert.Equal(20.0, ((JsObject)country["rel"]!).Get("USA"));
                Assert.Equal(15.0, ((JsObject)country["rel"]!).Get("GBR"));
                break;
        }
    }

    [Fact]
    public void HistoricalInfluenzaSetsTheTwelveMonthWindow()
    {
        var state = MakeState("GBR", "USA", 992);
        var row = Assert.Single(Tables.List("EVENTS").OfType<JsObject>(), row => Equals(row.Get("id"), "influenza1918"));
        Assert.Equal(992.0, row.Get("date"));

        Events.Handlers["influenza1918"].Run(state);

        Assert.Equal(1004.0, state.G.Get("influenzaUntil"));
    }

    [Fact]
    public void RefusingPerryRecordsTheFollowUpAndUpdatesBothCountries()
    {
        var state = MakeState("JAP", "USA", 210);
        var card = Events.EventChoiceBuilders["perry"](state)!;
        var refuse = (JsObject)((List<object?>)card["opts"]!)[1]!;

        ((Action)refuse["run"]!)();

        Assert.Equal(true, state.G.Get("perryRefused"));
        Assert.Equal(-20.0, ((JsObject)Helpers.C(state, "JAP")!["rel"]!).Get("USA"));
        Assert.Equal(-20.0, ((JsObject)Helpers.C(state, "USA")!["rel"]!).Get("JAP"));
    }

    [Fact]
    public void DispatchRunsTheDefaultOption()
    {
        var state = MakeState("T1", "O1");
        History.Dispatch(state, "testdec1", 1900, 1, "T1", "Test Decision", "Situation", "Hist",
            new[]
            {
                new History.DispatchOption("A", "do A", (_, country) => country["pres"] = Js.Num(country.Get("pres")) + 5),
                new History.DispatchOption("B", "do B", (_, country) => country["pres"] = Js.Num(country.Get("pres")) - 5),
            });
        Assert.True(Events.Handlers.ContainsKey("testdec1"));
        Events.EventsMonth(state);
        Assert.Equal(15.0, Js.Num(Helpers.C(state, "T1")!.Get("pres")));
        Assert.Equal(768.0, Js.Num(((JsObject)state.G["ev"]!).Get("testdec1")));
        Assert.Contains("Test Decision: A.", Js.Str(((JsObject)((List<object?>)state.G["msgs"]!)[0]!).Get("txt")));
    }

    [Fact]
    public void AdvicePicksItsOptionAndWritesTheReason()
    {
        var state = MakeState("T2", "O2");
        History.AdviceById["testadv2"] = (_, _) => new History.Advice(1, "wisdom from the cabinet");
        History.Dispatch(state, "testadv2", 1900, 1, "T2", "Advised", "Situation", "Hist",
            new[]
            {
                new History.DispatchOption("A", "do A", (_, country) => country["pres"] = Js.Num(country.Get("pres")) + 5),
                new History.DispatchOption("B", "do B", (_, country) => country["tr"] = Js.Num(country.Get("tr")) - 40),
            });
        Events.EventsMonth(state);
        Assert.Equal(60.0, Js.Num(Helpers.C(state, "T2")!.Get("tr")));
        Assert.Equal(10.0, Js.Num(Helpers.C(state, "T2")!.Get("pres")));
        Assert.Contains("wisdom from the cabinet",
            Js.Str(((JsObject)((List<object?>)state.G["log"]!)[0]!).Get("txt")));
    }

    [Fact]
    public void EligibilityCanWithholdTheEvent()
    {
        var state = MakeState("T3", "O3");
        History.Dispatch(state, "testdec3", 1900, 1, "T3", "Blocked", "Situation", "Hist",
            new[] { new History.DispatchOption("A", "do A", (_, country) => country["pres"] = 99.0) },
            (_, _) => false);
        Events.EventsMonth(state);
        Assert.Equal(10.0, Js.Num(Helpers.C(state, "T3")!.Get("pres")));
        Assert.False(Js.Truthy(((JsObject)state.G["ev"]!).Get("testdec3")));
    }

    [Fact]
    public void PublicProgrammeSpendsRevenueAndStirsTheCapital()
    {
        var state = MakeState("T4", "O4");
        var country = Helpers.C(state, "T4")!;
        History.PublicProgramme(2, 3, 4, 1)(state, country);
        Assert.Equal(80.0, Js.Num(country.Get("tr")));
        Assert.Equal(13.0, Js.Num(country.Get("pres")));
        Assert.Equal(9.0, Js.Num(country.Get("rp")));
        var group = (JsObject)((List<object?>)Helpers.P(state, "P1")!["pops"]!)[0]!;
        Assert.Equal(6.0, Js.Num(group.Get("mil")));
    }

    [Fact]
    public void HistoricalRelationsMoveBothSidesAndClamp()
    {
        var state = MakeState("T5", "O5");
        var country = Helpers.C(state, "T5")!;
        History.HistoricalRelations("O5", 10)(state, country);
        Assert.Equal(15.0, Js.Num(((JsObject)country["rel"]!).Get("O5")));
        Assert.Equal(15.0, Js.Num(((JsObject)Helpers.C(state, "O5")!["rel"]!).Get("T5")));
        History.HistoricalRelations("O5", 300)(state, country);
        Assert.Equal(200.0, Js.Num(((JsObject)country["rel"]!).Get("O5")));
        Assert.Equal(200.0, Js.Num(((JsObject)Helpers.C(state, "O5")!["rel"]!).Get("T5")));
    }

    [Fact]
    public void FinancialPanicRaisesTheShockAndItsReliefDecision()
    {
        var state = MakeState("USA", "O6", 780);
        History.FinancialPanic(state, "panic6", 1901, 1, "Panic", "Hist", 6, .5, true);
        Assert.True(Events.Handlers.ContainsKey("panic6"));
        Assert.True(Events.Handlers.ContainsKey("panic6Relief"));
        Events.EventsMonth(state);
        var shock = (JsObject)state.G["creditShock"]!;
        Assert.Equal(786.0, Js.Num(shock.Get("until")));
        Assert.Equal(.5, Js.Num(shock.Get("rate")), 10);
        Assert.True(Js.Truthy(shock.Get("worldwide")));
        Assert.Equal(786.0, Js.Num(Helpers.C(state, "USA")!.Get("creditRelief")));
        Assert.Equal(90.0, Js.Num(Helpers.C(state, "USA")!.Get("tr")));
    }
}
