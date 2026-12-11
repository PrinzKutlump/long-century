#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class DiplomacyMonthTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MonthlyDiplomacyMatchesFrozenReference(bool resume)
    {
        var fixture = (JsObject)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "diplomacy-month-fixture.json")))!;
        var state = State.FromCore(Canon.Write(fixture["before"]));
        foreach (var checkpoint in (List<object?>)fixture["months"]!)
        {
            var expected = State.FromCore(Canon.Write(checkpoint));
            state.G["t"] = expected.G["t"];
            Diplomacy.Month(state);
            Assert.Equal(expected.FullText(), state.FullText());
            if (resume) state = State.FromCore(state.CoreText());
        }
    }
}
