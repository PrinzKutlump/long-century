#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>
/// DP3b: releaseOptions(them) (src/diplo.js:139). The expected list is the JS engine's output on this exact
/// seed-7 checkpoint: one release for Ireland (two provinces over 40% Irish), with the accepted culture,
/// the living dormant nation (CZE) and the sub-40% province all skipped.
/// </summary>
public sealed class ReleaseOptionsTests
{
    private const string Checkpoint = """
        {"t":0,"seed":7,"player":"AAA","wars":[],"armies":[],"msgs":[],"log":[],
         "c":{"AAA":{"tag":"AAA","n":"AAA","alive":true,"civ":true,"cul":"english","acc":[],"rel":{}},
              "BBB":{"tag":"BBB","n":"BBB","alive":true,"civ":true,"cul":"german","acc":["polish"],"rel":{}},
              "CZE":{"tag":"CZE","n":"CZE","alive":true,"civ":true,"cul":"czech","acc":[],"rel":{}}},
         "prov":{"P1":{"id":"P1","o":"BBB","ctl":"BBB","pop":100,"pops":[{"c":"irish","n":60},{"c":"german","n":40}]},
                 "P2":{"id":"P2","o":"BBB","ctl":"BBB","pop":50,"pops":[{"c":"irish","n":10},{"c":"german","n":40}]},
                 "P3":{"id":"P3","o":"BBB","ctl":"BBB","pop":20,"pops":[{"c":"irish","n":20}]},
                 "P4":{"id":"P4","o":"BBB","ctl":"BBB","pop":20,"pops":[{"c":"polish","n":20}]},
                 "P5":{"id":"P5","o":"BBB","ctl":"BBB","pop":10,"pops":[{"c":"czech","n":10}]}}}
        """;

    private const string Expected =
        """[{"from":"BBB","cul":"irish","name":"Ireland","pop":120,"n":2,"share":0.6}]""";

    [Fact]
    public void ReleaseOptionsMatchTheFrozenSeedSevenReference()
    {
        var state = State.FromCore(Checkpoint);
        var them = state.Nations.Select(pair => (object?)pair.Key).ToList();
        Assert.Equal(Expected, Canon.Write(Diplomacy.ReleaseOptions(state, them).Cast<object?>().ToList()));
    }
}
