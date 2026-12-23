using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public class MenusViewTests
{
    private static JsObject Menus(State state) =>
        (JsObject)Views(state)["menus"]!;

    private static JsObject Views(State state) => new CommandBridge(state).View();

    [Fact]
    public void View_has_the_three_pages_and_changes_nothing()
    {
        var state = State.NewGame(7, "GBR");
        var before = state.CoreText();
        var menus = Menus(state);
        Assert.Equal(before, state.CoreText());
        Assert.False(state.G.ContainsKey("ns") && !before.Contains("\"ns\""));
        var military = (JsObject)menus["military"]!;
        Assert.NotEmpty((List<object?>)military["muster"]!);
        Assert.NotEmpty((List<object?>)military["theatres"]!);
        Assert.NotEmpty((List<object?>)((JsObject)military["seas"]!)["rows"]!);
        Assert.NotEmpty((List<object?>)menus["claims"]!);
        Assert.NotEmpty((List<object?>)((JsObject)menus["trade"]!)["market"]!);
    }

    [Fact]
    public void A_mustered_brigade_can_be_ordered_and_a_sea_given_a_mission()
    {
        var state = State.NewGame(7, "GBR");
        var bridge = new CommandBridge(state);
        var military = (JsObject)Menus(state)["military"]!;
        var row = (JsObject)((List<object?>)military["muster"]!)[0]!;
        Assert.True(Js.Truthy(Send(bridge, ("kind", "recruit"), ("unit", row["unit"]), ("province", row["province"])).Get("ok")));
        var sea = (JsObject)((List<object?>)((JsObject)military["seas"]!)["rows"]!)[0]!;
        Assert.True(Js.Truthy(Send(bridge, ("kind", "navmission"), ("region", sea["id"]), ("mission", "patrol")).Get("ok")));
        Assert.True(Js.Truthy(Send(bridge, ("kind", "rdest"), ("region", "res")).Get("ok")));
        var after = (JsObject)Menus(state)["military"]!;
        Assert.Single((List<object?>)after["queue"]!);
        Assert.Equal("res", after["rdest"]);
    }

    private static JsObject Send(CommandBridge bridge, params (string Key, object? Value)[] fields)
    {
        var command = bridge.Issue();
        foreach (var (key, value) in fields) command[key] = value;
        return bridge.Apply(command);
    }
}
