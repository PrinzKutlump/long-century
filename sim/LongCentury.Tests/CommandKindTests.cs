#nullable enable
using System.Collections.Generic;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>GD17f (B253): the recruit, theatre, works and agenda order kinds in ExecCommand.</summary>
public sealed class CommandKindTests
{
    private static State Campaign() => State.FromCore("""
        {
          "t": 0, "player": "AAA",
          "prov": {"CAP": {"id": "CAP", "n": "Capital", "o": "AAA", "ctl": "AAA", "sea": true, "rail": 0, "build": [], "pops": []}},
          "c": {"AAA": {"alive": true, "tag": "AAA", "n": "Test nation", "civ": true, "tr": 1000.0,
                        "tech": {}, "rel": {}, "stat": {"N": {"SOL": 1000.0}}}}
        }
        """);

    [Fact]
    public void RecruitOrderQueuesTheUnitWithTheJsCheck()
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;
        var order = Order(state, "recruit");
        order["unit"] = "inf";
        order["province"] = "CAP";

        var result = Commands.ExecCommand(state, "AAA", order);

        Assert.True(Js.Truthy(result["ok"]), Js.Str(result["why"]));
        Assert.Equal("Infantry ordered at Capital.", Js.Str(result["txt"]));
        var queued = Assert.IsType<JsObject>(Assert.Single((List<object?>)country["recq"]!));
        Assert.Equal("inf", queued["k"]);
        Assert.Equal("CAP", queued["pid"]);
        Assert.Equal(1.0, state.G["commandSerial"]);

        var loose = Order(state, "recruit");
        loose["unit"] = "inf";
        loose["province"] = "NOPE";
        Assert.Equal("Requires a province under our control.", Commands.ExecCommand(state, "AAA", loose)["txt"]);
        Assert.Equal(1.0, state.G["commandSerial"]);
    }

    [Fact]
    public void TheatreOrderSetsStanceObjectiveIntensityAndPriority()
    {
        var state = Campaign();
        var order = Order(state, "theatre");
        order["region"] = "brit";
        order["stance"] = "attack";
        order["objective"] = "LON";
        order["intensity"] = 2.0;
        order["priority"] = 2.0;

        Assert.True(Js.Truthy(Commands.ExecCommand(state, "AAA", order)["ok"]));
        var brit = Assert.IsType<JsObject>(Assert.IsType<JsObject>(
            Assert.IsType<JsObject>(state.G["th"])["AAA"])["brit"]);
        Assert.Equal("attack", brit["st"]);
        Assert.Equal("LON", brit["ob"]);
        Assert.Equal(2.0, brit["it"]);
        Assert.Equal(2.0, brit["pr"]);
        Assert.Equal(1.0, brit["set"]);

        var fall = Order(state, "theatre");
        fall["region"] = "brit";
        fall["stance"] = "fall";
        Assert.True(Js.Truthy(Commands.ExecCommand(state, "AAA", fall)["ok"]));
        Assert.Equal("", brit["ob"]);
        Assert.Equal("fall", brit["st"]);

        var nowhere = Order(state, "theatre");
        nowhere["region"] = "nowhere";
        Assert.Equal("Unknown theatre region.", Commands.ExecCommand(state, "AAA", nowhere)["why"]);
        var wrong = Order(state, "theatre");
        wrong["region"] = "brit";
        wrong["stance"] = "charge";
        Assert.Equal("Unknown stance.", Commands.ExecCommand(state, "AAA", wrong)["why"]);
        Assert.Equal("fall", brit["st"]);
    }

    [Fact]
    public void WorksOrderStartsAGreatWorkThroughStartGw()
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;
        var order = Order(state, "works");
        order["id"] = "univ";

        var result = Commands.ExecCommand(state, "AAA", order);

        Assert.True(Js.Truthy(result["ok"]), Js.Str(result["txt"]));
        var work = Assert.IsType<JsObject>(Assert.IsType<JsObject>(country["gw"])["univ"]);
        Assert.Equal(30.0, work["left"]);
        Assert.Equal(1.0, state.G["commandSerial"]);

        var early = Order(state, "works");
        early["id"] = "exhib";
        Assert.Equal("Not before 1850.", Commands.ExecCommand(state, "AAA", early)["txt"]);
        var unknown = Order(state, "works");
        unknown["id"] = "none";
        Assert.Equal("Unknown great work.", Commands.ExecCommand(state, "AAA", unknown)["why"]);
    }

    [Fact]
    public void AgendaOrderStartsTheNextAgenda()
    {
        var state = Campaign();
        var order = Order(state, "agenda");

        var result = Commands.ExecCommand(state, "AAA", order);

        Assert.True(Js.Truthy(result["ok"]));
        var agenda = Assert.IsType<JsObject>(state.G["agenda"]);
        Assert.Equal("AAA", agenda["tag"]);
        Assert.Equal(1.0, agenda["ordinal"]);
        Assert.Equal(12.0, agenda["end"]);
        Assert.Equal(3, ((List<object?>)agenda["goals"]!).Count);

        var next = Order(state, "agenda");
        next["priority"] = "reserve";
        Assert.True(Js.Truthy(Commands.ExecCommand(state, "AAA", next)["ok"]));
        Assert.Equal(2.0, Assert.IsType<JsObject>(state.G["agenda"])["ordinal"]);
        Assert.Equal(2.0, state.G["commandSerial"]);
    }

#if DEBUG
    [Fact]
    public void TestBuildCheatAddsExactlyOneHundredMillionPerPress()
    {
        var state = Campaign();
        var bridge = new CommandBridge(state);
        for (var press = 1; press <= 3; press++)
        {
            var order = bridge.Issue();
            order["kind"] = "cheat";
            order["amount"] = 100_000_000.0;
            order["testBuild"] = true;
            var result = bridge.Apply(order);
            Assert.Equal(true, result["ok"]);
            Assert.Equal((double)press, result["cheat"]);
        }
        Assert.Equal(300_001_000.0, Helpers.C(state, "AAA")!["tr"]);
        Assert.Equal(3.0, state.G["commandSerial"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CheatRefusalPreservesStateAndSerial(bool scenarioActor)
    {
        var state = Campaign();
        var actor = scenarioActor ? "BBB" : "AAA";
        if (scenarioActor)
            state.Nations[actor] = new JsObject { ["tag"] = actor, ["alive"] = true, ["tr"] = 1000.0 };
        var order = Commands.IssueCampaignCommand(state, actor);
        order["kind"] = "cheat";
        order["testBuild"] = scenarioActor;
        var before = state.FullText();
        Assert.Equal(false, Commands.ExecCommand(state, actor, order)["ok"]);
        Assert.Equal(before, state.FullText());
    }

    [Fact]
    public void CheatTestsStayCompiledInDebugBuilds()
    {
        Assert.NotNull(typeof(CommandKindTests).GetMethod(nameof(TestBuildCheatAddsExactlyOneHundredMillionPerPress)));
        Assert.NotNull(typeof(CommandKindTests).GetMethod(nameof(CheatRefusalPreservesStateAndSerial)));
    }
#endif

#if !DEBUG
    [Fact]
    public void ReleaseBuildRefusesCheat()
    {
        var state = Campaign();
        var before = state.FullText();
        var order = Order(state, "cheat");
        order["testBuild"] = true;
        var result = Commands.ExecCommand(state, "AAA", order);
        Assert.Equal(false, result["ok"]);
        Assert.Equal(1000.0, Helpers.C(state, "AAA")!["tr"]);
        Assert.Equal(before, state.FullText());
    }
#endif

    private static JsObject Order(State state, string kind)
    {
        var command = Commands.IssueCampaignCommand(state, "AAA");
        command["kind"] = kind;
        return command;
    }
}
