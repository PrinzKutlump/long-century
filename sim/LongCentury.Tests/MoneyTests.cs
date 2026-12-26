#nullable enable
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD9b (#775): credit, interest, bankruptcy and default against answers from the JS source (src/econ.js 214-224, 350).</summary>
public sealed class MoneyTests
{
    private const string World =
        "{\"t\":50,\"rank\":[\"GBR\",\"FRA\",\"PRU\"],\"gp\":[\"GBR\",\"FRA\",\"RUS\"],\"msgs\":[],\"log\":[],\"armies\":[{\"o\":\"PRU\",\"u\":[{\"str\":1},{\"str\":0.5}]}," +
        "{\"o\":\"GBR\",\"u\":[{\"str\":1}]}],\"c\":{\"GBR\":{\"tag\":\"GBR\",\"n\":\"Britain\",\"alive\":true,\"rel\":{}},\"FRA\":{\"tag\":\"FRA\",\"n\":\"France\",\"alive\":true," +
        "\"rel\":{\"PRU\":5}},\"RUS\":{\"tag\":\"RUS\",\"n\":\"Russia\",\"alive\":false,\"rel\":{}},\"PRU\":{\"tag\":\"PRU\",\"n\":\"Prussia\",\"alive\":true,\"tr\":-50,\"pres\":3," +
        "\"debt\":9000,\"stat\":{\"inc\":100},\"rel\":{\"FRA\":2}}}}";

    private static State Make() => new((JsObject)Canon.Parse(World)!);

    [Fact]
    public void CreditAndInterest()
    {
        var state = Make();
        var pru = (JsObject)state.Nations["PRU"]!;
        Assert.Equal(6000, Money.CreditLimit(pru));
        Assert.Equal(0.345, Money.InterestRate(state, pru));
        Assert.Equal(500, Money.CreditLimit((JsObject)Canon.Parse("{\"stat\":{}}")!));
        Assert.Equal(0.06, Money.InterestRate(state, (JsObject)Canon.Parse("{\"tag\":\"X\",\"stat\":{\"inc\":0}}")!));
    }

    [Fact]
    public void DefaultWithDebt()
    {
        var state = Make();
        Money.DefaultDebt(state, (JsObject)state.Nations["PRU"]!, true);
        // P3 (#2243): a default now deserts a fifth of each PRU unit and leaves it broke for 12 months (voluntary), so t 50 + 12 = 62.
        Assert.Equal(
            "{\"t\":50,\"rank\":[\"GBR\",\"FRA\",\"PRU\"],\"gp\":[\"GBR\",\"FRA\",\"RUS\"],\"msgs\":[{\"t\":50,\"cat\":\"diplomacy\",\"txt\":\"Prussia defaults on its debts; Britain, France are furious.\"}]," +
            "\"log\":[{\"t\":50,\"txt\":\"Prussia defaults on its debts; Britain, France are furious.\"}],\"armies\":[{\"o\":\"PRU\",\"u\":[{\"str\":0.8},{\"str\":0.4}]},{\"o\":\"GBR\",\"u\":[{\"str\":1}]}]," +
            "\"c\":{\"GBR\":{\"tag\":\"GBR\",\"n\":\"Britain\",\"alive\":true,\"rel\":{\"PRU\":-30}},\"FRA\":{\"tag\":\"FRA\",\"n\":\"France\",\"alive\":true,\"rel\":{\"PRU\":-25}}," +
            "\"RUS\":{\"tag\":\"RUS\",\"n\":\"Russia\",\"alive\":false,\"rel\":{}},\"PRU\":{\"tag\":\"PRU\",\"n\":\"Prussia\",\"alive\":true,\"tr\":0,\"pres\":0,\"debt\":0,\"stat\":{\"inc\":100}," +
            "\"rel\":{\"FRA\":-28,\"GBR\":-30},\"insol\":0,\"brokeUntil\":62,\"noBorrow\":170,\"dflt\":{\"t\":50,\"cr\":[\"GBR\",\"FRA\"],\"amt\":9000}}},\"bankr\":1,\"defaults\":[{\"t\":50,\"tag\":\"PRU\",\"amt\":9000}]}",
            Canon.Write(state.G));
    }

    [Fact]
    public void DefaultWithoutDebtIsBankruptcy()
    {
        var state = Make();
        var pru = (JsObject)state.Nations["PRU"]!;
        pru["debt"] = 0.0;
        Money.DefaultDebt(state, pru, false);
        // P3 (#2243): bankruptcy also leaves PRU broke for 24 months: t 50 + 24 = 74.
        Assert.Equal(
            "{\"t\":50,\"rank\":[\"GBR\",\"FRA\",\"PRU\"],\"gp\":[\"GBR\",\"FRA\",\"RUS\"],\"msgs\":[{\"t\":50,\"cat\":\"diplomacy\",\"txt\":\"Prussia cannot pay its soldiers: they desert.\"}]," +
            "\"log\":[{\"t\":50,\"txt\":\"Prussia cannot pay its soldiers: they desert.\"}],\"armies\":[{\"o\":\"PRU\",\"u\":[{\"str\":0.8},{\"str\":0.4}]},{\"o\":\"GBR\",\"u\":[{\"str\":1}]}]," +
            "\"c\":{\"GBR\":{\"tag\":\"GBR\",\"n\":\"Britain\",\"alive\":true,\"rel\":{}},\"FRA\":{\"tag\":\"FRA\",\"n\":\"France\",\"alive\":true,\"rel\":{\"PRU\":5}}," +
            "\"RUS\":{\"tag\":\"RUS\",\"n\":\"Russia\",\"alive\":false,\"rel\":{}},\"PRU\":{\"tag\":\"PRU\",\"n\":\"Prussia\",\"alive\":true,\"tr\":0,\"pres\":0,\"debt\":0,\"stat\":{\"inc\":100}," +
            "\"rel\":{\"FRA\":2},\"insol\":0,\"noBorrow\":74,\"brokeUntil\":74,\"bankN\":1}}}",
            Canon.Write(state.G));
    }

    [Fact]
    public void DebtInterestIsCappedAndSkipsBondedDebt()
    {
        var state = Make();
        var pru = (JsObject)state.Nations["PRU"]!;
        Assert.Equal(9000 * .2 / 12, Money.DebtInterest(state, pru), 10); // the .345 rate is capped at .2
        Money.SeedHomeBonds(state);
        Assert.Equal(0.0, Money.DebtInterest(state, pru), 10);
        Assert.Equal(9000 * .2 / 12, MoneyRules.Interest(state, pru), 10); // the bond stores .345; charged at the .2 cap
        pru["debt"] = 3000.0; // repaid debt retires the bond with it
        Assert.Equal(3000 * .2 / 12, MoneyRules.Interest(state, pru), 10); // same cap on the reduced bond
        Money.DefaultDebt(state, pru, false);
        Assert.Equal(0.0, MoneyRules.Interest(state, pru), 10);
    }

    [Fact]
    public void BondInterestIsCappedAtTwentyPercent()
    {
        var c = (JsObject)Canon.Parse("{\"bonds\":[{\"status\":\"active\",\"principal\":1200,\"rateYear\":0.5}," +
            "{\"status\":\"active\",\"principal\":1200,\"rateYear\":0.06}]}")!;
        Assert.Equal(20.0 + 6.0, Money.BondInterest(c), 10);
    }

    [Fact]
    public void BrokeStateHalvesSpendingAndDesertionStopsAtTheFloor()
    {
        var state = Make();
        var pru = (JsObject)state.Nations["PRU"]!;
        pru["sp"] = new JsObject { ["mil"] = .8 };
        for (var i = 0; i < 9; i++) Money.Bankrupt(state, pru);
        var army = (JsObject)((System.Collections.Generic.List<object?>)state.G["armies"]!)[0]!;
        foreach (var unit in (System.Collections.Generic.List<object?>)army["u"]!)
            Assert.Equal(.3, Js.Num(((JsObject)unit!).Get("str")), 10);
        Assert.Equal(.4, Js.Num(MoneyRules.Spending(state, pru).Get("mil")), 10);
        Assert.Equal(.8, Js.Num(((JsObject)pru["sp"]!).Get("mil")), 10);
    }

    [Fact]
    public void TaxAngerAndPublicWorksShare()
    {
        var c = (JsObject)Canon.Parse("{\"tax\":[0.55,0.3,0.85],\"tr\":500,\"ai\":true}")!;
        Assert.Equal(1.2, MoneyRules.TaxAnger(c, "FAR", 0), 10);
        Assert.Equal(0.0, MoneyRules.TaxAnger(c, "CLK", 1), 10);
        Assert.Equal(.3, MoneyRules.TaxAnger(c, "CAP", 2), 10);
        Assert.Equal(0.0, MoneyRules.TaxAnger(c, "SLA", 0), 10);
        Assert.Equal(15.0, MoneyRules.Works(Make(), c, 100), 10);
        // P3: the player now defaults to the same 15% share (was 0 until the P4 slider existed).
        c["ai"] = false;
        Assert.Equal(15.0, MoneyRules.Works(Make(), c, 100), 10);
        c["works"] = 0.0;
        Assert.Equal(0.0, MoneyRules.Works(Make(), c, 100), 10);
        c["works"] = .3;
        Assert.Equal(30.0, MoneyRules.Works(Make(), c, 100), 10);
    }

    [Fact]
    public void JsValueRules()
    {
        Assert.True(double.IsNaN(Js.Num(new JsObject().Get("x"))));
        Assert.Equal(0, Js.Num(null));
        Assert.Equal(0, Js.Or0(double.NaN));
        Assert.False(Js.Truthy(0.0));
        Assert.False(Js.StrictEquals(double.NaN, double.NaN));
        Assert.Equal("1e-7", Js.Str(1e-7));
    }

    /// <summary>What the state ordered for a rail project and what was paid off it, in one month with insol set.</summary>
    private static (double Ordered, double Paid, bool Broke) RailMonth(double insol)
    {
        State Game(bool rail, out JsObject country, out JsObject? project)
        {
            var game = State.NewGame(7);
            country = (JsObject)game.Nations["FRA"]!;
            var province = Helpers.ProvsOf(game, "FRA")[0];
            province["build"] = new System.Collections.Generic.List<object?>();
            project = null;
            if (rail)
            {
                Projects.StartRail(game, province);
                project = (JsObject)((System.Collections.Generic.List<object?>)province["build"]!)[0]!;
            }
            country["insol"] = insol;
            country["tr"] = insol > 0 ? -1.0 : 1e7;
            return game;
        }
        static double Left(JsObject b) => Js.Num(((JsObject)b["left"]!).Get("timber")) +
            Js.Num(((JsObject)b["left"]!).Get("cement")) + Js.Num(((JsObject)b["left"]!).Get("steel"));
        static double Gov(EconCore.Result r) => new[] { "timber", "cement", "steel" }
            .Sum(g => Js.Or0(((JsObject)r.Gov["FRA"]!).Get(g)));
        var with = Game(true, out var c, out var rail);
        var before = Left(rail!);
        var ordered = Gov(EconCore.Month(with, false)) - Gov(EconCore.Month(Game(false, out _, out _), false));
        return (ordered, before - Left(rail!), MoneyRules.Broke(with, c));
    }

    [Fact]
    public void DefaultMonthOrdersOnlyWhatItPaysFor()
    {
        var normal = RailMonth(0);
        Assert.False(normal.Broke);
        Assert.True(normal.Ordered > 0 && normal.Paid > 0);
        var defaulted = RailMonth(MoneyRules.InsolventMonths);
        Assert.True(defaulted.Broke);
        Assert.Equal(0.0, defaulted.Ordered, 6);
        Assert.Equal(0.0, defaulted.Paid, 6);
    }
}
