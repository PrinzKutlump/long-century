#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>TEST-EconIncome (B513): pins the current EconIncome.Run arithmetic on a one-province fixture.</summary>
public sealed class EconIncomeTests
{
    private const string SlaveType = "SLA";
    private static readonly string[] PopTypes =
        { "ARI", "CAP", "CLE", "BUR", "OFF", "ART", "CLK", "CRA", "FAR", "LAB", "SOL", "SLA" };

    private sealed record World(State State, string Tag, JsObject Country, JsObject Province);

    private static World Fixture(double treasury = 1000, double debt = 500, double farmOutput = 10,
        params (string Type, double Size)[] pops)
    {
        var state = State.NewGame(7);
        string tag = "", provinceId = "";
        foreach (var (key, value) in state.Nations)
        {
            var nation = (JsObject)value!;
            if (!Js.Truthy(nation.Get("alive"))) continue;
            var owned = Helpers.ProvsOf(state, key);
            if (owned.Count == 0) continue;
            tag = key;
            provinceId = Js.Str(owned[0].Get("id"));
            break;
        }
        if (tag.Length == 0) throw new InvalidOperationException("No alive nation with a province");
        foreach (var (key, value) in state.Nations)
            if (key != tag) ((JsObject)value!)["alive"] = false;
        foreach (var id in state.Prov.Keys.Where(id => id != provinceId).ToList()) state.Prov.Remove(id);
        state.RebuildPList();
        var country = (JsObject)state.Nations[tag]!;
        // Public works now default to 15% for every nation (P3). These fixtures test their own rules, so they switch works off.
        country["works"] = 0.0;
        var province = state.PList[0];
        var prices = new JsObject { ["grain"] = 2.0 };
        state.G["t"] = 100.0;
        state.G["price"] = prices;
        province["o"] = tag;
        province["ctl"] = tag;
        province["farm"] = farmOutput > 0 ? "grain" : null;
        province["mine"] = null;
        province["_out"] = new JsObject { ["farm"] = farmOutput, ["grain"] = 0.0, ["mine"] = 0.0 };
        province["factories"] = new List<object?>();
        province["_art"] = null;
        province["artW"] = new JsObject();
        province["build"] = new List<object?>();
        province["localMarket"] = null;
        province["_craUn"] = 0.0;
        var counts = new JsObject();
        foreach (var type in PopTypes) counts[type] = 0.0;
        var popList = new List<object?>();
        foreach (var (type, size) in pops)
        {
            counts[type] = size;
            popList.Add(new JsObject { ["t"] = type, ["n"] = size, ["cash"] = 0.0, ["ld"] = 0.0, ["ed"] = 0.0, ["xd"] = 0.0 });
        }
        province["_n"] = counts;
        province["pops"] = popList;
        country["alive"] = true;
        country["tag"] = tag;
        country["ai"] = false;
        country["civ"] = false;
        country["tr"] = treasury;
        country["debt"] = debt;
        country["inv"] = 0.0;
        country["capPool"] = 0.0;
        country["insol"] = 0.0;
        country["noBorrow"] = 0.0;
        country["tariff"] = 0.0;
        country["sold"] = new JsObject { ["grain"] = 1.0 };
        country["bp"] = new JsObject();
        country["fill"] = new JsObject();
        country["home"] = new JsObject();
        country["impSh"] = new JsObject();
        country["stat"] = new JsObject { ["tariffs"] = 0.0, ["inc"] = 100.0 };
        country["sp"] = new JsObject { ["mil"] = 0.0, ["edu"] = 0.0, ["adm"] = 0.0, ["soc"] = 0.0 };
        var reforms = new JsObject { ["unemp"] = 0.0, ["pension"] = 0.0, ["health"] = 0.0, ["wage"] = 0.0 };
        country["reforms"] = reforms;
        country["tc"] = new List<object?> { new List<object?> { 1.0, 10.0 }, new List<object?> { 1.0, 10.0 } };
        country["tax"] = new List<object?> { 0.1, 0.2, 0.3 };
        country["eff"] = new JsObject { ["tax"] = 1.0, ["admin"] = 1.0 };
        country["tech"] = new JsObject();
        country["bonds"] = new List<object?>();
        country["exportRelief"] = null;
        country["landRevenue"] = null;
        country["gwx"] = null;
        country["_bx"] = null;
        country["companyBudget"] = null;
        country["_cpAvg"] = 0.0;
        country["_govPay"] = 0.0;
        return new World(state, tag, country, province);
    }

    private static void Run(World world)
    {
        var gov = new JsObject();
        gov[world.Tag] = new JsObject();
        Func<string, List<JsObject>> provinces = tag => tag == world.Tag
            ? new List<JsObject> { world.Province } : new List<JsObject>();
        var core = new EconCore.Result(
            new List<JsObject> { world.Province }, new JsObject(), gov, new JsObject(), provinces);
        EconIncome.Run(world.State, true, core);
    }

    private static JsObject Pop(World world, string type) =>
        world.Province["pops"] is List<object?> list
            ? list.Cast<JsObject>().Single(pop => Js.Str(pop.Get("t")) == type)
            : throw new InvalidOperationException("missing pop");

    [Fact]
    public void RunPostsFarmIncomeToGrossAndGdp()
    {
        var world = Fixture(1000, 500, 10, ("FAR", 100), ("ARI", 50));
        Run(world);
        var state = world.State;
        var country = world.Country;
        Assert.Equal(16.0, Js.Num(Pop(world, "FAR").Get("_gross")), 10);
        Assert.Equal(0.0, Js.Num(Pop(world, "ARI").Get("_gross")), 10);
        Assert.Equal(4.0, Js.Num(country.Get("_ari")), 10);
        Assert.Equal(0.0, Js.Num(country.Get("_cap")), 10);
        Assert.Equal(20.0, Js.Num(country.Get("_gdp")), 10);
        Assert.Equal(20.0, Js.Num(((JsObject)country["stat"]!).Get("gdp")), 10);
        Assert.Empty(((JsObject)country["_inc"]!).Keys);
        Assert.Equal(0.0, Js.Num(((JsObject)country["stat"]!).Get("dividendsIn")), 10);
        Assert.Equal(0.0, Js.Num(((JsObject)country["stat"]!).Get("dividendsOut")), 10);
    }

    [Fact]
    public void RunRentsPaysLandRentAndTaxesEachPop()
    {
        var world = Fixture(1000, 500, 10, ("FAR", 100), ("ARI", 50));
        Run(world);
        var farmers = Pop(world, "FAR");
        var aristocrats = Pop(world, "ARI");
        Assert.Equal(16.0, Js.Num(farmers.Get("inc")), 10);
        Assert.Equal(1.6, Js.Num(farmers.Get("_tax")), 10);
        Assert.Equal(14.4, Js.Num(farmers.Get("cash")), 10);
        Assert.Equal(4.0, Js.Num(aristocrats.Get("inc")), 10);
        Assert.Equal(1.2, Js.Num(aristocrats.Get("_tax")), 10);
        // P3 (#2243): the only middle or rich pop also gets the whole month's interest on the 500 debt, on top of 4.0 - 1.2.
        const double interest = 500 * (.03 + .012 * (500.0 / 1200) + .004 * (500.0 / 1200) * (500.0 / 1200)) / 12;
        Assert.Equal(2.8 + interest, Js.Num(aristocrats.Get("cash")), 10);
        var stat = (JsObject)world.Country["stat"]!;
        var n = (JsObject)stat["N"]!;
        Assert.Equal(100.0, Js.Num(n.Get("FAR")), 10);
        Assert.Equal(50.0, Js.Num(n.Get("ARI")), 10);
        Assert.Equal(150.0, Js.Num(stat.Get("pop")), 10);
        Assert.Equal(0.0, Js.Num(world.Country.Get("_govPay")), 10);
    }

    [Fact]
    public void RunTreasuryAppliesTaxesRepaysDebtAndSetsSummary()
    {
        var world = Fixture(1000, 500, 10, ("FAR", 100), ("ARI", 50));
        Run(world);
        var country = world.Country;
        var stat = (JsObject)country["stat"]!;
        Assert.Equal(2.8, Js.Num(stat.Get("taxes")), 10);
        Assert.Equal(2.8, Js.Num(stat.Get("inc")), 10);
        // P3 (#2243): the opening 500 debt now pays a month's interest. Income 100 (last month) and a top-8 rank give
        // .03 + .012 * d + .004 * d * d with d = 500 / 1200, so 500 * .035694444 / 12 = 1.4872685185 in exp, off net and tr.
        const double interest = 500 * (.03 + .012 * (500.0 / 1200) + .004 * (500.0 / 1200) * (500.0 / 1200)) / 12;
        Assert.Equal(interest, Js.Num(stat.Get("exp")), 10);
        Assert.Equal(0.0, Js.Num(stat.Get("gov")), 10);
        Assert.Equal(0.0, Js.Num(stat.Get("pay")), 10);
        Assert.Equal(interest, Js.Num(stat.Get("interest")), 10);
        Assert.Equal(2.8 - interest, Js.Num(stat.Get("net")), 10);
        Assert.Equal(-500.0, Js.Num(stat.Get("debtChange")), 10);
        Assert.Equal(502.8 - interest, Js.Num(country.Get("tr")), 10);
        Assert.Equal(0.0, Js.Num(country.Get("debt")), 10);
        Assert.Equal(0.25, Js.Num(((JsObject)country["eff"]!).Get("tax")), 10);
        Assert.Equal(0.4, Js.Num(((JsObject)country["eff"]!).Get("admin")), 10);
    }

    /// <summary>P3 (#2243): the same month with and without debt; only interest may differ, and it only changes hands.</summary>
    [Theory]
    [InlineData(false, 1000)]
    [InlineData(true, 1000)]
    [InlineData(false, 0)] // the state borrows to pay the interest
    [InlineData(true, 0)]
    public void InterestMovesFromTheTreasuryToTheHoldersAndNoMoneyIsLost(bool bonded, double treasury)
    {
        World Month(double debt)
        {
            var world = Fixture(treasury, debt, 10, ("FAR", 100), ("ARI", 50), ("CLK", 150));
            if (bonded) Money.SeedHomeBonds(world.State);
            Run(world);
            return world;
        }
        static double Cash(World w, string type) => Js.Num(Pop(w, type).Get("cash"));
        // Treasury less debt, so that borrowing or repaying does not count as a gain or a loss.
        static double State(World w) => Js.Num(w.Country.Get("tr")) - Js.Num(w.Country.Get("debt"));
        World free = Month(0), owing = Month(400);
        var interest = Js.Num(((JsObject)owing.Country["stat"]!).Get("interest"));
        Assert.True(interest > 0);
        var lost = State(free) - (State(owing) + 400);
        double aristocrats = Cash(owing, "ARI") - Cash(free, "ARI"), clerks = Cash(owing, "CLK") - Cash(free, "CLK");
        Assert.Equal(interest, lost, 9);
        Assert.Equal(lost, aristocrats + clerks, 9);
        Assert.Equal(interest / 4, aristocrats, 9); // 50 of the 200 holders
        Assert.Equal(Cash(free, "FAR"), Cash(owing, "FAR"), 10); // the poor get nothing
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InterestIsNotChargedWhenNobodyHoldsTheDebt(bool bonded)
    {
        var world = Fixture(1000, 500, 10, ("FAR", 100));
        if (bonded) Money.SeedHomeBonds(world.State);
        Run(world);
        var stat = (JsObject)world.Country["stat"]!;
        Assert.Equal(0.0, Js.Num(stat.Get("interest")), 10);
        Assert.Equal(1000 + Js.Num(stat.Get("inc")), Js.Num(world.Country.Get("tr")) + 500, 10); // only the 500 repaid left
    }

    [Fact]
    public void RunTreasuryBorrowsWhenTreasuryGoesNegative()
    {
        var world = Fixture(-10, 0, 10, ("FAR", 100), ("ARI", 50));
        Run(world);
        var country = world.Country;
        var stat = (JsObject)country["stat"]!;
        Assert.Equal(2.8, Js.Num(stat.Get("net")), 10);
        Assert.Equal(2.8, Js.Num(country.Get("tr")), 10);
        Assert.Equal(10.0, Js.Num(country.Get("debt")), 10);
        Assert.Equal(0.0, Js.Num(country.Get("insol")), 10);
        Assert.Equal(10.0, Js.Num(stat.Get("debtChange")), 10);
    }

    [Fact]
    public void RunTreasuryPaysExportReliefToHouseholds()
    {
        var world = Fixture(100, 0, 10, ("FAR", 100), ("ARI", 50));
        var relief = new JsObject { ["until"] = 101.0, ["exposure"] = 1.0 };
        world.Country["exportRelief"] = relief;
        Run(world);
        var country = world.Country;
        var stat = (JsObject)country["stat"]!;
        Assert.Equal(0.14, Js.Num(stat.Get("exp")), 10);
        Assert.Equal(2.66, Js.Num(stat.Get("net")), 10);
        Assert.Equal(102.66, Js.Num(country.Get("tr")), 10);
        Assert.Equal(14.54, Js.Num(Pop(world, "FAR").Get("cash")), 10);
        Assert.Equal(2.8, Js.Num(Pop(world, "ARI").Get("cash")), 10);
    }

    [Fact]
    public void RunSetsSlaveTaxToZero()
    {
        var world = Fixture(1000, 500, 10, ("FAR", 100), (SlaveType, 100));
        Run(world);
        var slaves = Pop(world, SlaveType);
        Assert.Equal(1.5, Js.Num(slaves.Get("inc")), 10);
        Assert.Equal(0.0, Js.Num(slaves.Get("_tax")), 10);
        Assert.Equal(1.5, Js.Num(slaves.Get("cash")), 10);
        var slaveShare = 100.0 / (100.0 + 100.0 + 1e-9);
        Assert.Equal(20.0 * (1 - slaveShare), Js.Num(Pop(world, "FAR").Get("inc")), 10);
    }
}
