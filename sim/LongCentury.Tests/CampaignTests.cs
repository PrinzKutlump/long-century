#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class CampaignTests
{
    private static State S(string json) => new((JsObject)Canon.Parse(json)!);

    private static string FocusTag(string focus)
    {
        foreach (var (tag, raw) in (JsObject)Tables.Get("AGENDA_FOCUS"))
            if (raw is List<object?> row && Js.Str(row[0]) == focus) return tag;
        throw new InvalidOperationException("AGENDA_FOCUS has no " + focus + " row.");
    }

    private static string PunjabTag()
    {
        foreach (var item in (List<object?>)((JsObject)Tables.Get("WORLD"))["nats"]!)
            if (Js.Str(((JsObject)item!).Get("n")) == "Punjab") return Js.Str(((JsObject)item!).Get("tag"));
        throw new InvalidOperationException("WORLD has no Punjab row.");
    }

    [Fact]
    public void AdvanceStopReturnsTheFirstBlockingReason()
    {
        var s = new JsObject { ["t"] = 10.0 };
        JsObject D(string? stop = null, params string[] wars) =>
            new() { ["stop"] = stop, ["newWars"] = wars.Cast<object?>().ToList() };
        JsObject Settings(params string[] keys)
        {
            var o = new JsObject();
            foreach (var key in keys) o[key] = true;
            return o;
        }
        JsObject State(double t, double? defaultAt = null, bool projectDone = false, bool reportDone = false,
            string? major = null)
        {
            var o = new JsObject { ["t"] = t };
            if (defaultAt != null) o["defaultAt"] = defaultAt.Value;
            if (projectDone) o["projectDone"] = true;
            if (reportDone) o["reportDone"] = true;
            if (major != null) o["major"] = major;
            return o;
        }

        Assert.Equal("A decree awaits", Campaign.AdvanceStop(s, D("A decree awaits"), State(13), new JsObject()));
        Assert.Equal("Your country entered a war.", Campaign.AdvanceStop(s, D(null, "w1"), State(13), Settings("war")));
        Assert.Equal("The government defaulted.",
            Campaign.AdvanceStop(s, D(), State(11, defaultAt: 10), Settings("default")));
        Assert.Null(Campaign.AdvanceStop(new JsObject { ["t"] = 10.0, ["defaultAt"] = 10.0 }, D(),
            State(11, defaultAt: 10), Settings("default")));
        Assert.Equal("A project or agenda goal was completed.",
            Campaign.AdvanceStop(s, D(), State(11, projectDone: true), Settings("projects")));
        Assert.Equal("The annual cabinet report is ready.",
            Campaign.AdvanceStop(s, D(), State(11, reportDone: true), Settings("report")));
        Assert.Equal("A major event.",
            Campaign.AdvanceStop(s, D(), State(11, major: "A major event."), Settings("major")));
        Assert.Equal("The selected number of months has passed.",
            Campaign.AdvanceStop(s, D(), State(13), Settings("until")));
        Assert.Null(Campaign.AdvanceStop(s, D(), State(11, projectDone: true), new JsObject()));
    }

    [Fact]
    public void AgendaChoicesPutsFocusFirstAndFiltersUnavailableGoals()
    {
        var fleetTag = FocusTag("fleet");
        var state = S("{\"t\":0,\"seed\":7,\"player\":\"" + fleetTag + "\",\"prov\":{},\"c\":{\"" + fleetTag +
            "\":{\"tag\":\"" + fleetTag + "\",\"alive\":true,\"tech\":{},\"rel\":{},\"war\":[]}}}");
        var choices = Campaign.AgendaChoices(state, Helpers.C(state, fleetTag)!);
        var keys = choices.Select(x => (object?)new List<object?> { x.Key, x.Title }).ToList();
        Assert.Equal("[[\"fleet\",\"Keep the fleet ready\"],[\"research\",\"Research a new technology\"]," +
                     "[\"reserve\",\"Build a treasury reserve\"],[\"balanced\",\"Record three months of surplus\"]]",
            Canon.Write(keys));

        var plain = S("{\"t\":0,\"seed\":7,\"player\":\"AAA\",\"prov\":{},\"c\":{\"AAA\":{\"tag\":\"AAA\"," +
            "\"alive\":true,\"tech\":{},\"rel\":{},\"war\":[]}}}");
        var plainChoices = Campaign.AgendaChoices(plain, Helpers.C(plain, "AAA")!);
        Assert.Equal("[[\"research\",\"Research a new technology\"],[\"reserve\",\"Build a treasury reserve\"]," +
                     "[\"balanced\",\"Record three months of surplus\"]]",
            Canon.Write(plainChoices.Select(x => (object?)new List<object?> { x.Key, x.Title }).ToList()));
    }

    [Fact]
    public void BeginAgendaAndAgendaMonthTrackGoalsAndRecordTheLog()
    {
        const string fixture = """
            {"t":0,"seed":7,"player":"AAA","rank":["AAA"],"armies":[],"msgs":[],"log":[],"choices":[],
             "prov":{"P1":{"id":"P1","n":"Alpha","o":"AAA","ctl":"AAA","col":true,"pop":100,"rail":0,
                           "build":[],"factories":[],"pops":[{"t":"CRA","n":10,"ld":0.8,"inc":5}],
                           "bx":{"school":0}}},
             "c":{"AAA":{"tag":"AAA","n":"Testland","alive":true,"civ":false,"tr":10000,"debt":0,"insol":0,
                         "stat":{"inc":1000,"net":0,"lit":0.2,"pop":1000,"gdp":100},"tech":{},"rel":{},"war":[],
                         "tax":[0.2,0.3,0.4],"sp":{"mil":0.4,"edu":0.5,"adm":0.5},"trade":"free","tariff":0.1,
                         "econ":"state","fill":{},"inv":0}}}
            """;
        var state = S(fixture);
        var c = Helpers.C(state, "AAA")!;
        var agenda = Campaign.BeginAgenda(state, c);
        Assert.Equal("{\"tag\":\"AAA\",\"start\":0,\"end\":12,\"ordinal\":1,\"goals\":[" +
            "{\"key\":\"research\",\"title\":\"Develop technical expertise\",\"base\":0,\"now\":0,\"target\":1,\"done\":null}," +
            "{\"key\":\"welfare\",\"title\":\"Improve access to basic goods\",\"base\":80,\"now\":80,\"target\":83,\"done\":null}," +
            "{\"key\":\"balanced\",\"title\":\"Record three months of surplus\",\"base\":0,\"now\":0,\"target\":3,\"done\":null}]}",
            Canon.Write(agenda));
        ((JsObject)c["stat"]!)["net"] = 50.0;
        state.G["t"] = 1.0;
        Campaign.AgendaMonth(state, c);
        var goals = (List<object?>)agenda["goals"]!;
        Assert.Equal(1.0, Js.Num(((JsObject)goals[2]!).Get("now")));
        Assert.Null(((JsObject)goals[2]!).Get("done"));
        c["tech"] = new JsObject { ["t1"] = true };
        for (var month = 2; month <= 12; month++)
        {
            state.G["t"] = (double)month;
            Campaign.AgendaMonth(state, c);
        }
        Assert.Equal(2.0, Js.Num(((JsObject)goals[0]!).Get("done")));
        Assert.Equal(3.0, Js.Num(((JsObject)goals[2]!).Get("done")));
        Assert.Equal(12.0, Js.Num(agenda.Get("closed")));
        Assert.Equal("[{\"start\":0,\"end\":12,\"ordinal\":1,\"goals\":[{\"title\":\"Develop technical expertise\"," +
            "\"done\":2},{\"title\":\"Improve access to basic goods\",\"done\":null}," +
            "{\"title\":\"Record three months of surplus\",\"done\":3}]}]", Canon.Write(state.G["agendaLog"]));
        var second = Campaign.BeginAgenda(state, c);
        Assert.Equal(2.0, Js.Num(second.Get("ordinal")));
        Assert.Equal(12.0, Js.Num(second.Get("start")));
        Assert.Equal(24.0, Js.Num(second.Get("end")));
        Assert.Equal("research", Js.Str(((JsObject)((List<object?>)second["goals"]!)[0]!).Get("key")));
    }

    [Fact]
    public void CabinetSnapshotAndYearWriteTheReportAndResetLists()
    {
        const string fixture = """
            {"t":0,"seed":7,"player":"AAA","rank":["AAA","BBB"],"armies":[],"choices":[],"msgs":[],"log":[],
             "prov":{"P1":{"id":"P1","n":"Alpha","o":"AAA","ctl":"AAA","col":true,"pop":100,"rail":0,
                           "build":[],"factories":[{"g":"cotton","lv":1,"own":"state","loss":0}],
                           "pops":[{"t":"CRA","n":10,"ld":0.8,"inc":5}],"bx":{"school":0}},
                     "P2":{"id":"P2","n":"Beta","o":"AAA","ctl":"AAA","col":true,"pop":100,"rail":2,
                           "build":[],"factories":[],"pops":[{"t":"CRA","n":20,"ld":0.5,"inc":3}],
                           "bx":{"school":1},"uni":1,"hosp":1}},
             "c":{"AAA":{"tag":"AAA","n":"Testland","alive":true,"tr":10000.5,"debt":12.4,
                         "stat":{"inc":1000,"net":0,"lit":0.5,"pop":1000,"gdp":100},"tech":{},"rel":{},"war":[],
                         "landRevenue":{"yes":7,"enacted":true},
                         "completedWorks":[{"t":3,"id":"w1"},{"t":12,"id":"w2"}],
                         "cabinetTreaties":[{"t":5,"id":"t1"},{"t":12,"id":"t2"}]}},
             "choices":[{"t":2,"k":"a"},{"t":12,"k":"b"}]}
            """;
        var state = S(fixture);
        var c = Helpers.C(state, "AAA")!;
        var opening = Campaign.CabinetSnapshot(state, c);
        Assert.Equal("{\"incomes\":{\"CRA\":8},\"landVote\":{\"yes\":7,\"enacted\":true},\"tag\":\"AAA\",\"t\":0," +
            "\"tr\":10001,\"debt\":12,\"poor\":60,\"gdp\":1200,\"pop\":1000,\"rank\":1,\"wars\":0," +
            "\"development\":[{\"id\":\"P1\",\"rail\":0,\"factories\":1,\"schools\":0,\"hospitals\":0}," +
            "{\"id\":\"P2\",\"rail\":2,\"factories\":0,\"schools\":1,\"hospitals\":1}]}", Canon.Write(opening));
        state.G["cabinetBase"] = opening;
        state.G["t"] = 6.0;
        Assert.False(Campaign.CabinetYear(state, c));
        state.G["t"] = 12.0;
        var p1 = Helpers.P(state, "P1")!;
        var p2 = Helpers.P(state, "P2")!;
        p1["rail"] = 1.0;
        ((JsObject)((List<object?>)p1["factories"]!)[0]!)["lv"] = 2.0;
        ((JsObject)p2["bx"]!)["school"] = 2.0;
        p2["hosp"] = 3.0;
        Assert.True(Campaign.CabinetYear(state, c));
        var report = (JsObject)((List<object?>)state.G["cabinetReports"]!)[0]!;
        Assert.Equal(1836.0, Js.Num(report.Get("year")));
        Assert.Equal("[{\"id\":\"P1\",\"changes\":{\"rail\":1,\"factories\":1,\"schools\":0,\"hospitals\":0}}," +
            "{\"id\":\"P2\",\"changes\":{\"rail\":0,\"factories\":0,\"schools\":1,\"hospitals\":2}}]",
            Canon.Write(report.Get("development")));
        Assert.Equal("[{\"t\":2,\"k\":\"a\"}]", Canon.Write(report.Get("decisions")));
        Assert.Equal("[{\"t\":5,\"id\":\"t1\"}]", Canon.Write(report.Get("diplomacy")));
        Assert.Equal("[{\"t\":3,\"id\":\"w1\"}]", Canon.Write(report.Get("works")));
        Assert.Empty((List<object?>)c["completedWorks"]!);
        Assert.Empty((List<object?>)c["cabinetTreaties"]!);
        Assert.Equal(12.0, Js.Num(((JsObject)state.G["cabinetBase"]!).Get("t")));
        Assert.False(Campaign.CabinetYear(state, c));
    }

    [Fact]
    public void PunjabChallengeStandingOrdersAndOutcomesFollowTheRows()
    {
        var punjab = PunjabTag();
        var state = S("{\"t\":0,\"seed\":7,\"player\":\"" + punjab + "\",\"rank\":[\"" + punjab + "\"]," +
            "\"armies\":[],\"msgs\":[],\"log\":[],\"choices\":[],\"prov\":{\"LAH\":{\"id\":\"LAH\",\"n\":\"Lahore\"," +
            "\"o\":\"" + punjab + "\",\"ctl\":\"" + punjab + "\",\"col\":true,\"pop\":100,\"rail\":0,\"build\":[]," +
            "\"factories\":[],\"pops\":[{\"t\":\"CRA\",\"n\":10,\"ld\":0.8,\"inc\":5}],\"bx\":{\"school\":0}}}," +
            "\"c\":{\"" + punjab + "\":{\"tag\":\"" + punjab + "\",\"n\":\"Punjab\",\"alive\":true,\"overlord\":null," +
            "\"tr\":10000,\"debt\":0,\"insol\":0,\"stat\":{\"inc\":1000,\"net\":0,\"lit\":0.2,\"pop\":1000,\"gdp\":100}," +
            "\"tech\":{},\"rel\":{},\"war\":[],\"tax\":[0.2,0.3,0.4],\"sp\":{\"mil\":0.4,\"edu\":0.5,\"adm\":0.5}," +
            "\"trade\":\"free\",\"tariff\":0.1,\"econ\":\"state\",\"fill\":{},\"inv\":0}}}");
        var c = Helpers.C(state, punjab)!;
        Assert.True(Campaign.BeginPunjabChallenge(state, c, "schools"));
        Assert.Equal("{\"goal\":\"schools\",\"base\":0,\"target\":2,\"current\":0,\"sovereign\":true,\"end\":180}",
            Canon.Write(state.G["punjabChallenge"]));
        Assert.False(Campaign.BeginPunjabChallenge(state, c, "schools"));
        Assert.False(Campaign.PunjabChallengeMonth(state, c));
        ((JsObject)Helpers.P(state, "LAH")!["bx"]!)["school"] = 2.0;
        state.G["t"] = 180.0;
        Assert.True(Campaign.PunjabChallengeMonth(state, c));
        Assert.Equal("{\"goal\":\"schools\",\"base\":0,\"target\":2,\"current\":2,\"sovereign\":true," +
            "\"end\":180,\"result\":\"won\"}", Canon.Write(state.G["punjabChallenge"]));
        Assert.False(Campaign.PunjabChallengeMonth(state, c));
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
    }

    [Fact]
    public void PunjabOutcomeCoversSubjectTransitAndDefeatedStatuses()
    {
        var punjab = PunjabTag();
        var state = S("{\"t\":180,\"seed\":7,\"player\":\"" + punjab + "\",\"rank\":[\"" + punjab + "\"]," +
            "\"armies\":[],\"msgs\":[],\"log\":[],\"choices\":[],\"prov\":{\"LAH\":{\"id\":\"LAH\",\"n\":\"Lahore\"," +
            "\"o\":\"" + punjab + "\",\"ctl\":\"" + punjab + "\",\"col\":true,\"pop\":100,\"rail\":0,\"build\":[]," +
            "\"factories\":[],\"pops\":[{\"t\":\"CRA\",\"n\":10,\"ld\":0.8,\"inc\":5}],\"bx\":{\"school\":0}}}," +
            "\"c\":{\"" + punjab + "\":{\"tag\":\"" + punjab + "\",\"n\":\"Punjab\",\"alive\":true,\"tr\":10000," +
            "\"stat\":{\"inc\":1000,\"net\":0},\"tech\":{},\"rel\":{},\"war\":[],\"commercialRoute\":{\"until\":200}}}}");
        var c = Helpers.C(state, punjab)!;
        Campaign.PunjabHistoricalOutcome(state, c);
        Assert.Equal("{\"month\":180,\"status\":\"Independent with transit agreement\",\"welfare\":80,\"schools\":0}",
            Canon.Write(c["historicalOutcome"]));
        c.Remove("historicalOutcome");
        c["overlord"] = 1.0;
        Campaign.PunjabHistoricalOutcome(state, c);
        Assert.Equal("Subject", Js.Str(((JsObject)c["historicalOutcome"]!).Get("status")));
        c.Remove("historicalOutcome");
        c["alive"] = false;
        state.G["t"] = 178.0;
        Campaign.PunjabHistoricalOutcome(state, c);
        Assert.Equal("Defeated", Js.Str(((JsObject)c["historicalOutcome"]!).Get("status")));
        Assert.Equal(178.0, Js.Num(((JsObject)c["historicalOutcome"]!).Get("month")));
    }
}
