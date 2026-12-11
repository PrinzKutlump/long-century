#nullable enable
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class ClaimsCrisesTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
    private static JsObject Fixture(string name) =>
        (JsObject)Canon.Parse(File.ReadAllText(Path.Combine(Here(), $"diplomacy-{name}-fixture.json")))!;
    private static State Read(JsObject fixture, string key) => State.FromCore(Canon.Write(fixture[key]));

    [Fact]
    public void ClaimsAndColonyMatchFrozenReference()
    {
        var fixture = Fixture("claims");
        var state = Read(fixture, "before");
        var country = Helpers.C(state, "GBR")!;
        Assert.Equal(Canon.Write(fixture["initialClaims"]), Canon.Write(Diplomacy.Claims(state, country).ConvertAll(x => (object?)x)));
        Assert.Equal(Canon.Write(fixture["request"]), Canon.Write(Diplomacy.Fabricate(state, country, "FOE", "SCO")));
        Assert.Equal(Read(fixture, "afterClaim").FullText(), state.FullText());
        Assert.Equal(Canon.Write(fixture["order"]), Canon.Write(Diplomacy.Colonize(state, country, Helpers.P(state, "MID")!)));
        Assert.Equal(Read(fixture, "afterOrder").FullText(), state.FullText());
        for (var i = 0; i < 18; i++) Diplomacy.ColonizeMonth(state);
        Assert.Equal(Read(fixture, "afterColony").FullText(), state.FullText());
    }

    [Fact]
    public void CongressInterceptionAndResolutionsMatchFrozenReference()
    {
        var fixture = Fixture("congress");
        var state = Read(fixture, "before");
        Assert.Null(Diplomacy.DeclareWar(state, "AAA", "BBB", new JsObject { ["k"] = "humble" }));
        Assert.Equal(Read(fixture, "afterOpen").FullText(), state.FullText());

        var context = (JsObject)((JsObject)state.G["card"]!)["ctx"]!;
        Diplomacy.ResolveCongress(state, context, "down", 2);
        Assert.Equal(Read(fixture, "afterDown").FullText(), state.FullText());

        state = Read(fixture, "afterOpen");
        context = (JsObject)((JsObject)state.G["card"]!)["ctx"]!;
        state.G["card"] = null;
        Diplomacy.ResolveCongress(state, context, "fight", 1);
        Assert.Equal(Read(fixture, "afterFight").FullText(), state.FullText());
    }
}
