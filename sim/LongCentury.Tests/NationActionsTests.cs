#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD33: the C# evaluator against the answers the JS function itself wrote into the fixture.</summary>
public sealed class NationActionsTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [Fact]
    public void EvaluatorMatchesTheFrozenJsAnswers()
    {
        var cases = (List<object?>)Canon.Parse(
            File.ReadAllText(Path.Combine(Here(), "Fixtures", "nation_actions.json")))!;
        var ran = 0;
        foreach (var value in cases)
        {
            var item = (JsObject)value!;
            var name = Js.Str(item.Get("name"));
            var horizon = Js.Str(item.Get("horizon"));
            var weights = (JsObject)item.Get("weights")!;
            var rivals = item.Get("rivalWeights") as JsObject;
            var actions = (List<object?>)item.Get("actions")!;
            if (item.Get("error") is JsObject error)
            {
                var thrown = Assert.Throws<ArgumentException>(() => NationActions.Evaluate(actions, horizon, weights, rivals));
                Assert.Equal(Js.Str(error.Get("message")), thrown.Message);
            }
            else
            {
                var result = NationActions.Evaluate(actions, horizon, weights, rivals);
                var expected = item.Get("result");
                Assert.True(Canon.Write(result) == Canon.Write(expected), $"{name}: {Canon.Write(result)} != {Canon.Write(expected)}");
            }
            ran++;
        }
        Assert.True(ran >= 8, $"only {ran} cases ran");
    }
}
