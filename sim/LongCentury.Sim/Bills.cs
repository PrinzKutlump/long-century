#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace LongCentury.Sim;

/// <summary>One bill row stored on a country (POL3a, B361).</summary>
public sealed class Bill
{
    public string Id { get; set; } = "";
    public string Law { get; set; } = "";
    public int From { get; set; }
    public int To { get; set; }
    public string Proposer { get; set; } = "";
    public string Backer { get; set; } = "";
    public int ProposedMonth { get; set; }
    public int VoteMonth { get; set; }
    public string Status { get; set; } = "open";

    public JsObject ToJsObject() => new()
    {
        ["id"] = Id, ["law"] = Law, ["from"] = (double)From, ["to"] = (double)To,
        ["proposer"] = Proposer, ["backer"] = Backer, ["proposedMonth"] = (double)ProposedMonth,
        ["voteMonth"] = (double)VoteMonth, ["status"] = Status,
    };

    public static Bill FromJsObject(JsObject o) => new()
    {
        Id = Js.Str(Bills.Read(o, "Id", "id")),
        Law = Js.Str(Bills.Read(o, "Law", "law")),
        From = (int)Js.Num(Bills.Read(o, "From", "from")),
        To = (int)Js.Num(Bills.Read(o, "To", "to")),
        Proposer = Js.Str(Bills.Read(o, "Proposer", "proposer")),
        Backer = Js.Str(Bills.Read(o, "Backer", "backer")),
        ProposedMonth = (int)Js.Num(Bills.Read(o, "ProposedMonth", "proposedMonth")),
        VoteMonth = (int)Js.Num(Bills.Read(o, "VoteMonth", "voteMonth")),
        Status = Js.Str(Bills.Read(o, "Status", "status")),
    };

    public bool IsValid()
    {
        if (string.IsNullOrEmpty(Id) || Id[0] != 'b' || Id.Length < 2 || !Id.Skip(1).All(char.IsDigit)) return false;
        if (!Bills.MaxLevel.TryGetValue(Law, out var max) || From < 0 || To < 0 || From > max || To > max) return false;
        if (Math.Abs(To - From) != 1) return false;
        if (string.IsNullOrEmpty(Proposer) || string.IsNullOrEmpty(Backer)) return false;
        if (ProposedMonth < 0 || VoteMonth != ProposedMonth + 2) return false;
        return Status is "open" or "passed" or "failed" or "vetoed" or "withdrawn";
    }
}

/// <summary>One vote record in billLog, newest last (POL3a).</summary>
public sealed class VoteRecord
{
    public string BillId { get; set; } = "";
    public int Month { get; set; }
    public double ForShare { get; set; }
    public double AgainstShare { get; set; }
    public bool Passed { get; set; }
    public string? VetoedBy { get; set; }
    public double Turnout { get; set; }

    public JsObject ToJsObject() => new()
    {
        ["billId"] = BillId, ["month"] = (double)Month, ["forShare"] = ForShare,
        ["againstShare"] = AgainstShare, ["passed"] = Passed,
        ["vetoedBy"] = VetoedBy, ["turnout"] = Turnout,
    };

    public static VoteRecord FromJsObject(JsObject o) => new()
    {
        BillId = Js.Str(Bills.Read(o, "BillId", "billId")),
        Month = (int)Js.Num(Bills.Read(o, "Month", "month")),
        ForShare = Js.Num(Bills.Read(o, "ForShare", "forShare")),
        AgainstShare = Js.Num(Bills.Read(o, "AgainstShare", "againstShare")),
        Passed = Js.Truthy(Bills.Read(o, "Passed", "passed")),
        VetoedBy = Bills.Read(o, "VetoedBy", "vetoedBy") is string v && v.Length > 0 ? v : null,
        Turnout = Js.Num(Bills.Read(o, "Turnout", "turnout")),
    };

    public bool IsValid()
    {
        if (string.IsNullOrEmpty(BillId) || Month < 0) return false;
        if (!(ForShare >= 0 && ForShare <= 1) || !(AgainstShare >= 0 && AgainstShare <= 1)) return false;
        if (!(Turnout >= 0 && Turnout <= 1)) return false;
        if (Math.Abs(ForShare + AgainstShare - 1) > 0.01 + 1e-9) return false;
        return Passed == (ForShare > 0.5);
    }
}

/// <summary>Read helpers and limits for bills and the vote log (POL3a, B361).</summary>
public static class Bills
{
    public const int MaxOpen = 3;
    public const int MaxLog = 20;

    public static readonly Dictionary<string, int> MaxLevel = new(StringComparer.Ordinal)
    {
        ["franchise"] = 3, ["hours"] = 4, ["child"] = 3, ["relief"] = 3, ["school"] = 4, ["tariff"] = 3,
    };

    internal static object? Read(JsObject o, string pascal, string camel)
    {
        var value = o.Get(pascal);
        return value is JsUndefined ? o.Get(camel) : value;
    }

    /// <summary>POL3b (#1473): majority vote from for and against weights; a tie fails.</summary>
    public static VoteRecord Decide(double forWeight, double againstWeight, string billId, int month)
    {
        var total = forWeight + againstWeight;
        var forShare = total == 0 ? 0 : Helpers.R2(forWeight / total);
        var againstShare = Helpers.R2(1 - forShare);
        return new VoteRecord
        {
            BillId = billId, Month = month, ForShare = forShare, AgainstShare = againstShare,
            Passed = forShare > 0.5, VetoedBy = null, Turnout = 0,
        };
    }

    /// <summary>Open bills on a country, at most MaxOpen (oldest first).</summary>
    public static List<Bill> Open(JsObject country)
    {
        var list = country.Get("bills") as List<object?>;
        if (list == null) return new List<Bill>();
        return list.Select(item => item switch
        {
            Bill b => b,
            JsObject o => Bill.FromJsObject(o),
            _ => null,
        }).Where(b => b != null && b.Status == "open").Take(MaxOpen).Select(b => b!).ToList();
    }

    /// <summary>Vote records on a country, newest last, capped at MaxLog.</summary>
    public static List<VoteRecord> Log(JsObject country)
    {
        var list = country.Get("billLog") as List<object?>;
        if (list == null) return new List<VoteRecord>();
        var records = list.Select(item => item switch
        {
            VoteRecord r => r,
            JsObject o => VoteRecord.FromJsObject(o),
            _ => null,
        }).Where(r => r != null).Select(r => r!).ToList();
        return records.Count <= MaxLog ? records : records.Skip(records.Count - MaxLog).ToList();
    }
}
