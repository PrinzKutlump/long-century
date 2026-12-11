#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class LandBattleTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    // Expected snapshots come from battleTick in the frozen engine. The snapshots
    // include RNG state, casualty pools, battle records, orders, leaders and messages.
    [Theory]
    [InlineData("four-month-battle", false)]
    [InlineData("four-month-battle", true)]
    [InlineData("pursuit-and-blocked-retreat", false)]
    [InlineData("tie-and-retreat", false)]
    [InlineData("only-empty-opponent", false)]
    [InlineData("coalition-and-neutral", false)]
    public void LandBattleMatchesFrozenReference(string scenario, bool resumeEachMonth)
    {
        var path = Path.Combine(Here(), $"land-battle-{scenario}.json");
        var snapshots = (List<object?>)Canon.Parse(File.ReadAllText(path))!;
        var state = State.FromCore(Canon.Write(snapshots[0]));

        for (var month = 1; month < snapshots.Count; month++)
        {
            var expected = State.FromCore(Canon.Write(snapshots[month]));
            if (month > 1)
            {
                if (resumeEachMonth) state = State.FromCore(state.FullText());
                state.G["t"] = Js.Num(state.G["t"]) + 1;
            }

            Steps.Ported["battleTick"](state, new List<object?>());
            Assert.Equal(expected.FullText(), state.FullText());
        }
    }
}
