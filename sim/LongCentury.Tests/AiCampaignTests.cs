#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD16b (#1064): the AI budget and building (src/ai.js) and the player campaign (src/campaign.js).</summary>
public sealed class AiCampaignTests
{
    private static State S(string json) => new((JsObject)Canon.Parse(json)!);

    private const string BudgetCountry = """
        {"tag":"PRU","n":"Prussia","alive":true,"ai":true,"civ":true,"tr":100,"debt":0,"insol":0,
         "stat":{"inc":100,"net":-10,"interest":0,"lit":0.5,"pop":1000,"gdp":100},"tech":{},"rel":{},"war":[],
         "tax":[0.2,0.3,0.4],"sp":{"mil":0.4,"edu":0.5,"adm":0.5},"trade":"free","tariff":0.1,"econ":"state",
         "fill":{},"inv":0}
        """;

    private static State BudgetState(string extra = "") => S(
        "{\"t\":0,\"seed\":3835194077,\"player\":\"PRU\",\"msgs\":[],\"log\":[],\"choices\":[],\"armies\":[]," +
        "\"rank\":[\"PRU\"],\"prov\":{},\"c\":{\"PRU\":" + BudgetCountry + extra + "}}");

    /// <summary>aiBudget: one deficit month raises the consumption tax and the tariff and rounds every figure.</summary>
    [Fact]
    public void AiBudgetMovesTaxSpendingAndTariff()
    {
        var state = BudgetState();
        var c = Helpers.C(state, "PRU")!;
        Ai.AiBudget(state, c, _ => new JsObject { ["ok"] = true });
        Assert.Equal("[0.2,0.3,0.42]", Canon.Write(c["tax"]));
        Assert.Equal("{\"mil\":0.4,\"edu\":0.5,\"adm\":0.5}", Canon.Write(c["sp"]));
        Assert.Equal(0.11, Js.Num(c.Get("tariff")));
        Assert.Equal(100.0, Js.Num(c.Get("tr")));
    }

    /// <summary>aiBudget: the default path fires on the seventh draw for seed 3835194077, as in test_d0.js.</summary>
    [Fact]
    public void AiBudgetDefaultsUnderInterestPressure()
    {
        var state = BudgetState();
        var c = Helpers.C(state, "PRU")!;
        c["pres"] = 50.0;
        c["noBorrow"] = 0.0;
        var at = -1;
        for (var i = 0; i < 80 && at < 0; i++)
        {
            c["debt"] = 5000.0;
            ((JsObject)c["stat"]!)["interest"] = 900.0;
            ((JsObject)c["stat"]!)["inc"] = 1000.0;
            ((JsObject)c["stat"]!)["net"] = -100.0;
            c["insol"] = 1.0;
            Ai.AiBudget(state, c, _ => new JsObject { ["ok"] = true });
            if (Js.Truthy(c.Get("dflt"))) at = i;
        }
        Assert.Equal(6, at);
        Assert.Equal(96680250.0, state.G["seed"]);
        Assert.Equal(0.0, Js.Num(c.Get("debt")));
        Assert.Equal(40.0, Js.Num(c.Get("pres")));
        Assert.Equal(120.0, Js.Num(c.Get("noBorrow")));
        Assert.Single((List<object?>)state.G["defaults"]!);
    }

    /// <summary>aiMonth: only living AI nations take a budget month.</summary>
    [Fact]
    public void AiMonthSkipsDeadAndHumanNations()
    {
        var state = S("{\"t\":0,\"seed\":7,\"player\":\"CCC\",\"msgs\":[],\"log\":[],\"armies\":[],\"prov\":{},\"rank\":[]," +
            "\"c\":{\"AAA\":{\"tag\":\"AAA\",\"alive\":true,\"ai\":true,\"tr\":100,\"debt\":0,\"insol\":0," +
            "\"stat\":{\"inc\":100,\"net\":-10},\"tax\":[0.2,0.3,0.4],\"sp\":{\"mil\":0.4,\"edu\":0.5,\"adm\":0.5}," +
            "\"trade\":\"free\",\"tariff\":0.1,\"econ\":\"state\",\"fill\":{}}," +
            "\"BBB\":{\"tag\":\"BBB\",\"alive\":false,\"ai\":true,\"tr\":100,\"debt\":0,\"insol\":0," +
            "\"stat\":{\"inc\":100,\"net\":-10},\"tax\":[0.2,0.3,0.4],\"sp\":{\"mil\":0.4,\"edu\":0.5,\"adm\":0.5}," +
            "\"trade\":\"free\",\"tariff\":0.1,\"econ\":\"state\",\"fill\":{}}," +
            "\"CCC\":{\"tag\":\"CCC\",\"alive\":true,\"ai\":false,\"tr\":100,\"debt\":0,\"insol\":0," +
            "\"stat\":{\"inc\":100,\"net\":-10},\"tax\":[0.2,0.3,0.4],\"sp\":{\"mil\":0.4,\"edu\":0.5,\"adm\":0.5}," +
            "\"trade\":\"free\",\"tariff\":0.1,\"econ\":\"state\",\"fill\":{}}}}");
        Ai.AiMonth(state, _ => new JsObject { ["ok"] = true });
        Assert.Equal("[0.2,0.3,0.42]", Canon.Write(Helpers.C(state, "AAA")!["tax"]));
        Assert.Equal("[0.2,0.3,0.4]", Canon.Write(Helpers.C(state, "BBB")!["tax"]));
        Assert.Equal("[0.2,0.3,0.4]", Canon.Write(Helpers.C(state, "CCC")!["tax"]));
    }

    /// <summary>aiBuild: a rich state with a free slot orders a railway in its best province.</summary>
    [Fact]
    public void AiBuildOrdersRail()
    {
        var state = BuildState(20000, false);
        var orders = new List<JsObject>();
        Ai.AiBuild(state, Helpers.C(state, "PRU")!, command => { orders.Add(command); return new JsObject { ["ok"] = true }; });
        Assert.Equal("[{\"kind\":\"rail\",\"province\":\"BER\"}]", Canon.Write(orders.Cast<object?>().ToList()));
    }

    /// <summary>aiBuild: with every province railed, a state-owned mill upgrades instead.</summary>
    [Fact]
    public void AiBuildUpgradesAStateMill()
    {
        var state = BuildState(60000, true);
        var orders = new List<JsObject>();
        Ai.AiBuild(state, Helpers.C(state, "PRU")!, command => { orders.Add(command); return new JsObject { ["ok"] = true }; });
        Assert.Empty(orders);
        Assert.Equal("{\"k\":\"upg\",\"g\":\"cotton\",\"to\":1,\"cost\":{\"machinery\":100,\"cement\":70}," +
                     "\"state\":true,\"pid\":\"p1\",\"left\":{\"machinery\":100,\"cement\":70}}",
            Canon.Write(((List<object?>)Helpers.P(state, "BER")!["build"]!)[0]));
    }

    private static State BuildState(double treasury, bool railed) => S(
        "{\"t\":0,\"seed\":3835194077,\"player\":\"PRU\",\"msgs\":[],\"log\":[],\"armies\":[],\"prov\":{" +
        "\"BER\":{\"id\":\"BER\",\"n\":\"Berlin\",\"o\":\"PRU\",\"ctl\":\"PRU\",\"col\":true,\"pop\":1000," +
        "\"rail\":" + (railed ? "1" : "0") + ",\"build\":[],\"mine\":false," +
        "\"factories\":" + (railed ? "[{\"g\":\"cotton\",\"lv\":1,\"own\":\"state\",\"loss\":0}]" : "[]") + "," +
        "\"pops\":[{\"t\":\"CRA\",\"n\":10,\"ld\":0.8,\"inc\":5}],\"bx\":{\"school\":0}}}," +
        "\"c\":{\"PRU\":{\"tag\":\"PRU\",\"n\":\"Prussia\",\"alive\":true,\"ai\":true,\"civ\":true," +
        "\"tr\":" + Canon.Number(treasury) + ",\"debt\":0,\"insol\":0,\"tech\":{\"dynamo\":true}," +
        "\"stat\":{\"inc\":1000,\"net\":100,\"interest\":0,\"lit\":0.5,\"pop\":1000,\"gdp\":100}," +
        "\"fill\":{\"machinery\":1},\"econ\":\"state\"}}}");

    private const string AgendaState = """
        {"t":0,"seed":7,"player":"PRU","rank":["FRA","PRU"],"armies":[],"choices":[],
         "c":{"PRU":{"tag":"PRU","n":"Prussia","alive":true,"ai":false,"civ":true,"tr":10000,"debt":0,"insol":0,
              "stat":{"inc":1000,"net":0,"lit":0.2,"pop":1000,"gdp":100},"tech":{},"rel":{"FRA":40},"war":[],
              "tax":[0.2,0.3,0.4],"sp":{"mil":0.4,"edu":0.5,"adm":0.5},"trade":"free","tariff":0.1,
              "econ":"state","fill":{},"inv":0},
             "FRA":{"tag":"FRA","n":"France","alive":true,"ai":true,"tr":5000,"rel":{"PRU":40},"war":[]}},
         "prov":{"BER":{"id":"BER","n":"Berlin","o":"PRU","ctl":"PRU","col":true,"pop":100,"rail":0,
                       "build":[],"factories":[],"pops":[{"t":"CRA","n":10,"ld":0.8,"inc":5}],"bx":{"school":0}},
                 "RHN":{"id":"RHN","n":"Rhine","o":"PRU","ctl":"PRU","col":true,"pop":100,"rail":0,
                       "build":[],"factories":[],"pops":[{"t":"CRA","n":10,"ld":0.8,"inc":5}],"bx":{"school":0}},
                 "PAR":{"id":"PAR","n":"Paris","o":"FRA","ctl":"FRA","col":true,"pop":100,"rail":0,
                       "build":[],"factories":[],"pops":[{"t":"CRA","n":10,"ld":0.8,"inc":5}],"bx":{"school":0}}}}
        """;

    /// <summary>The campaign.js test_history.js agenda: three goals, rail done at once, balanced after three months.</summary>
    [Fact]
    public void AgendaAndCabinetYearMatchJavaScript()
    {
        var state = S(AgendaState);
        var c = Helpers.C(state, "PRU")!;
        var agenda = Campaign.BeginAgenda(state, c);
        var goals = (List<object?>)agenda["goals"]!;
        Assert.Equal(3, goals.Count);
        Assert.Equal("rail", Js.Str(((JsObject)goals[0]!).Get("key")));
        var opening = Js.Num(Helpers.P(state, "BER")!.Get("rail"));
        state.G["cabinetBase"] = Campaign.CabinetSnapshot(state, c);
        Helpers.P(state, "BER")!["rail"] = opening + 1;
        for (var m = 1; m <= 12; m++)
        {
            state.G["t"] = (double)m;
            ((JsObject)c["stat"]!)["net"] = 500.0;
            Campaign.AgendaMonth(state, c);
        }
        Assert.True(Campaign.CabinetYear(state, c));
        Assert.Equal("{\"tag\":\"PRU\",\"start\":0,\"end\":12,\"ordinal\":1,\"goals\":[" +
            "{\"key\":\"rail\",\"title\":\"Connect the Prussian provinces\",\"base\":0,\"now\":1,\"target\":1,\"done\":1}," +
            "{\"key\":\"welfare\",\"title\":\"Improve access to basic goods\",\"base\":80,\"now\":80," +
            "\"target\":83,\"done\":null},{\"key\":\"balanced\",\"title\":\"Record three months of surplus\"," +
            "\"base\":0,\"now\":3,\"target\":3,\"done\":3}],\"closed\":12}",
            Canon.Write(state.G["agenda"]));
        Assert.Equal("[{\"start\":0,\"end\":12,\"ordinal\":1,\"goals\":[" +
            "{\"title\":\"Connect the Prussian provinces\",\"done\":1}," +
            "{\"title\":\"Improve access to basic goods\",\"done\":null}," +
            "{\"title\":\"Record three months of surplus\",\"done\":3}]}]", Canon.Write(state.G["agendaLog"]));
        var report = ((List<object?>)state.G["cabinetReports"]!)[0]!;
        Assert.Equal(1836.0, Js.Num(((JsObject)report).Get("year")));
        Assert.Equal("[{\"id\":\"BER\",\"changes\":{\"rail\":1,\"factories\":0,\"schools\":0,\"hospitals\":0}}]",
            Canon.Write(((JsObject)report)["development"]));
        Assert.Equal("{\"incomes\":{\"CRA\":10},\"landVote\":null,\"tag\":\"PRU\",\"t\":0,\"tr\":10000," +
            "\"debt\":0,\"poor\":80,\"gdp\":1200,\"pop\":1000,\"rank\":2,\"wars\":0}",
            Canon.Write(((JsObject)report)["from"]));
        Assert.Equal(12.0, Js.Num(((JsObject)state.G["cabinetBase"]!).Get("t")));
        var second = Campaign.BeginAgenda(state, c);
        Assert.Equal(2.0, Js.Num(second.Get("ordinal")));
        Assert.Equal("research", Js.Str(((JsObject)((List<object?>)second["goals"]!)[0]!).Get("key")));
    }

    /// <summary>advanceStop: every stop rule and its exact message, as test_history.js and test_works_planner.js check.</summary>
    [Fact]
    public void AdvanceStopReturnsTheJavaScriptMessages()
    {
        var s = new JsObject { ["t"] = 10.0 };
        JsObject D(string? stop = null, params string[] wars) => new() { ["stop"] = stop, ["newWars"] = wars.Cast<object?>().ToList() };
        JsObject Settings(string key) => new() { [key] = true };
        Assert.Equal("The selected number of months has passed.",
            Campaign.AdvanceStop(s, D(), new JsObject { ["t"] = 13.0 }, new JsObject { ["until"] = 13.0 }));
        Assert.Equal("A decree awaits",
            Campaign.AdvanceStop(s, D("A decree awaits"), new JsObject { ["t"] = 13.0 }, new JsObject { ["until"] = 13.0 }));
        Assert.Equal("The government defaulted.",
            Campaign.AdvanceStop(s, D(), new JsObject { ["t"] = 11.0, ["defaultAt"] = 10.0 }, Settings("default")));
        Assert.Equal("A project or agenda goal was completed.",
            Campaign.AdvanceStop(s, D(), new JsObject { ["t"] = 11.0, ["projectDone"] = true }, Settings("projects")));
        Assert.Equal("The annual cabinet report is ready.",
            Campaign.AdvanceStop(s, D(), new JsObject { ["t"] = 11.0, ["reportDone"] = true }, Settings("report")));
        Assert.Equal("Your country entered a war.",
            Campaign.AdvanceStop(s, D(null, "w1"), new JsObject { ["t"] = 11.0 }, Settings("war")));
        Assert.Equal("A major event.",
            Campaign.AdvanceStop(s, D(), new JsObject { ["t"] = 11.0, ["major"] = "A major event." }, Settings("major")));
        Assert.Null(Campaign.AdvanceStop(s, D(), new JsObject { ["t"] = 11.0, ["projectDone"] = true }, new JsObject()));
    }

    private const string PunjabState = """
        {"t":0,"seed":7,"player":"PUN","rank":["PUN"],"armies":[],"msgs":[],"log":[],"choices":[],
         "c":{"PUN":{"tag":"PUN","n":"Punjab","alive":true,"overlord":null,"tr":10000,"debt":0,"insol":0,
              "stat":{"inc":1000,"net":0,"lit":0.2,"pop":1000,"gdp":100},"tech":{},"rel":{},"war":[],
              "tax":[0.2,0.3,0.4],"sp":{"mil":0.4,"edu":0.5,"adm":0.5},"trade":"free","tariff":0.1,
              "econ":"state","fill":{},"inv":0}},
         "prov":{"LAH":{"id":"LAH","n":"Lahore","o":"PUN","ctl":"PUN","col":true,"pop":100,"rail":0,
                       "build":[],"factories":[],"pops":[{"t":"CRA","n":10,"ld":0.8,"inc":5}],"bx":{"school":0}}}}
        """;

    /// <summary>Punjab: the schools challenge, the standing school order and both historical outcomes.</summary>
    [Fact]
    public void PunjabChallengeOrdersAndOutcomeMatchJavaScript()
    {
        var state = S(PunjabState);
        var c = Helpers.C(state, "PUN")!;
        Assert.True(Campaign.BeginPunjabChallenge(state, c, "schools"));
        Assert.Equal("{\"goal\":\"schools\",\"base\":0,\"target\":2,\"current\":0,\"sovereign\":true,\"end\":180}",
            Canon.Write(state.G["punjabChallenge"]));
        ((JsObject)Helpers.P(state, "LAH")!["bx"]!)["school"] = 2.0;
        state.G["t"] = 180.0;
        Assert.True(Campaign.PunjabChallengeMonth(state, c));
        Assert.Equal("won", Js.Str(((JsObject)state.G["punjabChallenge"]!).Get("result")));
        c["schoolOrder"] = new JsObject { ["province"] = "LAH" };
        state.G["t"] = 13.0;
        Campaign.PunjabStandingOrders(state, c);
        Assert.Equal(13.0, Js.Num(((JsObject)c["schoolOrder"]!).Get("queuedAt")));
        Assert.Equal("[{\"p\":\"LAH\",\"b\":\"school\",\"id\":\"q1\"}]", Canon.Write(c["bq"]));
        ((JsObject)Helpers.P(state, "LAH")!["bx"]!)["school"] = 0.0;
        state.G["t"] = 180.0;
        Campaign.PunjabHistoricalOutcome(state, c);
        Assert.Equal("{\"month\":180,\"status\":\"Independent\",\"welfare\":80,\"schools\":0}",
            Canon.Write(c["historicalOutcome"]));
        c["alive"] = false;
        state.G["t"] = 200.0;
        c.Remove("historicalOutcome");
        Campaign.PunjabHistoricalOutcome(state, c);
        Assert.Equal("{\"month\":200,\"status\":\"Defeated\",\"welfare\":80,\"schools\":0}",
            Canon.Write(c["historicalOutcome"]));
    }

    private const string ChoicesState = """
        {"t":0,"seed":7,"player":"PUN","rank":["PUN"],"armies":[],"prov":{
           "LAH":{"id":"LAH","n":"Lahore","o":"PUN","ctl":"PUN","col":true,"pop":100,"rail":0,
                  "build":[],"factories":[],"pops":[{"t":"CRA","n":10,"ld":0.8,"inc":5}],"bx":{"school":0}}},
         "c":{"PUN":{"tag":"PUN","n":"Punjab","alive":true,"ai":false,"civ":true,"tr":10000,"debt":0,"insol":0,
              "stat":{"inc":1000,"net":0,"lit":0.5,"pop":1000,"gdp":100},"tech":{},"rel":{},"war":[],
              "tax":[0.2,0.3,0.4],"sp":{"mil":0.4,"edu":0.5,"adm":0.5},"trade":"free","tariff":0.1,
              "econ":"state","fill":{},"inv":0}}}
        """;

    /// <summary>agendaChoices: focused first, no duplicates, and research or friendly only when possible.</summary>
    [Fact]
    public void AgendaChoicesAreUniqueAndFocusFirst()
    {
        var punjab = ChoicesFor("PUN");
        Assert.Equal("[[\"reserve\",\"Build a treasury reserve\"],[\"research\",\"Research a new technology\"]," +
                     "[\"balanced\",\"Record three months of surplus\"]]", punjab);
        Assert.Equal("[[\"reserve\",\"Build a treasury reserve\"],[\"research\",\"Research a new technology\"]," +
                     "[\"balanced\",\"Record three months of surplus\"]]", ChoicesFor("CHL"));
        Assert.Equal("[[\"reserve\",\"Rebuild the treasury\"],[\"research\",\"Research a new technology\"]," +
                     "[\"balanced\",\"Record three months of surplus\"]]", ChoicesFor("MEX"));
        Assert.Equal("[[\"rail\",\"Connect the Prussian provinces\"],[\"research\",\"Research a new technology\"]," +
                     "[\"reserve\",\"Build a treasury reserve\"],[\"balanced\",\"Record three months of surplus\"]]",
            ChoicesFor("PRU"));
        Assert.Equal("[[\"fleet\",\"Keep the fleet ready\"],[\"research\",\"Research a new technology\"]," +
                     "[\"reserve\",\"Build a treasury reserve\"],[\"balanced\",\"Record three months of surplus\"]]",
            ChoicesFor("GBR"));
    }

    private static string ChoicesFor(string tag)
    {
        var state = S(ChoicesState.Replace("PUN", tag));
        var choices = Campaign.AgendaChoices(state, Helpers.C(state, tag)!);
        var keys = choices.Select(x => x.Key).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
        return Canon.Write(choices.Select(x => (object?)new List<object?> { x.Key, x.Title }).ToList());
    }
}
