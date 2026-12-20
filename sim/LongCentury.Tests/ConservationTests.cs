#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>H2a (B313): conservation guards against phantom income for GBR and China (Qing).</summary>
public sealed class ConservationTests
{
    private static readonly string[] Sampled = { "GBR", "CHI" };

    [Fact]
    public void GbrAndChinaProduceNoIncomeWithNoProducers()
    {
        var state = State.NewGame(7);
        foreach (var tag in Sampled)
        {
            var country = (JsObject)state.Nations[tag]!;
            Assert.NotEmpty(Helpers.ProvsOf(state, tag));
            Assert.True(Js.Num(((JsObject)country["stat"]!)["inc"]) > 0);
            country["ai"] = false;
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
                province["artW"] = null;
                foreach (var pop in ((List<object?>)province["pops"]!).Cast<JsObject>())
                    if (Js.Str(pop.Get("t")) == "ART") pop["n"] = 0.0;
            }
        }

        EconCore.Month(state, warm: false);

        foreach (var tag in Sampled)
        {
            var country = (JsObject)state.Nations[tag]!;
            var stat = (JsObject)country["stat"]!;
            Assert.Equal(0.0, Js.Num(stat.Get("inc")));
            Assert.Equal(0.0, Js.Num(stat.Get("taxes")));
            Assert.Equal(0.0, Js.Num(stat.Get("gdp")));
            Assert.Equal(0.0, Js.Num(stat.Get("pay")));
            foreach (var province in Helpers.ProvsOf(state, tag))
                Assert.Empty(JsObjectKeys(province.Get("_out") as JsObject));
        }
    }

    [Fact]
    public void LevelZeroFactoriesPayNoPhantomIncomeForGbrAndChina()
    {
        var state = State.NewGame(7);
        var stale = new JsObject
        {
            ["lv"] = 0.0, ["_out"] = 100.0, ["_e"] = 1.0, ["_im"] = 1.2, ["_pr"] = 10.0,
            ["_limitingInput"] = "coal", ["_inputFill"] = 0.4,
        };
        foreach (var tag in Sampled)
        {
            var province = Helpers.ProvsOf(state, tag)[0];
            var factories = (List<object?>)province["factories"]!;
            var factory = factories.OfType<JsObject>().FirstOrDefault();
            if (factory is null)
            {
                var added = new JsObject { ["g"] = "cotton", ["lv"] = 0.0 };
                factories.Add(added);
                factory = added;
            }
            else { factory["lv"] = 0.0; }
            foreach (var (key, value) in stale) factory[key] = value;
        }

        EconCore.Month(state, warm: false);

        foreach (var province in state.PList)
            foreach (var factory in ((List<object?>)province["factories"]!).Cast<JsObject>())
            {
                if (Js.Num(factory.Get("lv")) > 0) continue;
                Assert.Equal(0.0, Js.Num(factory.Get("_out")));
                Assert.Equal(0.0, Js.Num(factory.Get("_e")));
                Assert.Equal(1.0, Js.Num(factory.Get("_im")));
                Assert.Equal(0.0, Js.Num(factory.Get("_pr")));
                Assert.Equal(0.0, Js.Num(factory.Get("_inputFill")));
                var account = (JsObject)factory["employerAccount"]!;
                Assert.Equal(0.0, Js.Num(account.Get("revenue")));
                Assert.Equal(0.0, Js.Num(account.Get("inputs")));
                Assert.Equal(0.0, Js.Num(account.Get("wages")));
                Assert.Equal(0.0, Js.Num(account.Get("profit")));
            }
    }

    private static IEnumerable<string> JsObjectKeys(JsObject? obj) =>
        obj is null ? Enumerable.Empty<string>() : obj.Keys;
}
