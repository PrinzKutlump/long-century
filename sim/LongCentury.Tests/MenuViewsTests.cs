using System.Collections.Generic;
using System.IO;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public class MenuViewsTests
{
    private static State Start() => State.NewGame(7, "OTT");

    [Fact]
    public void Menus_leave_the_state_untouched()
    {
        var state = Start();
        var before = state.CoreText();
        var had = state.Nations["OTT"] is JsObject c && c.ContainsKey("_fl");
        foreach (var page in new[] { "works", "eco", "research" })
            Assert.NotNull(MenuViews.Build(state, page));
        Assert.Equal(before, state.CoreText());
        Assert.Equal(had, ((JsObject)state.Nations["OTT"]!).ContainsKey("_fl"));
    }

    [Fact]
    public void Works_offers_projects_that_the_order_accepts()
    {
        var state = Start();
        var view = MenuViews.Build(state, "works")!;
        var province = ((List<object?>)view["provinces"]!).Cast<JsObject>()
            .First(p => Js.Str(((JsObject)((JsObject)p["cells"]!)["school"]!)["st"]) == "can");
        var bridge = new CommandBridge(state);
        var order = bridge.Issue();
        order["kind"] = "building";
        order["province"] = province["id"];
        order["building"] = "school";
        Assert.True(Js.Truthy(bridge.Apply(order).Get("ok")));
        var after = MenuViews.Build(state, "works")!;
        Assert.Single((List<object?>)((JsObject)after["orders"]!)["going"]!);
    }

    [Fact]
    public void Import_policy_order_changes_only_to_known_values()
    {
        var state = Start();
        var bridge = new CommandBridge(state);
        var order = bridge.Issue();
        order["kind"] = "importPolicy";
        order["policy"] = "gold";
        Assert.False(Js.Truthy(bridge.Apply(order).Get("ok")));
        order["policy"] = "industry";
        Assert.True(Js.Truthy(bridge.Apply(order).Get("ok")));
        Assert.Equal("industry", Js.Str(((JsObject)state.Nations["OTT"]!)["importPolicy"]));
    }

    [Fact]
    public void Economy_lists_the_market()
    {
        Assert.NotEmpty((List<object?>)MenuViews.Build(Start(), "eco")!["market"]!);
    }
}
