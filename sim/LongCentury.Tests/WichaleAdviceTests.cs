#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>#1300 (B265): the Wichale cabinet advice from src/history.js must match for ETH.</summary>
public sealed class WichaleAdviceTests
{
    [Fact]
    public void WeakItalianRelationsLeaveTheTreatyUnsigned()
    {
        var state = Campaign();
        var country = Helpers.C(state, "ETH")!;

        var advice = History.AdviceById["wichale"](state, country);

        Assert.Equal(1, advice.Option);
        Assert.Equal("The cabinet values freedom of action more than closer ties on these terms.", advice.Reason);
    }

    [Fact]
    public void FriendlyItalyAndAReserveTreasurySignTheTreaty()
    {
        var state = Campaign();
        var country = Helpers.C(state, "ETH")!;
        ((JsObject)country["rel"]!)["SAR"] = 12.0;

        var advice = History.AdviceById["wichale"](state, country);

        Assert.Equal(0, advice.Option);
        Assert.Equal("Italy is a valued partner and the treasury has a reserve.", advice.Reason);
    }

    [Fact]
    public void FriendlyItalyWithAShortTreasuryLeavesTheTreatyUnsigned()
    {
        var state = Campaign();
        var country = Helpers.C(state, "ETH")!;
        ((JsObject)country["rel"]!)["SAR"] = 12.0;
        country["tr"] = 999_999.0;

        var advice = History.AdviceById["wichale"](state, country);

        Assert.Equal(1, advice.Option);
    }

    [Fact]
    public void WichaleHandlerUsesTheAdviceForTheDispatch()
    {
        var state = Campaign();
        state.G["log"] = new List<object?>();
        state.G["msgs"] = new List<object?>();

        Events.Handlers["wichale"].Run(state);

        var choices = Assert.IsType<JsObject>(state.G["regionalChoices"]);
        Assert.Equal("unsigned", choices["wichale"]);
        var log = Assert.IsType<List<object?>>(state.G["log"]);
        Assert.Contains(log, entry => Js.Str(((JsObject)entry!).Get("txt")).Contains("Leave the treaty unsigned."));
    }

    private static State Campaign() => State.FromCore("""
        {
          "t": 640, "player": "SWI", "prov": {},
          "c": {
            "ETH": {"tag": "ETH", "n": "Ethiopia", "alive": true, "tr": 5000000.0,
                    "rel": {"SAR": 0.29}, "stat": {"inc": 1000000.0}},
            "SAR": {"tag": "SAR", "n": "Sardinia", "alive": true, "tr": 1000.0, "rel": {}, "formed": "ITA"}
          }
        }
        """);
}
