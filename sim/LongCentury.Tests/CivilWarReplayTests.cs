#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD17c follow-up (#1250): the Civil War armies must stay in the active army list.</summary>
public sealed class CivilWarReplayTests
{
    private static State MakeState()
    {
        var g = (JsObject)Canon.Parse("""
        {"t":300,"seed":7,"player":"USA","price":{},"msgs":[],"log":[],"armies":[],"wars":[],"ev":{},
         "c":{"USA":{"tag":"USA","n":"United States","adj":"American","col":"#fff","alive":true,"ai":false,
                "cap":"RIC","lit":.9,"civ":true,"rel":{},"stat":{"inc":1000,"pop":20},
                "tech":{},"reforms":{"slavery":0},"war":[],"ally":[],"sphere":null,"truce":{},"pres":10}},
         "prov":{
          "RIC":{"id":"RIC","n":"Richmond","o":"USA","ctl":"USA","core":["USA"],"build":[],"pop":10,"f":""},
          "NOL":{"id":"NOL","n":"New Orleans","o":"USA","ctl":"USA","core":["USA"],"build":[],"pop":10,"f":""},
          "WAS":{"id":"WAS","n":"Washington","o":"USA","ctl":"USA","core":["USA"],"build":[],"pop":0,"f":""}}}
        """)!;
        var state = new State(g);
        var units = new List<object?>();
        for (var i = 0; i < 4; i++)
            units.Add(new JsObject { ["k"] = "inf", ["str"] = 10.0, ["org"] = 10.0, ["mob"] = false });
        ((List<object?>)state.G["armies"]!).Add(new JsObject
        {
            ["id"] = "a1", ["o"] = "USA", ["loc"] = "RIC", ["u"] = units, ["naval"] = false,
            ["reb"] = false, ["dest"] = null, ["path"] = new List<object?>(), ["eta"] = 0.0,
            ["siege"] = 0.0, ["gen"] = null,
        });
        return state;
    }

    [Fact]
    public void BothConfederateArmiesStayInTheActiveList()
    {
        var state = MakeState();
        Events.Handlers["civilwar"].Run(state);

        var armies = ((List<object?>)state.G["armies"]!).Cast<JsObject>().ToList();
        var confederate = armies.Where(army => Js.StrictEquals(army.Get("o"), "CSA")).ToList();
        Assert.True(confederate.Count == 2,
            $"total={armies.Count}; tags={string.Join(",", armies.Select(army => army.Get("o")))}; " +
            $"units={armies.Sum(army => ((List<object?>)army["u"]!).Count)}");
        Assert.Equal(4, confederate.Sum(army => ((List<object?>)army["u"]!).Count));
    }

    [Fact]
    public void WinningTheCivilWarAnnexesTheConfederacyAndAbolishesSlavery()
    {
        var state = MakeState();
        Events.Handlers["civilwar"].Run(state);
        var war = ((List<object?>)state.G["wars"]!).Cast<JsObject>()
            .Single(candidate => Js.Truthy(candidate.Get("civil")));

        Diplomacy.EndWar(state, war, "att");

        Assert.False(Js.Truthy(Helpers.C(state, "CSA")!.Get("alive")));
        Assert.Equal(2.0, Js.Num(((JsObject)Helpers.C(state, "USA")!["reforms"]!).Get("slavery")));
        Assert.Equal("USA", Helpers.P(state, "RIC")!.Get("o"));
        Assert.Equal("USA", Helpers.P(state, "NOL")!.Get("o"));
    }
}
