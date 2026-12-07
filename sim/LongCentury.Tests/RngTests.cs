using System;
using System.Globalization;
using System.IO;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class RngTests
{
    [Fact]
    public void SeedSevenMatchesFirstThousandReferenceDraws()
    {
        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "seed7.txt"))
            .Split([' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(1000, expected.Length);
        var rng = new Rng(7);
        for (var draw = 0; draw < expected.Length; draw++)
        {
            var state = uint.Parse(expected[draw], CultureInfo.InvariantCulture);
            Assert.Equal(state / 4294967296.0, rng.NextDouble());
        }
    }
}
