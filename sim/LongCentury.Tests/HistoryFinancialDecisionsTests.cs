#nullable enable
using System;
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

[Collection("Static event tables")]
public sealed class HistoryFinancialDecisionsTests
{
    private static readonly (string Id, int Duration, double Rate, bool Worldwide)[] Panics =
    [
        ("panic1837", 12, .18, false), ("panic1857", 10, .16, true),
        ("panic1873", 18, .24, true), ("panic1893", 14, .22, false),
        ("panic1907", 8, .20, false), ("crash1929", 30, .34, true),
    ];

    private static State NewState(string tag)
    {
        var country = new JsObject
        {
            ["tag"] = tag, ["n"] = "Testland", ["alive"] = true, ["ai"] = false, ["cap"] = "C1",
            ["tr"] = 100.0, ["pres"] = 10.0, ["rp"] = 5.0, ["stat"] = new JsObject { ["inc"] = 10.0 },
            ["rel"] = new JsObject(), ["war"] = new List<object?>(), ["ally"] = new List<object?>(),
        };
        var province = new JsObject
        {
            ["id"] = "C1", ["n"] = "Capital", ["o"] = tag, ["ctl"] = tag, ["pop"] = 10.0,
            ["pops"] = new List<object?>
            {
                new JsObject { ["t"] = "LAB", ["c"] = "x", ["n"] = 10.0, ["mil"] = 5.0 },
            },
        };
        return new State(new JsObject
        {
            ["t"] = 100.0, ["seed"] = 1.0, ["player"] = null,
            ["c"] = new JsObject { [tag] = country },
            ["prov"] = new JsObject { ["C1"] = province },
            ["armies"] = new List<object?>(), ["msgs"] = new List<object?>(), ["log"] = new List<object?>(),
            ["ev"] = new JsObject(), ["gp"] = new List<object?>(),
        });
    }

    private static Action OptionRun(State state, string id, int index)
    {
        var card = Events.EventChoiceBuilders[id](state)!;
        var option = (JsObject)((List<object?>)card["opts"]!)[index]!;
        return (Action)option["run"]!;
    }

    [Fact]
    public void RegisterFinancialDecisionsRegistersPanicsAndReliefChoices()
    {
        History.RegisterFinancialDecisions();
        foreach (var (id, _, _, _) in Panics)
        {
            Assert.True(Events.Handlers.ContainsKey(id));
            Assert.True(Events.Handlers.ContainsKey(id + "Relief"));
            Assert.True(Events.EventChoiceBuilders.ContainsKey(id + "Relief"));
            var state = NewState(NationDataIds.Usa);
            Assert.Equal(new[] { NationDataIds.Usa }, Events.Handlers[id + "Relief"].Who!(state));
            Assert.Equal(2, ((List<object?>)((JsObject)Events.EventChoiceBuilders[id + "Relief"](state)!)["opts"]!).Count);
        }
        Assert.True(Events.Handlers.ContainsKey("gold1931"));
        Assert.True(Events.Handlers.ContainsKey("newDeal"));
    }

    [Fact]
    public void FinancialPanicHandlersSetCreditShockValues()
    {
        History.RegisterFinancialDecisions();
        foreach (var (id, duration, rate, worldwide) in Panics)
        {
            var state = NewState(NationDataIds.Usa);
            Events.Handlers[id].Run(state);
            var shock = Assert.IsType<JsObject>(state.G["creditShock"]);
            Assert.Equal(100.0 + duration, Js.Num(shock.Get("until")), 9);
            Assert.Equal(rate, Js.Num(shock.Get("rate")), 9);
            Assert.Equal(worldwide, Js.Truthy(shock.Get("worldwide")));
            var msg = (JsObject)((List<object?>)state.G["msgs"]!)[0]!;
            Assert.Equal("economy", Js.Str(msg.Get("cat")));
        }
    }

    [Fact]
    public void PanicReliefRequiresAnActiveCreditShockAndUsaAlive()
    {
        var state = NewState(NationDataIds.Usa);
        var condition = Events.Handlers["panic1837Relief"].Condition!;
        Assert.False(condition(state));
        state.G["creditShock"] = new JsObject { ["until"] = 101.0, ["worldwide"] = false };
        Assert.True(condition(state));
        state.G["creditShock"] = new JsObject { ["until"] = 100.0 };
        Assert.False(condition(state));
        state.G["creditShock"] = new JsObject { ["until"] = 101.0 };
        ((JsObject)state.Nations[NationDataIds.Usa]!)["alive"] = false;
        Assert.False(condition(state));
    }

    [Fact]
    public void ReliefEaseCreditSpendsOneMonthAndStoresCreditRelief()
    {
        var state = NewState(NationDataIds.Usa);
        state.G["creditShock"] = new JsObject { ["until"] = 120.0, ["worldwide"] = true };
        OptionRun(state, "panic1857Relief", 0)();
        var country = Helpers.C(state, NationDataIds.Usa)!;
        Assert.Equal(90.0, Js.Num(country.Get("tr")), 9);
        Assert.Equal(120.0, Js.Num(country.Get("creditRelief")), 9);
        var pop = (JsObject)((List<object?>)Helpers.P(state, "C1")!["pops"]!)[0]!;
        Assert.Equal(5.0, Js.Num(pop.Get("mil")), 9);
    }

    [Fact]
    public void Gold1931ConditionAndRunUseCreditShockAndEaseCredit()
    {
        var state = NewState(NationDataIds.Gbr);
        var handler = Events.Handlers["gold1931"];
        var shock = new JsObject { ["until"] = 101.0, ["worldwide"] = false };
        state.G["creditShock"] = shock;
        Assert.False(handler.Condition!(state));
        shock["worldwide"] = true;
        Assert.True(handler.Condition(state));
        Assert.Equal(new[] { NationDataIds.Gbr }, handler.Who!(state));

        handler.Run(state);
        var country = Helpers.C(state, NationDataIds.Gbr)!;
        Assert.Equal(90.0, Js.Num(country.Get("tr")), 9);
        Assert.Equal(101.0, Js.Num(country.Get("creditRelief")), 9);
        state.G["t"] = 101.0;
        Assert.False(handler.Condition(state));
    }

    [Fact]
    public void NewDealRequiresTheCrashAndBothOptionsPinTheirEffects()
    {
        History.RegisterFinancialDecisions();
        var state = NewState(NationDataIds.Usa);
        var handler = Events.Handlers["newDeal"];
        Assert.False(handler.Condition!(state));
        ((JsObject)state.G["ev"]!)["crash1929"] = 100.0;
        Assert.True(handler.Condition(state));
        Assert.Equal(new[] { NationDataIds.Usa }, handler.Who!(state));

        var relief = NewState(NationDataIds.Usa);
        ((JsObject)relief.G["ev"]!)["crash1929"] = 100.0;
        OptionRun(relief, "newDeal", 0)();
        var country = Helpers.C(relief, NationDataIds.Usa)!;
        var pop = (JsObject)((List<object?>)Helpers.P(relief, "C1")!["pops"]!)[0]!;
        Assert.Equal(80.0, Js.Num(country.Get("tr")), 9);
        Assert.Equal(3.5, Js.Num(pop.Get("mil")), 9);

        var budget = NewState(NationDataIds.Usa);
        ((JsObject)budget.G["ev"]!)["crash1929"] = 100.0;
        OptionRun(budget, "newDeal", 1)();
        var cautious = Helpers.C(budget, NationDataIds.Usa)!;
        var cautiousPop = (JsObject)((List<object?>)Helpers.P(budget, "C1")!["pops"]!)[0]!;
        Assert.Equal(100.0, Js.Num(cautious.Get("tr")), 9);
        Assert.Equal(6.0, Js.Num(cautiousPop.Get("mil")), 9);
    }
}
