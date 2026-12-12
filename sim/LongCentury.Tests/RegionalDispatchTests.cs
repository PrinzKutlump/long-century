#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

[Collection("Static event tables")]
public sealed class RegionalDispatchTests
{
    [Theory]
    [InlineData("punjabTrade", 122, "0", "talk", 20, 10, .08)]
    [InlineData("punjabTrade", 122, "1", "hold", -20, 12, .08)]
    [InlineData("punjab1849", 158, "0", "talk", 20, 10, 0)]
    [InlineData("punjab1849", 158, "1", "talk", -20, 10, .08)]
    public void PunjabChoicesApplyThroughTheEventLoop(string id, int month, string option, string branch,
        int relations, int prestige, double tariff)
    {
        var state = new State((JsObject)Canon.Parse("""
            {"t":122,"player":"PUN","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
             "c":{"GBR":{"tag":"GBR","n":"Britain","alive":true,"ai":true,"rel":{}},
                  "PUN":{"tag":"PUN","n":"Punjab","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":100,"tariff":0.08}},
             "prov":{"LAH":{"id":"LAH","o":"PUN","ctl":"PUN","pops":[]}}}
            """)!);
        state.G["t"] = (double)month;
        var rows = Tables.List("EVENTS").OfType<JsObject>().ToList();
        var row = Assert.Single(rows, value => Equals(value.Get("id"), id));
        Assert.Equal((double)month, row.Get("date"));
        var seen = (JsObject)state.G["ev"]!;
        foreach (var other in rows.Where(other => !ReferenceEquals(other, row)))
            seen[Js.Str(other.Get("id"))] = true;
        var handler = Events.Handlers[id];
        if (id == "punjab1849")
        {
            state.G["regionalChoices"] = new JsObject { ["lahore"] = "hold" };
            Assert.False(handler.Condition!(state));
            ((JsObject)state.G["regionalChoices"]!)["lahore"] = "talk";
        }
        Assert.True(handler.Condition!(state));

        Events.EventsMonth(state);
        Assert.Equal(id, Assert.IsType<JsObject>(state.G["card"]).Get("id"));
        Assert.NotNull(Events.CardChoose(state, option));

        var punjab = Helpers.C(state, "PUN")!;
        var company = Helpers.C(state, "GBR")!;
        Assert.Equal((double)relations, ((JsObject)punjab["rel"]!).Get("GBR"));
        Assert.Equal((double)relations, ((JsObject)company["rel"]!).Get("PUN"));
        Assert.Equal((double)prestige, punjab.Get("pres"));
        Assert.Equal(tariff, punjab.Get("tariff"));
        Assert.Equal(branch, ((JsObject)state.G["regionalChoices"]!).Get("lahore"));
    }

    private const string EthBase = """
        {"t":0,"player":"ETH","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"ETH":{"tag":"ETH","n":"Ethiopia","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":1000,"stat":{"inc":10}},
              "SAR":{"tag":"SAR","n":"Sardinia","alive":true,"ai":true,"formed":"ITA","rel":{}},
              "FRA":{"tag":"FRA","n":"France","alive":true,"ai":true,"rel":{}}},
         "prov":{}}
        """;

    private const string BrazilBase = """
        {"t":0,"player":"BRA","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"BRA":{"tag":"BRA","n":"Brazil","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":100000,
              "stat":{"inc":10},"cap":"P1","reforms":{"slavery":2}}},
         "prov":{"P1":{"id":"P1","n":"Rio","o":"BRA","ctl":"BRA","col":1,"pop":5000,"build":[],"pops":[]}}}
        """;

    private const string SiamBase = """
        {"t":0,"player":"SIA","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"SIA":{"tag":"SIA","n":"Siam","alive":true,"ai":false,"rel":{},"tariff":0.2,"pres":10,"rp":0,"tr":1000,
              "war":[],"stat":{"inc":10}},
              "GBR":{"tag":"GBR","n":"Britain","alive":true,"ai":true,"rel":{},"war":[]},
              "FRA":{"tag":"FRA","n":"France","alive":true,"ai":true,"rel":{},"war":[]},
              "USA":{"tag":"USA","n":"America","alive":true,"ai":true,"rel":{},"war":[]}},
         "prov":{"BKK":{"id":"BKK","o":"SIA"}}}
        """;

    private const string ChileBase = """
        {"t":0,"player":"CHL","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"CHL":{"tag":"CHL","n":"Chile","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":1000,
              "war":[],"stat":{"inc":10}},
              "BOL":{"tag":"BOL","n":"Bolivia","alive":true,"ai":true,"rel":{},"war":[]},
              "PEU":{"tag":"PEU","n":"Peru","alive":true,"ai":true,"rel":{},"war":[]}},
         "prov":{"SCL":{"id":"SCL","o":"CHL"}}}
        """;

    private const string IndiaBase = """
        {"t":0,"player":"GBR","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"GBR":{"tag":"GBR","n":"Britain","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":1000,
              "civ":1,"cap":"LON","tech":{"rail1":true},"stat":{"inc":10}},
              "PUN":{"tag":"PUN","n":"Punjab","alive":true,"ai":true,"rel":{}}},
         "prov":{"LON":{"id":"LON","o":"GBR","ctl":"GBR","col":1,"build":[],"pops":[]},
                 "DEL":{"id":"DEL","o":"GBR","ctl":"GBR","col":1,"build":[],"pops":[{"n":1000,"mil":2},{"n":500,"mil":1}]},
                 "BOM":{"id":"BOM","o":"GBR","ctl":"GBR","col":1,"rail":0,"build":[],"pops":[{"n":1000,"mil":2}]}}}
        """;

    private const string PunjabIndependentBase = """
        {"t":0,"player":"PUN","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"PUN":{"tag":"PUN","n":"Punjab","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":100},
              "GBR":{"tag":"GBR","n":"Britain","alive":true,"ai":true,"rel":{}}},
         "prov":{"LAH":{"id":"LAH","o":"PUN","ctl":"PUN","col":1,"build":[],"pops":[]}}}
        """;

    private static State DispatchState(string json, string id, double month)
    {
        var state = new State((JsObject)Canon.Parse(json)!);
        state.G["t"] = month;
        var rows = Tables.List("EVENTS").OfType<JsObject>().ToList();
        var row = Assert.Single(rows, value => Equals(value.Get("id"), id));
        Assert.Equal(month, row.Get("date"));
        var seen = (JsObject)state.G["ev"]!;
        foreach (var other in rows.Where(other => !ReferenceEquals(other, row)))
            seen[Js.Str(other.Get("id"))] = true;
        return state;
    }

    private static void Choose(State state, string id, string option)
    {
        Assert.True(Events.Handlers[id].Condition!(state));
        Events.EventsMonth(state);
        Assert.Equal(id, Assert.IsType<JsObject>(state.G["card"]).Get("id"));
        Assert.NotNull(Events.CardChoose(state, option));
    }

    [Theory]
    [InlineData("0", "signed", 20.0)]
    [InlineData("1", "unsigned", -5.0)]
    public void WichaleTreatyChoices(string option, string branch, double change)
    {
        var state = DispatchState(EthBase, "wichale", 640);
        Choose(state, "wichale", option);
        Assert.Equal(change, Js.Num(((JsObject)Helpers.C(state, "ETH")!["rel"]!).Get("SAR")));
        Assert.Equal(change, Js.Num(((JsObject)Helpers.C(state, "SAR")!["rel"]!).Get("ETH")));
        Assert.Equal(branch, Js.Str(((JsObject)state.G["regionalChoices"]!).Get("wichale")));
    }

    [Theory]
    [InlineData("0", -30.0, 4.0)]
    [InlineData("1", 10.0, 0.0)]
    public void WichaleDisputeChoices(string option, double change, double prestige)
    {
        var state = DispatchState(EthBase, "wichaleDenounced", 685);
        state.G["regionalChoices"] = new JsObject { ["wichale"] = "signed" };
        Choose(state, "wichaleDenounced", option);
        Assert.Equal(change, Js.Num(((JsObject)Helpers.C(state, "ETH")!["rel"]!).Get("SAR")));
        Assert.Equal(10.0 + prestige, Js.Num(Helpers.C(state, "ETH")!.Get("pres")));
    }

    [Theory]
    [InlineData("0", 10.0, 4.0)]
    [InlineData("1", 0.0, 0.0)]
    public void WichaleUnsignedChoices(string option, double change, double prestige)
    {
        var state = DispatchState(EthBase, "wichaleUnsigned", 685);
        state.G["regionalChoices"] = new JsObject { ["wichale"] = "unsigned" };
        Choose(state, "wichaleUnsigned", option);
        Assert.Equal(change, Js.Or0(((JsObject)Helpers.C(state, "ETH")!["rel"]!).Get("FRA")));
        Assert.Equal(10.0 + prestige, Js.Num(Helpers.C(state, "ETH")!.Get("pres")));
    }

    [Theory]
    [InlineData("0", 1)]
    [InlineData("1", 0)]
    public void BrazilTransitionQueuesASchool(string option, int builds)
    {
        var state = DispatchState(BrazilBase, "brazilTransition", 661);
        Choose(state, "brazilTransition", option);
        var province = Helpers.P(state, "P1")!;
        Assert.Equal(builds, ((List<object?>)province["build"]!).Count);
        if (builds > 0)
        {
            var project = (JsObject)((List<object?>)province["build"]!)[0]!;
            Assert.Equal("bld", Js.Str(project.Get("k")));
            Assert.Equal("school", Js.Str(project.Get("b")));
        }
    }

    [Theory]
    [InlineData("0", "open", .12, 25.0)]
    [InlineData("1", "declined", .2, -15.0)]
    public void BowringChoices(string option, string branch, double tariff, double relation)
    {
        var state = DispatchState(SiamBase, "bowring1855", 231);
        Choose(state, "bowring1855", option);
        var c = Helpers.C(state, "SIA")!;
        Assert.Equal(tariff, Js.Num(c.Get("tariff")), 9);
        Assert.Equal(relation, Js.Num(((JsObject)c["rel"]!).Get("GBR")));
        Assert.Equal(branch, Js.Str(((JsObject)state.G["regionalChoices"]!).Get("bowring")));
    }

    [Theory]
    [InlineData("0", 20.0, 40.0)]
    [InlineData("1", 0.0, 0.0)]
    public void Siam1856Choices(string option, double americanRelation, double research)
    {
        var state = DispatchState(SiamBase, "siam1856", 244);
        state.G["regionalChoices"] = new JsObject { ["bowring"] = "open" };
        Choose(state, "siam1856", option);
        var c = Helpers.C(state, "SIA")!;
        Assert.Equal(americanRelation, Js.Or0(((JsObject)c["rel"]!).Get("USA")));
        Assert.Equal(research, Js.Num(c.Get("rp")));
    }

    [Theory]
    [InlineData("0", "mediation", 20.0, 10.0)]
    [InlineData("1", "bilateral", 20.0, 7.0)]
    public void Siam1893Choices(string option, string branch, double relation, double prestige)
    {
        var state = DispatchState(SiamBase, "siam1893", 690);
        Choose(state, "siam1893", option);
        var c = Helpers.C(state, "SIA")!;
        var other = option == "0" ? "GBR" : "FRA";
        Assert.Equal(branch, Js.Str(((JsObject)state.G["regionalChoices"]!).Get("mekong")));
        Assert.Equal(relation, Js.Num(((JsObject)c["rel"]!).Get(other)));
        Assert.Equal(prestige, Js.Num(c.Get("pres")));
    }

    [Theory]
    [InlineData("0", true, 10.0)]
    [InlineData("1", false, 20.0)]
    public void Siam1896Choices(string option, bool guaranteed, double britishRelation)
    {
        var state = DispatchState(SiamBase, "siam1896", 720);
        state.G["regionalChoices"] = new JsObject { ["mekong"] = "mediation" };
        var c = Helpers.C(state, "SIA")!;
        ((JsObject)c["rel"]!)["GBR"] = 10.0;
        Choose(state, "siam1896", option);
        Assert.Equal(britishRelation, Js.Num(((JsObject)c["rel"]!).Get("GBR")));
        Assert.Equal(10.0, Js.Num(((JsObject)c["rel"]!).Get("FRA")));
        var britain = Helpers.C(state, "GBR")!;
        if (guaranteed) Assert.Contains("SIA", (List<object?>)britain["guar"]!);
        else Assert.False(britain.Get("guar") is List<object?>);
    }

    [Theory]
    [InlineData("0", "talks", 20.0, 10.0)]
    [InlineData("1", "claims", -30.0, 12.0)]
    public void Pacific1879Choices(string option, string branch, double relation, double prestige)
    {
        var state = DispatchState(ChileBase, "pacific1879", 517);
        Choose(state, "pacific1879", option);
        var c = Helpers.C(state, "CHL")!;
        Assert.Equal(branch, Js.Str(((JsObject)state.G["regionalChoices"]!).Get("pacific")));
        Assert.Equal(relation, Js.Num(((JsObject)c["rel"]!).Get("BOL")));
        Assert.Equal(prestige, Js.Num(c.Get("pres")));
    }

    [Theory]
    [InlineData("0", 15.0, 15.0, 0.0)]
    [InlineData("1", 0.0, 0.0, 60.0)]
    public void Pacific1883Choices(string option, double peruRelation, double boliviaRelation, double research)
    {
        var state = DispatchState(ChileBase, "pacific1883", 573);
        state.G["regionalChoices"] = new JsObject { ["pacific"] = "talks" };
        Choose(state, "pacific1883", option);
        var c = Helpers.C(state, "CHL")!;
        Assert.Equal(peruRelation, Js.Or0(((JsObject)c["rel"]!).Get("PEU")));
        Assert.Equal(boliviaRelation, Js.Or0(((JsObject)c["rel"]!).Get("BOL")));
        Assert.Equal(research, Js.Num(c.Get("rp")));
    }

    [Theory]
    [InlineData("0", "rail", true)]
    [InlineData("1", "local", false)]
    public void BombayRailwayChoices(string option, string branch, bool railway)
    {
        var state = DispatchState(IndiaBase, "bombayRailway", 207);
        Choose(state, "bombayRailway", option);
        Assert.Equal(branch, Js.Str(((JsObject)state.G["regionalChoices"]!).Get("bombay")));
        var builds = (List<object?>)Helpers.P(state, "BOM")!["build"]!;
        Assert.Equal(railway ? 1 : 0, builds.Count);
        if (!railway) return;
        var project = (JsObject)builds[0]!;
        Assert.Equal("rail", Js.Str(project.Get("k")));
        Assert.True(Js.Truthy(project.Get("state")));
    }

    [Theory]
    [InlineData("0", 990.0, 1.0, 1.0)]
    [InlineData("1", 1000.0, 2.0, 2.0)]
    public void India1858Choices(string option, double treasury, double delhi, double bombay)
    {
        var state = DispatchState(IndiaBase, "india1858", 274);
        Choose(state, "india1858", option);
        Assert.Equal(treasury, Js.Num(Helpers.C(state, "GBR")!.Get("tr")));
        Assert.Equal(delhi, PopMilitancy(state, "DEL", 0));
        Assert.Equal(bombay, PopMilitancy(state, "BOM", 0));
    }

    [Fact]
    public void CrownDispatchGateFollowsTheBombayChoiceAndRailway()
    {
        var state = DispatchState(IndiaBase, "india1858Rail", 274);
        Assert.True(Events.Handlers["india1858"].Condition!(state));
        Assert.False(Events.Handlers["india1858Rail"].Condition!(state));
        state.G["regionalChoices"] = new JsObject { ["bombay"] = "local" };
        Assert.False(Events.Handlers["india1858Rail"].Condition!(state));
        ((JsObject)state.G["regionalChoices"]!)["bombay"] = "rail";
        Assert.False(Events.Handlers["india1858"].Condition!(state));
        Assert.False(Events.Handlers["india1858Rail"].Condition!(state));
        Helpers.P(state, "BOM")!["rail"] = 1.0;
        Assert.True(Events.Handlers["india1858Rail"].Condition!(state));
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("1", false)]
    public void India1858RailChoices(string option, bool depot)
    {
        var state = DispatchState(IndiaBase, "india1858Rail", 274);
        state.G["regionalChoices"] = new JsObject { ["bombay"] = "rail" };
        Helpers.P(state, "BOM")!["rail"] = 1.0;
        Choose(state, "india1858Rail", option);
        var builds = (List<object?>)Helpers.P(state, "BOM")!["build"]!;
        Assert.Equal(depot ? 1 : 0, builds.Count);
        if (!depot) return;
        var project = (JsObject)builds[0]!;
        Assert.Equal("bld", Js.Str(project.Get("k")));
        Assert.Equal("depot", Js.Str(project.Get("b")));
    }
    private const string PersiaBase = """
        {"t":0,"player":"PER","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"PER":{"tag":"PER","n":"Persia","alive":true,"ai":false,"gov":"const","rel":{},"pres":10,"rp":0,
              "tr":1000,"stat":{"inc":10},"cap":"P1","war":[]}},
         "prov":{"P1":{"id":"P1","n":"Tehran","o":"PER","pop":1000,"pops":[{"n":1000,"mil":5}]}}}
        """;

    private const string KoreaBase = """
        {"t":0,"player":"KOR","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"KOR":{"tag":"KOR","n":"Korea","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":1000,
              "stat":{"inc":10},"cap":"P1","war":[]},
              "JAP":{"tag":"JAP","n":"Japan","alive":true,"ai":true,"rel":{},"war":[]},
              "CHI":{"tag":"CHI","n":"China","alive":true,"ai":true,"rel":{},"war":[]}},
         "prov":{"P1":{"id":"P1","n":"Seoul","o":"KOR","pop":1000,"pops":[]}}}
        """;

    private const string JapanBase = """
        {"t":0,"player":"JAP","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"JAP":{"tag":"JAP","n":"Japan","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":1000,
              "stat":{"inc":10},"cap":"P1","war":[]}},
         "prov":{"P1":{"id":"P1","o":"JAP","c":"korean","pop":1000,"pops":[{"n":1000,"mil":5}]}}}
        """;

    private const string SaltBase = """
        {"t":0,"player":"GBR","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"GBR":{"tag":"GBR","n":"Britain","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":1000,
              "stat":{"inc":10},"war":[]}},
         "prov":{"DEL":{"id":"DEL","o":"GBR","ctl":"GBR","pop":1000,"pops":[{"n":1000,"mil":5}]},
                  "BOM":{"id":"BOM","o":"GBR","ctl":"GBR","pop":1000,"pops":[{"n":1000,"mil":5}]}}}
        """;

    private const string ChileClaimsBase = """
        {"t":0,"player":"CHL","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"CHL":{"tag":"CHL","n":"Chile","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":1000,
              "stat":{"inc":10},"war":[]}},
         "prov":{"SCL":{"id":"SCL","n":"Santiago","o":"CHL","ctl":"CHL","col":1,"pop":1000,"mine":"coal",
              "build":[],"pops":[]}}}
        """;

    private const string ChileDepressionBase = """
        {"t":0,"player":"CHL","ev":{},"msgs":[],"log":[],"armies":[],"wars":[],"gp":[],
         "c":{"CHL":{"tag":"CHL","n":"Chile","alive":true,"ai":false,"rel":{},"pres":10,"rp":0,"tr":1000,
              "stat":{"inc":10,"gdp":100},"exportValue":50,"war":[]}},
         "creditShock":{"worldwide":true,"until":1129},"prov":{}}
        """;

    [Theory]
    [InlineData("0", 1)]
    [InlineData("1", 0)]
    public void Punjab1849IndependentQueuesASchool(string option, int builds)
    {
        var state = DispatchState(PunjabIndependentBase, "punjab1849Independent", 158);
        state.G["regionalChoices"] = new JsObject { ["lahore"] = "talk" };
        Assert.False(Events.Handlers["punjab1849Independent"].Condition!(state));
        ((JsObject)state.G["regionalChoices"]!)["lahore"] = "hold";
        Choose(state, "punjab1849Independent", option);
        var build = (List<object?>)Helpers.P(state, "LAH")!["build"]!;
        Assert.Equal(builds, build.Count);
        if (builds > 0) Assert.Equal("school", Js.Str(((JsObject)build[0]!).Get("b")));
    }

    private static double PopMilitancy(State state, string id, int index) =>
        Js.Num(((JsObject)((List<object?>)Helpers.P(state, id)!["pops"]!)[index]!).Get("mil"));
    [Theory]
    [InlineData("0", 1)]
    [InlineData("1", 0)]
    public void PacificClaimsQueuesMineWorks(string option, int builds)
    {
        var state = DispatchState(ChileClaimsBase, "pacific1883Claims", 573);
        state.G["regionalChoices"] = new JsObject { ["pacific"] = "claims" };
        Choose(state, "pacific1883Claims", option);
        Assert.Equal(builds, ((List<object?>)Helpers.P(state, "SCL")!["build"]!).Count);
    }

    [Theory]
    [InlineData("0", 15.0, 995.0)]
    [InlineData("1", 0.0, 1000.0)]
    public void EthiopianMissionsChoices(string option, double relation, double treasury)
    {
        var state = DispatchState(EthBase, "ethiopianMissions", 722);
        Choose(state, "ethiopianMissions", option);
        var c = Helpers.C(state, "ETH")!;
        Assert.Equal(relation, Js.Or0(((JsObject)c["rel"]!).Get("FRA")));
        Assert.Equal(treasury, Js.Num(c.Get("tr")));
    }

    [Theory]
    [InlineData("0", "talk", 5.0, 995.0)]
    [InlineData("1", "refuse", 5.7, 1000.0)]
    public void SaltProtestsChoices(string option, string branch, double militancy, double treasury)
    {
        var state = DispatchState(SaltBase, "saltProtests", 1130);
        Choose(state, "saltProtests", option);
        Assert.Equal(branch, Js.Str(((JsObject)state.G["regionalChoices"]!).Get("salt")));
        Assert.Equal(militancy, PopMil(state, "DEL"), 6);
        Assert.Equal(militancy, PopMil(state, "BOM"), 6);
        Assert.Equal(treasury, Js.Num(Helpers.C(state, "GBR")!.Get("tr")));
    }

    [Theory]
    [InlineData("0", 1154.0, 990.0)]
    [InlineData("1", 0.0, 1000.0)]
    public void IndiaTalksChoices(string option, double until, double treasury)
    {
        var state = DispatchState(SaltBase, "indiaTalks", 1142);
        state.G["regionalChoices"] = new JsObject { ["salt"] = "talk" };
        Choose(state, "indiaTalks", option);
        var c = Helpers.C(state, "GBR")!;
        Assert.Equal(until, Js.Or0(c.Get("indiaConcessionUntil")));
        Assert.Equal(treasury, Js.Num(c.Get("tr")));
    }

    [Theory]
    [InlineData("0", true, 990.0)]
    [InlineData("1", false, 1000.0)]
    public void ChileDepressionChoices(string option, bool relief, double treasury)
    {
        var state = DispatchState(ChileDepressionBase, "chileDepression", 1128);
        Choose(state, "chileDepression", option);
        var c = Helpers.C(state, "CHL")!;
        Assert.Equal(treasury, Js.Num(c.Get("tr")));
        if (relief)
        {
            var plan = (JsObject)c["exportRelief"]!;
            Assert.Equal(1140.0, Js.Num(plan.Get("until")));
            Assert.Equal(.5, Js.Num(plan.Get("exposure")), 6);
        }
        else Assert.False(c.Get("exportRelief") is JsObject);
    }

    private static double PopMil(State state, string province, int index = 0) =>
        Js.Num(((JsObject)((List<object?>)Helpers.P(state, province)!["pops"]!)[index]!).Get("mil"));

    [Theory]
    [InlineData("0", true, 4.0, 995.0)]
    [InlineData("1", false, 5.8, 1000.0)]
    public void PersianBudgetChoices(string option, bool accounts, double militancy, double treasury)
    {
        var state = DispatchState(PersiaBase, "persianBudget", 861);
        Choose(state, "persianBudget", option);
        var c = Helpers.C(state, "PER")!;
        Assert.Equal(accounts, Js.Truthy(c.Get("parliamentaryAccounts")));
        Assert.Equal(militancy, PopMil(state, "P1"), 6);
        Assert.Equal(treasury, Js.Num(c.Get("tr")));
    }

    [Theory]
    [InlineData("0", 4.4, 997.0)]
    [InlineData("1", 5.9, 1000.0)]
    public void PersianPetitionChoices(string option, double militancy, double treasury)
    {
        var state = DispatchState(PersiaBase, "persianPetition", 869);
        var c = Helpers.C(state, "PER")!;
        c["gov"] = "abs";
        c["assemblyRefused"] = true;
        Choose(state, "persianPetition", option);
        Assert.Equal(militancy, PopMil(state, "P1"), 6);
        Assert.Equal(treasury, Js.Num(c.Get("tr")));
    }

    [Theory]
    [InlineData("0", 12.0, 12.0, 995.0)]
    [InlineData("1", -15.0, 20.0, 1000.0)]
    public void KoreanNeutralityChoices(string option, double japan, double china, double treasury)
    {
        var state = DispatchState(KoreaBase, "koreanNeutrality", 703);
        Choose(state, "koreanNeutrality", option);
        var c = Helpers.C(state, "KOR")!;
        Assert.Equal(japan, Js.Num(((JsObject)c["rel"]!).Get("JAP")));
        Assert.Equal(china, Js.Num(((JsObject)c["rel"]!).Get("CHI")));
        Assert.Equal(treasury, Js.Num(c.Get("tr")));
    }

    [Theory]
    [InlineData("0", 4.0, 990.0)]
    [InlineData("1", 6.0, 1000.0)]
    public void KoreanMovementChoices(string option, double militancy, double treasury)
    {
        var state = DispatchState(JapanBase, "koreanMovement", 998);
        Choose(state, "koreanMovement", option);
        Assert.Equal(militancy, PopMil(state, "P1"), 6);
        Assert.Equal(treasury, Js.Num(Helpers.C(state, "JAP")!.Get("tr")));
    }
}
