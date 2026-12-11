#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class DiplomacyFoundationTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void RankingsAndBilateralRelationsMatchFrozenReference()
    {
        var path = Path.Combine(Here(), "diplomacy-foundation-fixture.json");
        var fixture = (JsObject)Canon.Parse(File.ReadAllText(path))!;
        var state = State.FromCore(Canon.Write(fixture["before"]));
        var country = Helpers.C(state, "AAA")!;
        foreach (var item in (List<object?>)fixture["checkpoints"]!)
        {
            var checkpoint = (JsObject)item!;
            var name = Js.Str(checkpoint.Get("name"));
            JsObject? result = null;
            switch (name)
            {
                case "rankPowers":
                    Steps.Ported[name](state, []);
                    Assert.True(Diplomacy.IsGreatPower(state, "AAA"));
                    Assert.False(Diplomacy.IsGreatPower(state, "CCC"));
                    break;
                case "at-war": result = Diplomacy.ImproveAsk(state, country, "CCC"); break;
                case "preview": result = Diplomacy.ImproveAsk(state, country, "BBB"); break;
                case "alliance-preview":
                case "alliance-refused": result = Diplomacy.AllianceAsk(state, country, "BBB"); break;
                case "improve":
                case "too-expensive": result = Diplomacy.Improve(state, country, "BBB"); break;
                case "ally":
                case "already-allied": result = Diplomacy.Ally(state, country, "BBB"); break;
                case "unally": result = Diplomacy.EndAlliance(state, country, "BBB"); break;
                default: throw new System.InvalidOperationException(name);
            }
            Assert.Equal(Canon.Write(checkpoint["result"]), Canon.Write(result));
            Assert.Equal(State.FromCore(Canon.Write(checkpoint["state"])).FullText(), state.FullText());
        }
    }
}
