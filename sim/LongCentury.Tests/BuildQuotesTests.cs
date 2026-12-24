#nullable enable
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
        Assert.Equal(before, Canon.Sha256(state.CoreText()));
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
