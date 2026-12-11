#nullable enable
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class WarDeclarationTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void CoalitionAndDeclarationMatchFrozenReference()
    {
        var fixture = (JsObject)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "war-declaration-fixture.json")))!;
        var state = State.FromCore(Canon.Write(fixture["before"]));
        void Check(string field) => Assert.Equal(State.FromCore(Canon.Write(fixture[field])).FullText(), state.FullText());

        Diplomacy.CoalitionMonth(state);
        Check("afterCoalition");
        Assert.Null(Diplomacy.DeclareWar(state, "AAA", "BBB", new JsObject { ["k"] = "conquer" }));
        Check("afterInvalid");
        var war = Diplomacy.DeclareWar(state, "AAA", "BBB", new JsObject { ["k"] = "humble", ["cong"] = 1.0 });
        Assert.NotNull(war);
        Check("afterDeclaration");

        foreach (var tag in new[] { "BBB", "CCC", "EEE" }) Helpers.C(state, tag)!["alive"] = 0.0;
        Diplomacy.PurgeWars(state);
        Check("afterPurge");
    }
}
