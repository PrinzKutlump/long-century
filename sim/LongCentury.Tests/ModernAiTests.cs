#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>
/// GD17d-2 (#1226, B242): AI reform scoring (modEval, modPlan, modAttackP, modPower) checked against the JS answer key
/// (modern-ai-fixture.json, written by generate-modern-ai-fixture.mjs from the frozen engine). Revolt odds are checked only at zero
/// here: the militant-movement case needs a fuller state and is not in this fixture.
/// </summary>
public sealed class ModernAiTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void PlanMatchesJsAnswerKey()
    {
        var fixtures = (List<object?>)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "modern-ai-fixture.json")))!;
        Assert.Equal(2, fixtures.Count);
        foreach (var entry in fixtures)
        {
            var fixture = (JsObject)entry!;
            var state = State.FromCore(Canon.Write(fixture["before"]));
            var country = Helpers.C(state, "CHI")!;
            var expected = ((List<object?>)fixture["plan"]!).Cast<JsObject>().ToList();
            var got = ModernAi.Plan(state, country);
            Assert.Equal(expected.Count, got.Count);
            for (var i = 0; i < expected.Count; i++)
            {
                var row = expected[i];
                var actual = got[i];
                Assert.Equal((fixture["name"], Js.Str(row.Get("id"))), (fixture["name"], actual.Id));
                Assert.Equal(Js.Num(row.Get("dRes")), actual.DRes);
                Assert.Equal(Js.Num(row.Get("dTax")), actual.DTax);
                Assert.Equal(Js.Num(row.Get("dDef")), actual.DDef);
                Assert.Equal(Js.Num(row.Get("p0")), actual.P0);
                Assert.Equal(Js.Num(row.Get("p1")), actual.P1);
                Assert.Equal(Js.Num(row.Get("score")), actual.Score);
            }
        }
    }

    [Fact]
    public void PowerAttackAndResearchMatchJs()
    {
        var fixtures = (List<object?>)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "modern-ai-fixture.json")))!;
        foreach (var entry in fixtures)
        {
            var fixture = (JsObject)entry!;
            var state = State.FromCore(Canon.Write(fixture["before"]));
            var country = Helpers.C(state, "CHI")!;
            Assert.Equal(Js.Str(fixture["power"]), ModernAi.Power(state, country));
            Assert.Equal(Js.Num(fixture["attack"]), ModernAi.AttackOdds(state, country, Js.Num(country.Get("modern"))));
            Assert.Equal(Js.Num(fixture["rpOf"]), Research.Points(state, country));
            Assert.Equal(0, ModernAi.Revolt24(state, country));
        }
    }
}
