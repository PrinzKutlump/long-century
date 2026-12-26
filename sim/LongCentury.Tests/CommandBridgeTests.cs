#nullable enable
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class CommandBridgeTests
{
    private const string Fixture = """
        {
          "t": 24, "player": "AAA", "prov": {},
          "c": {
            "AAA": {"alive": true, "tag": "AAA", "n": "Test nation", "tr": 9.5, "debt": 24.5,
                    "bq": [{"id": 1}, {"id": 2}, {"id": 3}]},
            "BBB": {"alive": true}
          }
        }
        """;

    private static State Campaign() => State.FromCore(Fixture);

    [Fact]
    public void ViewMatchesCampaignViewAndIsDetachedFromTheCampaign()
    {
        var state = Campaign();
        state.G["card"] = new JsObject { ["title"] = "A test card", ["t"] = 24.0 };
        var bridge = new CommandBridge(state);

        var view = bridge.View();
        Assert.NotNull(view);
        // The fixture has no tech block, so the sheet blocks are skipped; units, provinces and world are always present.
        Assert.Equal("month,country,name,treasury,decision,reports,battles,ledger,paper,story,units,provinces,world,peace", string.Join(",", view!.Keys));
        Assert.Equal(24.0, view["month"]);
        Assert.Equal("AAA", view["country"]);
        Assert.Equal("Test nation", view["name"]);
        Assert.Equal(9.5, view["treasury"]);
        var decision = Assert.IsType<JsObject>(view["decision"]);
        Assert.Equal("A test card", decision["title"]);
        Assert.Equal(24.0, decision["month"]);

        view["treasury"] = 0.0;
        decision["title"] = "Changed";
        Assert.Equal(9.5, Helpers.C(state, "AAA")!["tr"]);
        Assert.Equal("A test card", ((JsObject)state.G["card"]!)["title"]);
    }

    [Fact]
    public void ViewIncludesLiveReportsAndDecisionOptions()
    {
        var state = Campaign();
        state.G["msgs"] = new System.Collections.Generic.List<object?>();
        Money.Msg(state, "economy", "Mills are expanding.");
        state.G["rank"] = new System.Collections.Generic.List<object?> { "AAA" };
        state.G["card"] = Canon.Parse("""
            {"title":"A decree","t":24,"txt":"Choose an option",
             "opts":[{"k":"1","label":"Accept","txt":"Accept the decree"}]}
            """);

        var view = new CommandBridge(state).View()!;
        var reports = Assert.IsType<System.Collections.Generic.List<object?>>(view["reports"]);
        var report = Assert.IsType<JsObject>(Assert.Single(reports));
        Assert.Equal("Mills are expanding.", report["text"]);
        Assert.Equal("economy", report["category"]);
        var ledger = Assert.IsType<System.Collections.Generic.List<object?>>(view["ledger"]);
        var rank = Assert.IsType<JsObject>(Assert.Single(ledger));
        Assert.Equal("Test nation", rank["name"]);
        Assert.Equal(1.0, rank["rank"]);

        var decision = Assert.IsType<JsObject>(view["decision"]);
        var options = Assert.IsType<System.Collections.Generic.List<object?>>(decision["opts"]);
        var option = Assert.IsType<JsObject>(Assert.Single(options));
        Assert.Equal("Accept", option["label"]);
        option["label"] = "Changed";
        var refreshed = Assert.IsType<JsObject>(new CommandBridge(state).View()!["decision"]);
        Assert.Equal("Accept", Assert.IsType<JsObject>(
            Assert.Single(Assert.IsType<System.Collections.Generic.List<object?>>(refreshed["opts"])))["label"]);
    }

    [Theory]
    [InlineData("queueMove")]
    [InlineData("queueRemove")]
    [InlineData("repayall")]
    public void BridgeMatchesExecCommandForThreeOrderKinds(string kind)
    {
        var direct = Campaign();
        var bridged = Campaign();
        var bridge = new CommandBridge(bridged);

        var expected = Commands.ExecCommand(direct, "AAA", Configure(Order(direct), kind));
        var actual = bridge.Apply(Configure(bridge.Issue(), kind));

        Assert.Equal(Canon.Write(expected), Canon.Write(actual));
        Assert.Equal(direct.CoreText(), bridged.CoreText());
    }

    [Fact]
    public void RefusalMatchesExecCommandAndLeavesStateAlone()
    {
        var direct = Campaign();
        var bridged = Campaign();
        var bridge = new CommandBridge(bridged);

        var order = Configure(Order(direct), "queueMove");
        order["id"] = 99.0;
        var bridgedOrder = Configure(bridge.Issue(), "queueMove");
        bridgedOrder["id"] = 99.0;

        var expected = Commands.ExecCommand(direct, "AAA", order);
        Assert.Equal(Canon.Write(expected), Canon.Write(bridge.Apply(bridgedOrder)));
        Assert.Equal(direct.CoreText(), bridged.CoreText());
    }

    [Fact]
    public void FromCoreLoadsAFixtureAndViewIsNullWithoutAPlayer()
    {
        Assert.Equal(24.0, CommandBridge.FromCore(Fixture).View()!["month"]);

        var state = Campaign();
        state.G.Remove("player");
        Assert.Null(new CommandBridge(state).View());
    }

    private static JsObject Order(State state) => Commands.IssueCampaignCommand(state, "AAA");

    private static JsObject Configure(JsObject order, string kind)
    {
        order["kind"] = kind;
        if (kind == "queueMove")
        {
            order["id"] = 1.0;
            order["direction"] = 1.0;
        }
        else if (kind == "queueRemove")
        {
            order["id"] = 1.0;
        }
        return order;
    }
}
