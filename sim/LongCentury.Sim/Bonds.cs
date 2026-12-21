#nullable enable
using System;

namespace LongCentury.Sim;

/// <summary>FIN2a (#1479, B368): one debt bond. Fields follow docs/specs/BONDS.md; no behaviour is wired yet.</summary>
public sealed class Bond
{
    public string Id { get; set; } = "";
    public string Debtor { get; set; } = "";
    public string Creditor { get; set; } = "";
    public double Principal { get; set; }
    public double RateYear { get; set; }
    public int IssuedMonth { get; set; }
    public int TermMonths { get; set; }
    public int MaturityMonth { get; set; }
    public string Status { get; set; } = "active";
    public double ControlShare { get; set; }
}

/// <summary>FIN2a (#1479, B368): bond data helper. Money rules stay in Money.cs for FIN2b and FIN2c.</summary>
public static class Bonds
{
    public const string HomeCreditor = "home";
    public const string ActiveStatus = "active";
    public const string RepaidStatus = "repaid";
    public const string DefaultedStatus = "defaulted";
    public const int HomeTermMonths = 120;
    public const double MaxControlShare = 0.5;

    /// <summary>
    /// Turns a nation's existing debt into one active home bond of 120 months at the current
    /// <see cref="Money.InterestRate"/>. The caller supplies the per-game unique id ("d" + running number).
    /// </summary>
    public static Bond FromDebt(State state, JsObject country, string id)
    {
        if (string.IsNullOrEmpty(id) || !id.StartsWith("d", StringComparison.Ordinal))
            throw new ArgumentException("A bond id is \"d\" followed by its running number.", nameof(id));
        var principal = Js.Num(country.Get("debt"));
        if (!(principal > 0)) throw new ArgumentOutOfRangeException(nameof(country), "A bond principal must be greater than 0.");
        var debtor = Js.Str(country.Get("tag"));
        var issued = state.T;
        return new Bond
        {
            Id = id,
            Debtor = debtor,
            Creditor = HomeCreditor,
            Principal = principal,
            RateYear = Money.InterestRate(state, country),
            IssuedMonth = issued,
            TermMonths = HomeTermMonths,
            MaturityMonth = issued + HomeTermMonths,
            Status = ActiveStatus,
            ControlShare = 0.0,
        };
    }
}
