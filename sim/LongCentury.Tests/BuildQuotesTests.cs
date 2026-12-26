#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class BuildQuotesTests
{
    private static State NewState() => State.NewGame(7, "OTT");

    [Fact]
    public void QuotesDoNotChangeTheState()
    {
        var state = NewState();
        var country = Helpers.C(state, "OTT")!;
        var before = Canon.Sha256(state.CoreText());
        foreach (var kind in new[] { "rail", "school", "fort", "irr", "bank" })
            Buildings.BuildQuotes(state, country, kind);
        foreach (var good in ((List<object?>)Buildings.QuoteKinds()["factories"]!).Cast<string>())
            Buildings.FactoryQuotes(state, country, good);
        Buildings.GreatWorkQuotes(state, country);
        Assert.Equal(before, Canon.Sha256(state.CoreText()));
    }

    [Fact]
    public void QuoteKindsListsRailThenEveryBuildingFactoryGoodAndWork()
    {
        var kinds = Buildings.QuoteKinds();
        var buildings = ((List<object?>)kinds["buildings"]!).Cast<string>().ToList();
        var bld = ((JsObject)Tables.Get("BLD")).Keys.ToList();
        Assert.Equal(1 + bld.Count, buildings.Count);
        Assert.Equal("rail", buildings[0]);
        Assert.Equal(bld, buildings.Skip(1).ToList());
        var factories = ((List<object?>)kinds["factories"]!).Cast<string>().ToList();
        Assert.Equal(((JsObject)Tables.Get("RECIPE")).Keys.ToList(), factories);
        var works = ((List<object?>)kinds["works"]!).Cast<string>().ToList();
        Assert.Equal(Tables.List("GW").OfType<JsObject>().Select(w => Js.Str(w.Get("id"))).ToList(), works);
    }

    [Fact]
    public void EveryBuildingKindHasAnEffectAndOneKeyPerRow()
    {
        var state = NewState();
        var country = Helpers.C(state, "OTT")!;
        foreach (var kind in ((List<object?>)Buildings.QuoteKinds()["buildings"]!).Cast<string>())
        {
            var quotes = Buildings.BuildQuotes(state, country, kind);
            Assert.True(((string)quotes["effect"]!).Length > 0, kind + " has no effect text");
            Assert.All((JsObject)quotes["rows"]!, r => Assert.True(
                ((JsObject)r.Value!).ContainsKey("why") ^ ((JsObject)r.Value!).ContainsKey("cost"),
                r.Key + " in " + kind + " has neither or both"));
        }
    }

    [Fact]
    public void EveryFactoryGoodHasAnEffectAndTheGamesOwnReasons()
    {
        var state = State.NewGame(7, "GBR");
        var country = Helpers.C(state, "GBR")!;
        foreach (var good in ((List<object?>)Buildings.QuoteKinds()["factories"]!).Cast<string>())
        {
            var quotes = Buildings.FactoryQuotes(state, country, good);
            Assert.True(((string)quotes["effect"]!).Length > 0, good + " has no effect text");
            foreach (var (id, value) in (JsObject)quotes["rows"]!)
            {
                var row = (JsObject)value!;
                var blocked = row.ContainsKey("why");
                Assert.True(blocked ^ row.ContainsKey("cost"), id + " in " + good + " has neither or both");
                if (blocked)
                    Assert.Equal(Js.Str(Buildings.FactoryCan(country, Helpers.P(state, id)!, good).Get("why")),
                        row["why"]);
            }
        }
    }

    [Fact]
    public void ClothesMillHasTheBuildCommandsPriceAtMarketValue()
    {
        var state = State.NewGame(7, "GBR");
        var country = Helpers.C(state, "GBR")!;
        var quotes = Buildings.FactoryQuotes(state, country, "clothes");
        Assert.Equal("Makes clothes from fabric.", quotes["effect"]);
        var open = ((JsObject)quotes["rows"]!).Select(r => (JsObject)r.Value!)
            .FirstOrDefault(r => r.ContainsKey("cost"));
        Assert.NotNull(open);
        var materials = Projects.BuildCost();
        var premium = Projects.FacPrem(country);
        foreach (var key in materials.Keys)
            materials[key] = Helpers.Round(Js.Num(materials[key]) * premium);
        Assert.Equal(Buildings.BldMoney(state, materials), Js.Num(open!["cost"]));
    }

    [Fact]
    public void AnUncivilizedNationCannotQuoteAClothesMill()
    {
        var state = NewState();
        var country = Helpers.C(state, "OTT")!;
        var rows = (JsObject)Buildings.FactoryQuotes(state, country, "clothes")["rows"]!;
        Assert.All(rows, r =>
        {
            var row = (JsObject)r.Value!;
            Assert.True(row.ContainsKey("why"), r.Key + " is open");
            Assert.False(row.ContainsKey("cost"), r.Key + " has a price");
        });
    }

    [Fact]
    public void GreatWorkRowsCarryEffectMonthsAndPriceOrReason()
    {
        var state = NewState();
        var country = Helpers.C(state, "OTT")!;
        var rows = (JsObject)Buildings.GreatWorkQuotes(state, country)["rows"]!;
        Assert.Equal(Tables.List("GW").OfType<JsObject>().Count(), rows.Count);
        Assert.All(rows, r =>
        {
            var row = (JsObject)r.Value!;
            Assert.True(((string)row["name"]!).Length > 0, r.Key + " has no name");
            Assert.True(((string)row["effect"]!).Length > 0, r.Key + " has no effect text");
            Assert.True(Js.Num(row["months"]) > 0, r.Key + " has no months");
            Assert.True(row.ContainsKey("why") ^ row.ContainsKey("cost"), r.Key + " has neither or both");
        });
        var univ = (JsObject)rows["univ"]!;
        Assert.Equal(50000.0, Js.Num(univ["cost"]));
        Assert.Equal(30.0, Js.Num(univ["months"]));
        Assert.False(univ.ContainsKey("why"));
        var exhib = (JsObject)rows["exhib"]!;
        Assert.Equal("Not before 1850.", exhib["why"]);
        Assert.False(exhib.ContainsKey("cost"));
    }

    [Fact]
    public void BuildingRowsMatchTheGamesOwnCostAndWorth()
    {
        var state = NewState();
        var country = Helpers.C(state, "OTT")!;
        var rows = (JsObject)Buildings.BuildQuotes(state, country, "school")["rows"]!;
        var (id, row) = rows.Select(r => (r.Key, (JsObject)r.Value!)).First(r => !r.Item2.ContainsKey("why"));
        var pay = Buildings.BldPay(state, country, Helpers.P(state, id)!, "school");
        Assert.Equal(pay["cost"], row["cost"]);
        Assert.Equal(pay["net"], row["net"]);
        Assert.Equal(pay["val"], row["val"]);
        Assert.Equal(pay["why"], row["gain"]);
    }

    [Fact]
    public void RailRowsHaveAPriceAndNoWorthAndRefusalsSayWhy()
    {
        var state = NewState();
        var country = Helpers.C(state, "OTT")!;
        var rows = (JsObject)Buildings.BuildQuotes(state, country, "rail")["rows"]!;
        Assert.All(rows, r => Assert.False(((JsObject)r.Value!).ContainsKey("net")));
        Assert.Contains(rows, r => Js.Or0(((JsObject)r.Value!).Get("cost")) > 0);
        var bank = (JsObject)Buildings.BuildQuotes(state, country, "bank")["rows"]!;
        Assert.All(bank, r => Assert.True(((JsObject)r.Value!).ContainsKey("why")));
    }
}
