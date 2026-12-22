#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>B541: pin the current behaviour of Economy and Calibration helpers.</summary>
public sealed class EconomyTests
{
    private static State MakeState(params JsObject[] countries)
    {
        var nations = new JsObject();
        foreach (var country in countries) nations[Js.Str(country.Get("tag"))] = country;
        return new State(new JsObject
        {
            ["t"] = 12.0, ["seed"] = 7.0, ["player"] = null, ["price"] = new JsObject(),
            ["pricePrev"] = new JsObject(), ["msgs"] = new List<object?>(),
            ["log"] = new List<object?>(), ["armies"] = new List<object?>(),
            ["wars"] = new List<object?>(), ["ev"] = new JsObject(),
            ["gp"] = new List<object?>(), ["c"] = nations, ["prov"] = new JsObject(),
        });
    }

    private static void AddProvince(State state, JsObject province)
    {
        state.Prov[Js.Str(province.Get("id"))] = province;
        state.RebuildPList();
    }

    [Fact]
    public void LeafHelpersComputeBuyPriceTierCostOccupationRgoAndMobLoss()
    {
        var country = new JsObject
        {
            ["tag"] = "owner-a", ["tariff"] = .1, ["tech"] = new JsObject(),
            ["impSh"] = new JsObject { ["grain"] = .5, ["timber"] = 0.0 },
        };
        var state = MakeState(country);
        state.G["price"] = new JsObject { ["grain"] = 10.0, ["timber"] = 20.0 };
        Assert.Equal(10.5, Economy.BuyPrice(state, country, "grain"), 12);
        Assert.Equal(20.0, Economy.BuyPrice(state, country, "timber"), 12);
        country.Remove("impSh");
        Assert.Equal(10.0, Economy.BuyPrice(state, country, "grain"), 12);

        var bp = new JsObject();
        foreach (var need in (List<object?>)Tables.Get("NEEDS"))
            foreach (var tier in Economy.Tier)
                if (need is JsObject row && row.Get(tier) is JsObject items)
                    foreach (var (good, _) in items) bp[good] = 1.0;
        Assert.Equal(2.4, Economy.TierCost(country, 0, "l", bp), 12);
        Assert.Equal(1.62, Economy.TierCost(country, 0, "e", bp), 12);
        Assert.Equal(.5, Economy.TierCost(country, 0, "x", bp), 12);

        Assert.Equal(.4, Economy.OccMult(new JsObject { ["ctl"] = "owner-a", ["o"] = "owner-b" }));
        Assert.Equal(1.0, Economy.OccMult(new JsObject { ["ctl"] = "owner-a", ["o"] = "owner-a" }));
        Assert.Equal(1.0, Economy.OccMult(new JsObject()));

        state.G["rgoK"] = new JsObject { ["grain"] = .5, ["timber"] = 0.0 };
        Assert.Equal(.5, Economy.RgoK(state, "grain"));
        Assert.Equal(1.0, Economy.RgoK(state, "timber"));
        Assert.Equal(1.0, Economy.RgoK(state, "iron"));
        state.G.Remove("rgoK");
        Assert.Equal(1.0, Economy.RgoK(state, "grain"));

        var province = new JsObject { ["id"] = "P1" };
        Assert.Equal(1.0, Economy.MobLoss(country, province, 10));
        country["mob"] = new JsObject { ["st"] = 3.0 };
        Assert.Equal(1.0, Economy.MobLoss(country, province, 10));
        country["mob"] = new JsObject
        {
            ["st"] = 1.0,
            ["tk"] = new JsObject { ["P1"] = new List<object?> { 0.0, 1.0 } },
        };
        Assert.Equal(.78, Economy.MobLoss(country, province, 9), 12);
        ((JsObject)country["mob"]!)["tk"] = new JsObject { ["P1"] = new List<object?> { 10.0, 10.0 } };
        Assert.Equal(.5, Economy.MobLoss(country, province, 10));
        Assert.Equal(1.0, Economy.MobLoss(country, new JsObject { ["id"] = "P2" }, 10));
    }

    [Fact]
    public void SettleLocalGoodSplitsLocalSurplusAndPoolRatio()
    {
        var rows = new List<JsObject>
        {
            new()
            {
                ["id"] = "P1", ["supply"] = 100.0, ["demand"] = 80.0, ["capacity"] = 100.0,
                ["freight"] = .1, ["extra"] = "kept",
            },
            new()
            {
                ["id"] = "P2", ["supply"] = 50.0, ["demand"] = 100.0, ["capacity"] = 200.0,
                ["freight"] = .2,
            },
        };
        var first = Economy.SettleLocalGood(rows, 140, 10, .2);
        Assert.Equal(new[] { "id", "supply", "demand", "capacity", "freight", "extra", "local", "landed",
            "wanted", "delivered", "received", "fill" }, first[0].Keys.ToArray());
        Assert.Equal(80.0, Js.Num(first[0].Get("local")));
        Assert.Equal(13.0, Js.Num(first[0].Get("landed")), 12);
        Assert.Equal(0.0, Js.Num(first[0].Get("wanted")));
        Assert.Equal(0.0, Js.Num(first[0].Get("delivered")));
        Assert.Equal(80.0, Js.Num(first[0].Get("received")));
        Assert.Equal(1.0, Js.Num(first[0].Get("fill")));
        Assert.Equal("kept", Js.Str(first[0].Get("extra")));
        Assert.Equal(50.0, Js.Num(first[1].Get("local")));
        Assert.Equal(14.0, Js.Num(first[1].Get("landed")), 12);
        Assert.Equal(50 / 1.4, Js.Num(first[1].Get("wanted")), 12);
        Assert.Equal(10.0, Js.Num(first[1].Get("delivered")), 12);
        Assert.Equal(60.0, Js.Num(first[1].Get("received")), 12);
        Assert.Equal(.6, Js.Num(first[1].Get("fill")), 12);

        var none = Economy.SettleLocalGood(rows, 0, 10, .2);
        Assert.Equal(0.0, Js.Num(none[1].Get("delivered")));
        Assert.Equal(0.0, Js.Num(none[1].Get("received")));
        Assert.Equal(0.0, Js.Num(none[1].Get("fill")));
    }

    [Fact]
    public void AllocateLocalHouseholdsWritesPilotMarketEntries()
    {
        var tag = "owner-a";
        var country = new JsObject
        {
            ["tag"] = tag, ["tariff"] = .2, ["impSh"] = new JsObject(),
            ["fill"] = new JsObject(), ["bp"] = new JsObject(),
        };
        var state = MakeState(country);
        var goods = Tables.List("PILOT_GOODS").Cast<string>().ToList();
        var supplyRow = new JsObject();
        var demandRow = new JsObject();
        for (var i = 0; i < goods.Count; i++)
        {
            ((JsObject)country["bp"]!)[goods[i]] = 10.0 + i;
            ((JsObject)state.G["pricePrev"]!)[goods[i]] = (double)(i + 1);
            supplyRow[goods[i]] = 100.0;
            demandRow[goods[i]] = 50.0;
        }
        var province = new JsObject { ["id"] = "P1", ["o"] = tag, ["ctl"] = tag, ["rail"] = 0.0 };
        AddProvince(state, province);
        var supply = new JsObject { ["P1"] = supplyRow };
        var demand = new JsObject { ["P1"] = demandRow };
        Economy.AllocateLocalHouseholds(state, country, new List<object?> { province }, supply, demand);
        var market = Assert.IsType<JsObject>(province["localMarket"]);
        for (var i = 0; i < goods.Count; i++)
        {
            var entry = Assert.IsType<JsObject>(market[goods[i]]);
            var expectedLanded = (10.0 + i) * (1 + .12);
            Assert.Equal("P1", Js.Str(entry.Get("id")));
            Assert.Equal(100.0, Js.Num(entry.Get("supply")));
            Assert.Equal(50.0, Js.Num(entry.Get("demand")));
            Assert.Equal(50.0, Js.Num(entry.Get("capacity")));
            Assert.Equal(.12, Js.Num(entry.Get("freight")), 12);
            Assert.Equal(50.0, Js.Num(entry.Get("local")));
            Assert.Equal(0.0, Js.Num(entry.Get("wanted")));
            Assert.Equal(0.0, Js.Num(entry.Get("delivered")));
            Assert.Equal(50.0, Js.Num(entry.Get("received")));
            Assert.Equal(1.0, Js.Num(entry.Get("fill")));
            Assert.Equal(50.0, Js.Num(entry.Get("available")));
            Assert.Equal(0.0, Js.Num(entry.Get("unallocated")));
            Assert.Equal(12.0, Js.Num(entry.Get("month")));
            Assert.Equal(expectedLanded, Js.Num(entry.Get("landed")), 12);
            Assert.Equal(0.0, Js.Num(entry.Get("purchased")));
            Assert.Equal(0.0, Js.Num(entry.Get("basePaid")));
            Assert.Equal(0.0, Js.Num(entry.Get("freightPaid")));
        }
    }

    [Fact]
    public void BilateralOrdersSkipsRoutesWithoutLiveSellerOrDepot()
    {
        var buyer = new JsObject
        {
            ["tag"] = "buyer-a", ["n"] = "Buyer", ["alive"] = true, ["tr"] = 100.0,
            ["war"] = new List<object?>(),
            ["commercialRoute"] = new JsObject
            {
                ["seller"] = "seller-a", ["good"] = "grain", ["until"] = 30.0,
                ["rights"] = new List<object?> { "trade" },
            },
        };
        var seller = new JsObject
        {
            ["tag"] = "seller-a", ["n"] = "Seller", ["alive"] = true, ["tr"] = 100.0,
            ["war"] = new List<object?>(),
        };
        var state = MakeState(buyer, seller);
        var supply = new JsObject
        {
            ["seller-a"] = new JsObject { ["grain"] = 100.0 },
            ["buyer-a"] = new JsObject { ["grain"] = 0.0 },
        };
        var demand = new JsObject
        {
            ["seller-a"] = new JsObject { ["grain"] = 0.0 },
            ["buyer-a"] = new JsObject { ["grain"] = 50.0 },
        };
        var exports = new JsObject { ["seller-a"] = new JsObject { ["grain"] = 0.0 } };
        var imports = new JsObject { ["buyer-a"] = new JsObject { ["grain"] = 0.0 } };
        Assert.Empty(Economy.BilateralOrders(state, supply, demand, exports, imports));
        Assert.Equal(100.0, Js.Num(buyer.Get("tr")));
        Assert.Equal(100.0, Js.Num(seller.Get("tr")));
        Assert.Equal(0.0, Js.Num(((JsObject)exports["seller-a"]!).Get("grain")));
        Assert.Equal(0.0, Js.Num(((JsObject)imports["buyer-a"]!).Get("grain")));
    }
}
