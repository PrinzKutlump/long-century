#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class BillsTests
{
    private static Bill SampleBill(int number, string status = "open")
    {
        var bill = new Bill
        {
            Id = "b" + number, Law = "school", From = 0, To = 1, Proposer = "country",
            Backer = "liberal", ProposedMonth = 10, VoteMonth = 12, Status = status,
        };
        return bill;
    }

    private static VoteRecord SampleVote(string billId, double forShare = 0.6) => new()
    {
        BillId = billId, Month = 12, ForShare = forShare, AgainstShare = Helpers.R2(1 - forShare),
        Passed = forShare > 0.5, VetoedBy = null, Turnout = 0.5,
    };

    [Fact]
    public void BillAndVoteRecordRoundTripThroughCountry()
    {
        var bill = SampleBill(1);
        Assert.True(bill.IsValid());
        var parsed = Bill.FromJsObject(bill.ToJsObject());
        Assert.Equal(bill.Id, parsed.Id);
        Assert.Equal(bill.Law, parsed.Law);
        Assert.Equal(bill.From, parsed.From);
        Assert.Equal(bill.To, parsed.To);
        Assert.Equal(bill.ProposedMonth, parsed.ProposedMonth);
        Assert.Equal(bill.VoteMonth, parsed.VoteMonth);

        var vote = SampleVote(bill.Id);
        Assert.True(vote.IsValid());
        var parsedVote = VoteRecord.FromJsObject(vote.ToJsObject());
        Assert.Equal(vote.BillId, parsedVote.BillId);
        Assert.Equal(vote.ForShare, parsedVote.ForShare);
        Assert.Equal(vote.AgainstShare, parsedVote.AgainstShare);
        Assert.True(parsedVote.Passed);
        Assert.Null(parsedVote.VetoedBy);
        var country = new JsObject
        {
            ["bills"] = new List<object?> { bill.ToJsObject() },
            ["billLog"] = new List<object?> { vote.ToJsObject() },
        };
        Assert.Single(Bills.Open(country));
        Assert.Single(Bills.Log(country));
    }

    [Fact]
    public void BillOneStepRangesAndVoteRangesAreChecked()
    {
        Assert.False(new Bill { Id = "b1", Law = "school", From = 0, To = 2, Proposer = "country",
            Backer = "liberal", ProposedMonth = 10, VoteMonth = 12 }.IsValid());
        Assert.False(new Bill { Id = "b1", Law = "school", From = 4, To = 5, Proposer = "country",
            Backer = "liberal", ProposedMonth = 10, VoteMonth = 12 }.IsValid());
        Assert.False(new Bill { Id = "b1", Law = "unknown", From = 0, To = 1, Proposer = "country",
            Backer = "liberal", ProposedMonth = 10, VoteMonth = 12 }.IsValid());
        Assert.False(new Bill { Id = "b1", Law = "school", From = 0, To = 1, Proposer = "country",
            Backer = "liberal", ProposedMonth = 10, VoteMonth = 13 }.IsValid());
        Assert.True(new VoteRecord { BillId = "b1", Month = 12, ForShare = 0.5, AgainstShare = 0.5,
            Passed = false, Turnout = 0.2 }.IsValid());
        Assert.False(new VoteRecord { BillId = "b1", Month = 12, ForShare = 0.5, AgainstShare = 0.5,
            Passed = true, Turnout = 0.2 }.IsValid());
        Assert.False(new VoteRecord { BillId = "b1", Month = 12, ForShare = 0.7, AgainstShare = 0.4,
            Passed = true, Turnout = 0.2 }.IsValid());
        Assert.False(new VoteRecord { BillId = "b1", Month = 12, ForShare = 0.7, AgainstShare = 0.3,
            Passed = true, Turnout = 1.1 }.IsValid());
    }

    [Fact]
    public void OpenCapsAtThreeAndLogCapsAtTwenty()
    {
        var country = new JsObject
        {
            ["bills"] = Enumerable.Range(1, 4).Select(i => (object?)SampleBill(i).ToJsObject()).ToList(),
            ["billLog"] = Enumerable.Range(0, 25).Select(i => (object?)SampleVote("b" + i).ToJsObject()).ToList(),
        };
        Assert.Equal(Bills.MaxOpen, Bills.Open(country).Count);
        var log = Bills.Log(country);
        Assert.Equal(Bills.MaxLog, log.Count);
        Assert.Equal("b5", log[0].BillId);
        Assert.Equal("b24", log[^1].BillId);
    }

    [Fact]
    public void DecidePassesOnlyWithMoreThanHalfFor()
    {
        var passed = Bills.Decide(6, 4, "b1", 12);
        Assert.Equal("b1", passed.BillId);
        Assert.Equal(12, passed.Month);
        Assert.Equal(0.6, passed.ForShare);
        Assert.Equal(0.4, passed.AgainstShare);
        Assert.True(passed.Passed);
        Assert.Null(passed.VetoedBy);
        Assert.True(passed.IsValid());

        var tie = Bills.Decide(5, 5, "b1", 12);
        Assert.False(tie.Passed);
        Assert.Equal(0.5, tie.ForShare);
        Assert.Equal(0.5, tie.AgainstShare);

        var empty = Bills.Decide(0, 0, "b1", 12);
        Assert.False(empty.Passed);
        Assert.Equal(0.0, empty.ForShare);
        Assert.Equal(1.0, empty.AgainstShare);
    }

    [Fact]
    public void BillsSourceHasNoNationTagLiteral()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "sim", "LongCentury.Sim", "Bills.cs")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        var source = File.ReadAllText(Path.Combine(dir!.FullName, "sim", "LongCentury.Sim", "Bills.cs"));
        Assert.DoesNotMatch(new Regex("\"[A-Z]{3}\""), source);
    }
}
