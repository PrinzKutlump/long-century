#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>OC-T12 (B478): conservation guards from ConservationTests on seeds 1, 2 and 3 for 24 months.</summary>
public sealed class ConservationSeedMatrixTests
{
    private const int Months = 24;
    private static readonly string[] Sampled = { "GBR", "CHI" };

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ConservationHoldsForTwentyFourMonths(int seed)
    {
        var state = State.NewGame(seed, "SWI");
        ZeroProducers(state);
        InjectLevelZeroFactories(state);

        for (var month = 1; month <= Months; month++)
        {
            EconCore.Month(state, warm: false);
            AssertNoIncome(state, seed, month);
            AssertNoPhantomFactoryIncome(state, seed, month);
        }
    }

    private static void ZeroProducers(State state)
    {
        foreach (var tag in Sampled)
        {
            var country = (JsObject)state.Nations[tag]!;
            Assert.NotEmpty(Helpers.ProvsOf(state, tag));
            Assert.True(Js.Num(((JsObject)country["stat"]!)["inc"]) > 0);
            country["ai"] = false;
            country["civ"] = false;
            country["tariff"] = 0.0;
            var sp = (JsObject)country["sp"]!;
            sp["mil"] = 0.0;
            sp["edu"] = 0.0;
            sp["adm"] = 0.0;
            sp["soc"] = 0.0;
            foreach (var province in Helpers.ProvsOf(state, tag))
            {
                province["factories"] = new List<object?>();
                province["farm"] = null;
                province["mine"] = null;
                province["farmCap"] = 0.0;
                province["mineCap"] = 0.0;
                province["artW"] = new JsObject();
                foreach (var pop in ((List<object?>)province["pops"]!).Cast<JsObject>())
                    if (Js.StrictEquals(pop.Get("t"), "ART")) pop["n"] = 0.0;
            }
        }
    }

    private static void InjectLevelZeroFactories(State state)
    {
        var stale = new JsObject
        {
            ["lv"] = 0.0, ["_out"] = 100.0, ["_e"] = 1.0, ["_im"] = 1.2, ["_pr"] = 10.0,
            ["_limitingInput"] = "coal", ["_inputFill"] = 0.4,
        };
        foreach (var tag in Sampled)
        {
            var province = Helpers.ProvsOf(state, tag)[0];
            var factories = (List<object?>)province["factories"]!;
            var factory = new JsObject { ["g"] = "cotton", ["lv"] = 0.0 };
            factories.Add(factory);
            foreach (var (key, value) in stale) factory[key] = value;
        }
    }

    private static void AssertNoIncome(State state, int seed, int month)
    {
        foreach (var tag in Sampled)
        {
            var country = (JsObject)state.Nations[tag]!;
            var stat = (JsObject)country["stat"]!;
            AssertZero(stat, "inc", seed, month, tag);
            AssertZero(stat, "taxes", seed, month, tag);
            AssertZero(stat, "gdp", seed, month, tag);
            AssertZero(stat, "pay", seed, month, tag);
            foreach (var province in Helpers.ProvsOf(state, tag))
            {
                var output = province.Get("_out") as JsObject;
                Assert.True(output is null || output.Count == 0,
                    $"seed {seed} month {month}: {tag} province output is not empty");
            }
        }
    }

    private static void AssertNoPhantomFactoryIncome(State state, int seed, int month)
    {
        foreach (var tag in Sampled)
            foreach (var province in Helpers.ProvsOf(state, tag))
                foreach (var factory in ((List<object?>)province["factories"]!).Cast<JsObject>())
                {
                    if (Js.Num(factory.Get("lv")) > 0) continue;
                    AssertZero(factory, "_out", seed, month, "factory");
                    AssertZero(factory, "_e", seed, month, "factory");
                    AssertZero(factory, "_pr", seed, month, "factory");
                    AssertZero(factory, "_inputFill", seed, month, "factory");
                    Assert.True(Js.Num(factory.Get("_im")) == 1.0,
                        $"seed {seed} month {month}: factory _im is {Js.Num(factory.Get("_im"))}");
                    var account = (JsObject)factory["employerAccount"]!;
                    AssertZero(account, "revenue", seed, month, "account");
                    AssertZero(account, "inputs", seed, month, "account");
                    AssertZero(account, "wages", seed, month, "account");
                    AssertZero(account, "profit", seed, month, "account");
                }
    }

    private static void AssertZero(JsObject obj, string key, int seed, int month, string tag) =>
        Assert.True(Js.Num(obj.Get(key)) == 0.0,
            $"seed {seed} month {month}: {tag} {key} is {Js.Num(obj.Get(key))}");
}
