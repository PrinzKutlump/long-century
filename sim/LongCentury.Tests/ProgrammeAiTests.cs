#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class ProgrammeAiTests
{
    [Theory]
    [InlineData(36, 568634950, 1)]
    [InlineData(39, 1989431083, 1)]
    public void MonthlyChoiceMatchesSeedSevenAnswerKey(int month, int expectedSeed, int expectedPhase)
    {
        var state = State.FromCore(month == 36 ? Month36 : Month39);
        ProgrammeMonth.Run(state);

        Assert.Equal((double)expectedSeed, state.G["seed"]);
        var country = Assert.IsType<JsObject>(state.Nations["OTT"]);
        var programmes = Assert.IsType<JsObject>(country["prog"]);
        var programme = Assert.IsType<JsObject>(programmes["tanzimat"]);
        var order = Assert.IsType<JsObject>(Assert.Single(Assert.IsType<List<object?>>(programme["hist"])));
        Assert.Equal("slow", order["ch"]);
        Assert.Equal(36.0, order["t"]);
        Assert.Equal((double)expectedPhase, programme["phase"]);
    }

    private const string Month36 = """
        {
          "t": 36,
          "seed": 1347618499,
          "player": "SWI",
          "prov": {},
          "c": {
            "OTT": {
              "tag": "OTT",
              "n": "Ottoman Empire",
              "alive": true,
              "ai": true,
              "tr": 132579.5107311337,
              "rp": 116.7091964174778,
              "we": 0,
              "war": [],
              "prog": {
                "tanzimat": {
                  "phase": 0,
                  "start": 0,
                  "momentum": 50,
                  "support": {
                    "ulema": 60,
                    "ayan": 35,
                    "army": 45,
                    "bureaucrats": 65,
                    "greek": 50,
                    "bulgarian": 40,
                    "southslav": 40,
                    "armenian": 55,
                    "albanian": 35,
                    "arab": 40,
                    "maghrebi": 40
                  },
                  "flags": {
                    "guar": {}
                  },
                  "stall": 0,
                  "done": "",
                  "hist": []
                }
              },
              "gwx": {},
              "stat": {
                "inc": 24412.286979954923,
                "pop": 19723.56976
              }
            }
          },
          "msgs": []
        }
        """;

    private const string Month39 = """
        {
          "t": 39,
          "seed": 1989431083,
          "player": "SWI",
          "prov": {},
          "c": {
            "OTT": {
              "tag": "OTT",
              "n": "Ottoman Empire",
              "alive": true,
              "ai": true,
              "tr": 128581.03461740595,
              "rp": 128.69042665257007,
              "we": 0,
              "war": [],
              "prog": {
                "tanzimat": {
                  "phase": 1,
                  "start": 0,
                  "momentum": 56,
                  "support": {
                    "ulema": 60,
                    "ayan": 30,
                    "army": 45,
                    "bureaucrats": 70,
                    "greek": 54,
                    "bulgarian": 44,
                    "southslav": 44,
                    "armenian": 59,
                    "albanian": 39,
                    "arab": 44,
                    "maghrebi": 44
                  },
                  "flags": {
                    "guar": {}
                  },
                  "stall": 0,
                  "done": "",
                  "hist": [
                    {
                      "t": 36,
                      "ph": "p1",
                      "ch": "slow",
                      "win": 1
                    }
                  ]
                }
              },
              "gwx": {
                "admin": 0.05
              },
              "stat": {
                "inc": 24097.310325770406,
                "pop": 19692.96678
              }
            }
          },
          "msgs": []
        }
        """;
}
