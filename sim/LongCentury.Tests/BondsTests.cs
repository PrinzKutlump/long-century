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

    [Fact]
    public void HomeBondSeedAndMonthlyInterestMatchTheFormula()
    {
        var state = NewState();
        var country = Country(state);
        Money.SeedHomeBonds(state);
        var bonds = Money.BondsOf(country);
        var bond = Assert.Single(bonds);
        Assert.Equal("d1", bond.Id);
        Assert.Equal("home", bond.Creditor);
        Assert.Equal(1000.0, bond.Principal);
        Assert.Equal(120, bond.TermMonths);
        Assert.Equal(state.T + 120, bond.MaturityMonth);
        Assert.Equal(bond.Principal * bond.RateYear / 12, Money.BondInterest(country), 12);
        Assert.Equal(Money.InterestRate(state, country), bond.RateYear);
    }

    [Fact]
    public void OnlyActiveBondsPayInterest()
    {
        var state = NewState();
        var country = Country(state);
        Money.AddBond(country, new Bond
        {
            Id = "d1", Debtor = "Testland", Creditor = "home", Principal = 1000, RateYear = 0.06,
            IssuedMonth = 120, TermMonths = 120, MaturityMonth = 240, Status = "active", ControlShare = 0,
        });
        Money.AddBond(country, new Bond
        {
            Id = "d2", Debtor = "Testland", Creditor = "home", Principal = 500, RateYear = 0.03,
            IssuedMonth = 120, TermMonths = 60, MaturityMonth = 180, Status = "active", ControlShare = 0,
        });
        Money.AddBond(country, new Bond
        {
            Id = "d3", Debtor = "Testland", Creditor = "home", Principal = 300, RateYear = 0.09,
            IssuedMonth = 120, TermMonths = 60, MaturityMonth = 180, Status = "defaulted", ControlShare = 0.25,
        });
        Assert.Equal(1000 * 0.06 / 12 + 500 * 0.03 / 12, Money.BondInterest(country), 12);
    }

    [Fact]
    public void BondsSurviveSaveAndLoad()
    {
        var state = NewState();
        var country = Country(state);
        Money.SeedHomeBonds(state);
        var loaded = State.FromCore(state.CoreText());
        var loadedCountry = Helpers.C(loaded, "Testland")!;
        var bond = Assert.Single(Money.BondsOf(loadedCountry));
        Assert.Equal("d1", bond.Id);
        Assert.Equal(1000.0, bond.Principal);
        Assert.Equal("active", bond.Status);
        Assert.Equal(Money.BondInterest(country), Money.BondInterest(loadedCountry));
        Assert.Equal(state.CoreText(), loaded.CoreText());
    }
}
