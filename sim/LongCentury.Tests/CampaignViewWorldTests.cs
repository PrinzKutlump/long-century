#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using LongCentury.Sim;
using Xunit;
using Xunit.Abstractions;

namespace LongCentury.Tests;

/// <summary>PLAY2b: the live campaign view carries units, provinces and world prices without writing state.</summary>
public sealed class CampaignViewWorldTests(ITestOutputHelper output)
{
    private static JsObject Fixture()
    {
        var path = Path.Join(Data.FindExportDir(AppContext.BaseDirectory), "..", "..",
            "godot", "tests", "fixtures", "campaign_view_seed7.json");
        return Assert.IsType<JsObject>(Canon.Parse(File.ReadAllText(path)));
    }

    [Fact]
    public void NewGameViewHasAllProvincesAndGreatPowerUnits()
    {
        var state = State.NewGame(7);
        var before = state.CoreText();
        // Warm-up call so JIT and first-use costs are not in the timed build.
        new CommandBridge(state).View();
        var watch = Stopwatch.StartNew();
        var view = new CommandBridge(state).View();
        watch.Stop();
        Assert.NotNull(view);
        Assert.Equal(before, state.CoreText());

        var provinces = Assert.IsType<List<object?>>(view!["provinces"]);
        Assert.Equal(184, provinces.Count);
        var units = Assert.IsType<List<object?>>(view["units"]);
        var owners = units.Select(u => Js.Str(Assert.IsType<JsObject>(u).Get("owner"))).ToHashSet(StringComparer.Ordinal);
        foreach (var power in new[] { "GBR", "FRA", "PRU", "RUS" })
            Assert.Contains(power, owners);

        var size = Canon.Write(view).Length / 1024.0;
        // Reported, not asserted: the ticket asks the PR to state a build above 30 ms.
        output.WriteLine($"Month-0 view build {watch.Elapsed.TotalMilliseconds:F1} ms, JSON about {size:F0} KB");
    }

    [Fact]
    public void ViewKeysMatchTheFixture()
    {
        var view = Assert.IsType<JsObject>(new CommandBridge(State.NewGame(7)).View());
        var fixture = Fixture();

        var expectedUnit = Assert.IsType<JsObject>(Assert.IsType<List<object?>>(fixture["units"])[0]);
        var unit = Assert.IsType<JsObject>(Assert.IsType<List<object?>>(view["units"])[0]);
        Assert.All(expectedUnit.Keys, key => Assert.True(unit.ContainsKey(key), key));

        var expectedProvince = Assert.IsType<JsObject>(Assert.IsType<List<object?>>(fixture["provinces"])[0]);
        var province = Assert.IsType<JsObject>(Assert.IsType<List<object?>>(view["provinces"])[0]);
        Assert.All(expectedProvince.Keys, key => Assert.True(province.ContainsKey(key), key));

        var world = Assert.IsType<JsObject>(view["world"]);
        Assert.All(new[] { "price", "wars", "coalitions" }, key => Assert.True(world.ContainsKey(key), key));
    }

    [Fact]
    public void WorldBaseCarriesEveryGoodsPriceOf1836()
    {
        var state = State.NewGame(7);
        var before = state.CoreText();
        var view = Assert.IsType<JsObject>(new CommandBridge(state).View());
        Assert.Equal(before, state.CoreText());

        var goods = Assert.IsType<JsObject>(Tables.Get("GOODS"));
        var world = Assert.IsType<JsObject>(view["world"]);
        var @base = Assert.IsType<JsObject>(world["base"]);
        Assert.Equal(goods.Keys.Count(), @base.Count);
        foreach (var good in goods.Keys)
            Assert.Equal(Js.Num(Assert.IsType<JsObject>(goods[good]).Get("p")), Js.Num(@base[good]), 10);
        Assert.Equal(2.0, Js.Num(@base["grain"]), 10);
    }

    [Fact]
    public void EditingTheProjectedProvincesDoesNotChangeTheState()
    {
        var state = State.NewGame(7);
        var before = state.CoreText();
        var view = Assert.IsType<JsObject>(new CommandBridge(state).View());
        var province = Assert.IsType<JsObject>(Assert.IsType<List<object?>>(view["provinces"])[0]);
        province["name"] = "changed";
        var cores = Assert.IsType<List<object?>>(province["cores"]);
        cores.Add("XXX");
        Assert.Equal(before, state.CoreText());
    }
}
