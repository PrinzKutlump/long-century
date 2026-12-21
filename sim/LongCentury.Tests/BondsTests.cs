#nullable enable
using System;
using System.Linq;
using System.Reflection;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>FIN2a (#1479, B368): bond fields and the start-of-game home bond helper.</summary>
public sealed class BondsTests
{
    private static State NewState(double debt = 1000.0, double income = 100.0) =>
        new((JsObject)Canon.Parse(
            "{\"t\":120,\"player\":null,\"rank\":[],\"c\":{\"Testland\":{\"tag\":\"Testland\",\"debt\":" +
            debt.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            ",\"stat\":{\"inc\":" + income.ToString(System.Globalization.CultureInfo.InvariantCulture) + "}}}}")!);

    private static JsObject Country(State state) => Helpers.C(state, "Testland")!;

    [Fact]
    public void BondHasExactlyTheSpecFields()
    {
        var fields = typeof(Bond).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[]
        {
            "ControlShare", "Creditor", "Debtor", "Id", "IssuedMonth", "MaturityMonth", "Principal",
            "RateYear", "Status", "TermMonths",
        }, fields);
    }

    [Fact]
    public void HomeBondFromDebtMatchesTheSpec()
    {
        var state = NewState();
        var country = Country(state);
        var bond = Bonds.FromDebt(state, country, "d1");
        Assert.Equal("d1", bond.Id);
        Assert.Equal("Testland", bond.Debtor);
        Assert.Equal("home", bond.Creditor);
        Assert.NotEqual(bond.Debtor, bond.Creditor);
        Assert.Equal(1000.0, bond.Principal);
        Assert.Equal(Money.InterestRate(state, country), bond.RateYear);
        Assert.Equal(state.T, bond.IssuedMonth);
        Assert.Equal(120, bond.TermMonths);
        Assert.Equal(bond.IssuedMonth + bond.TermMonths, bond.MaturityMonth);
        Assert.Equal("active", bond.Status);
        Assert.Equal(0.0, bond.ControlShare);
        var activePrincipal = new[] { bond }.Where(b => b.Status == "active").Sum(b => b.Principal);
        Assert.Equal(Js.Num(country.Get("debt")), activePrincipal, 2);
    }

    [Fact]
    public void BondIdAndPrincipalAreValidated()
    {
        var state = NewState();
        var country = Country(state);
        Assert.Throws<ArgumentException>(() => Bonds.FromDebt(state, country, "bond1"));
        var empty = NewState(0);
        Assert.Throws<ArgumentOutOfRangeException>(() => Bonds.FromDebt(empty, Country(empty), "d1"));
    }
}
