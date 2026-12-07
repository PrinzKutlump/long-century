#nullable enable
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
        Assert.Equal(
            "{\"t\":50,\"rank\":[\"GBR\",\"FRA\",\"PRU\"],\"gp\":[\"GBR\",\"FRA\",\"RUS\"],\"msgs\":[{\"t\":50,\"cat\":\"diplomacy\",\"txt\":\"Prussia defaults on its debts; Britain, France are furious.\"}]," +
            "\"log\":[{\"t\":50,\"txt\":\"Prussia defaults on its debts; Britain, France are furious.\"}],\"armies\":[{\"o\":\"PRU\",\"u\":[{\"str\":1},{\"str\":0.5}]},{\"o\":\"GBR\",\"u\":[{\"str\":1}]}]," +
            "\"c\":{\"GBR\":{\"tag\":\"GBR\",\"n\":\"Britain\",\"alive\":true,\"rel\":{\"PRU\":-30}},\"FRA\":{\"tag\":\"FRA\",\"n\":\"France\",\"alive\":true,\"rel\":{\"PRU\":-25}}," +
            "\"RUS\":{\"tag\":\"RUS\",\"n\":\"Russia\",\"alive\":false,\"rel\":{}},\"PRU\":{\"tag\":\"PRU\",\"n\":\"Prussia\",\"alive\":true,\"tr\":0,\"pres\":0,\"debt\":0,\"stat\":{\"inc\":100}," +
            "\"rel\":{\"FRA\":-28,\"GBR\":-30},\"insol\":0,\"noBorrow\":170,\"dflt\":{\"t\":50,\"cr\":[\"GBR\",\"FRA\"],\"amt\":9000}}},\"bankr\":1,\"defaults\":[{\"t\":50,\"tag\":\"PRU\",\"amt\":9000}]}",
            Canon.Write(state.G));
    }

    [Fact]
    public void DefaultWithoutDebtIsBankruptcy()
    {
        var state = Make();
        var pru = (JsObject)state.Nations["PRU"]!;
        pru["debt"] = 0.0;
        Money.DefaultDebt(state, pru, false);
        Assert.Equal(
            "{\"t\":50,\"rank\":[\"GBR\",\"FRA\",\"PRU\"],\"gp\":[\"GBR\",\"FRA\",\"RUS\"],\"msgs\":[{\"t\":50,\"cat\":\"diplomacy\",\"txt\":\"Prussia cannot pay its soldiers: they desert.\"}]," +
            "\"log\":[{\"t\":50,\"txt\":\"Prussia cannot pay its soldiers: they desert.\"}],\"armies\":[{\"o\":\"PRU\",\"u\":[{\"str\":0.8},{\"str\":0.4}]},{\"o\":\"GBR\",\"u\":[{\"str\":1}]}]," +
            "\"c\":{\"GBR\":{\"tag\":\"GBR\",\"n\":\"Britain\",\"alive\":true,\"rel\":{}},\"FRA\":{\"tag\":\"FRA\",\"n\":\"France\",\"alive\":true,\"rel\":{\"PRU\":5}}," +
            "\"RUS\":{\"tag\":\"RUS\",\"n\":\"Russia\",\"alive\":false,\"rel\":{}},\"PRU\":{\"tag\":\"PRU\",\"n\":\"Prussia\",\"alive\":true,\"tr\":0,\"pres\":0,\"debt\":0,\"stat\":{\"inc\":100}," +
            "\"rel\":{\"FRA\":2},\"insol\":0,\"noBorrow\":74,\"bankN\":1}}}",
            Canon.Write(state.G));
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
}
