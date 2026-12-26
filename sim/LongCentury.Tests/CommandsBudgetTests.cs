#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>PLAY4a (#2078): the budget order sets tax and spending rates and refuses bad values.</summary>
public sealed class CommandsBudgetTests
{
    private static readonly string[] Fields = { "tax0", "tax1", "tax2", "edu", "adm", "soc", "mil" };

    private static State Campaign() => State.FromCore("""
        {
          "t": 24, "player": "AAA", "prov": {},
          "c": {"AAA": {"alive": true, "tag": "AAA", "n": "Test nation",
            "tax": [0.1, 0.1, 0.1], "sp": {"edu": 0.1, "adm": 0.1, "soc": 0.1, "mil": 0.1}}}
        }
        """);

    private static JsObject Run(State state, string item, object? value)
    {
        var actor = state.Player ?? "AAA";
        var order = Commands.IssueCampaignCommand(state, actor);
        order["kind"] = "budget";
        order["item"] = item;
        order["value"] = value;
        return Commands.ExecCommand(state, actor, order);
    }

    private static double Read(JsObject country, string item) => item.StartsWith("tax")
        ? Js.Num(((List<object?>)country["tax"]!)[item[3] - '0'])
        : Js.Num(((JsObject)country["sp"]!)[item]);

    [Theory]
    [InlineData("tax0", "The poor")]
    [InlineData("tax1", "The middle classes")]
    [InlineData("tax2", "The rich")]
    [InlineData("edu", "Education")]
    [InlineData("adm", "Administration")]
    [InlineData("soc", "Social spending")]
    [InlineData("mil", "Military")]
    public void EachItemSetsOnlyItsOwnField(string item, string label)
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;
        var before = Fields.ToDictionary(f => f, f => Read(country, f));

        var result = Run(state, item, 25.0);

        Assert.Equal(true, result["ok"]);
        Assert.Equal($"{label} set to 25%.", Js.Str(result["txt"]));
        foreach (var field in Fields)
            Assert.Equal(field == item ? 0.25 : before[field], Read(country, field));
        Assert.Equal(1.0, state.G["commandSerial"]);
    }

    [Fact]
    public void PublicWorksGoesFromZeroToThirtyPercent()
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;

        Assert.Equal(true, Run(state, "works", 30.0)["ok"]);
        Assert.Equal(0.3, Js.Num(country.Get("works")));
        Assert.Equal(false, Run(state, "works", 31.0)["ok"]);
        Assert.Equal(0.3, Js.Num(country.Get("works")));
    }

    [Fact]
    public void BadRatesAndItemsAreRefusedWithoutChangingTheState()
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;
        var before = state.CoreText();
        var cases = new (string Item, object? Value)[]
        {
            ("tax0", -1.0), ("tax1", 101.0), ("tax2", 12.5), ("edu", "25"),
            ("adm", null), ("tariff", 2.5), ("nope", 25.0), ("soc", 50),
        };

        foreach (var (item, value) in cases)
        {
            var result = Run(state, item, value);

            Assert.Equal(false, result["ok"]);
            Assert.Equal("Choose a rate from 0 to 100 percent.", Js.Str(result["why"]));
            Assert.Equal(before, state.CoreText());
            Assert.All(Fields, field => Assert.Equal(0.1, Read(country, field)));
        }
        Assert.False(state.G.ContainsKey("commandSerial"));
    }

    [Fact]
    public void ZeroAndOneHundredAreAccepted()
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;

        Assert.Equal(true, Run(state, "tax0", 0.0)["ok"]);
        Assert.Equal(true, Run(state, "mil", 100.0)["ok"]);

        Assert.Equal(0.0, Read(country, "tax0"));
        Assert.Equal(1.0, Read(country, "mil"));
        Assert.Equal(2.0, state.G["commandSerial"]);
    }

    [Fact]
    public void RaisingAllThreeTaxesRaisesTaxIncomeAfterOneMonth()
    {
        var low = State.NewGame(7);
        var high = State.NewGame(7);
        foreach (var state in new[] { low, high })
            foreach (var item in new[] { "tax0", "tax1", "tax2" })
                Assert.Equal(true, Run(state, item, 10.0)["ok"]);
        foreach (var item in new[] { "tax0", "tax1", "tax2" })
            Assert.Equal(true, Run(high, item, 40.0)["ok"]);

        EconCore.Month(low, warm: false);
        EconCore.Month(high, warm: false);

        var lowIncome = Taxes(low);
        var highIncome = Taxes(high);
        Assert.True(highIncome > lowIncome,
            $"tax income at 40% ({highIncome}) was not above 10% ({lowIncome})");
    }

    private static double Taxes(State state)
    {
        var country = Helpers.C(state, state.Player!)!;
        return Js.Num(((JsObject)country["stat"]!)["taxes"]);
    }

    [Fact]
    public void TariffSetsTheRateAndStopsAtSixtyPercent()
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;

        Assert.Equal(true, Run(state, "tariff", 25.0)["ok"]);
        Assert.Equal(0.25, Js.Num(country["tariff"]));
        Assert.Equal(true, Run(state, "tariff", 60.0)["ok"]);
        Assert.Equal(0.6, Js.Num(country["tariff"]));

        var refused = Run(state, "tariff", 61.0);
        Assert.Equal(false, refused["ok"]);
        Assert.Equal(0.6, Js.Num(country["tariff"]));
        Assert.Equal(0.1, Read(country, "tax0"));
    }
}
