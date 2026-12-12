#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class CommandTests
{
    private static State Campaign() => State.FromCore("""
        {
          "t": 24, "player": "AAA", "prov": {},
          "c": {
            "AAA": {"alive": true, "bq": [{"id": 1}, {"id": 2}, {"id": 3}]},
            "BBB": {"alive": true, "debt": 24.5, "tr": 9.5},
            "CCC": {"alive": false}
          }
        }
        """);

    [Fact]
    public void ResearchQueueEditsThenStartsStudy()
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;
        country["tech"] = new JsObject();
        JsObject Study(string kind, string id, string op)
        {
            var order = Order(state, "AAA", kind);
            order["tech"] = id;
            order["op"] = op;
            return order;
        }

        Assert.Equal(true, Commands.ExecCommand(state, "AAA", Study("researchQueue", "mil_drill", "add"))["ok"]);
        Assert.Equal(true, Commands.ExecCommand(state, "AAA", Study("researchQueue", "mercantile", "add"))["ok"]);
        var move = Study("researchQueue", "mercantile", "move");
        move["direction"] = -1.0;
        Assert.Equal(true, Commands.ExecCommand(state, "AAA", move)["ok"]);
        Assert.Equal(true, Commands.ExecCommand(state, "AAA", Study("researchQueue", "mil_drill", "remove"))["ok"]);
        Assert.Equal(true, Commands.ExecCommand(state, "AAA", Study("research", "mercantile", ""))["ok"]);
        Assert.Equal("mercantile", country["res"]);
        Assert.Empty((List<object?>)country["resQ"]!);
        Assert.Equal(5.0, state.G["commandSerial"]);
    }

    [Fact]
    public void SubjectOrderOnlyConsumesSerialForKnownTerms()
    {
        var state = Campaign();
        foreach (var tag in new[] { "AAA", "BBB" }) Helpers.C(state, tag)!["tag"] = tag;
        var order = Order(state, "AAA", "subject");
        order["target"] = "BBB";
        order["term"] = "unknown";
        Assert.Equal("Unknown treaty terms.", Commands.ExecCommand(state, "AAA", order)["why"]);
        Assert.False(state.G.ContainsKey("commandSerial"));
        order["term"] = "compact";
        Assert.Equal("There is no active subject relationship.", Commands.ExecCommand(state, "AAA", order)["txt"]);
        Assert.Equal(1.0, state.G["commandSerial"]);
    }

    [Fact]
    public void RailOrderChecksFundsAndRecordsManualSerial()
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;
        country["tag"] = "AAA";
        country["civ"] = true;
        country["tr"] = 0.0;
        country["bp"] = new JsObject { ["timber"] = 1.0, ["cement"] = 1.0, ["steel"] = 1.0 };
        var projects = new List<object?>();
        var province = new JsObject { ["id"] = "TEST", ["o"] = "AAA", ["ctl"] = "AAA", ["rail"] = 0.0, ["build"] = projects };
        ((JsObject)state.G["prov"]!)["TEST"] = province;
        var order = Order(state, "AAA", "rail");
        order["province"] = "TEST";

        Assert.Equal("The treasury cannot pay the first month's materials (£295).", Commands.ExecCommand(state, "AAA", order)["why"]);
        Assert.Empty(projects);
        Assert.False(state.G.ContainsKey("commandSerial"));
        country["tr"] = 295.0;
        Assert.Equal(true, Commands.ExecCommand(state, "AAA", order)["ok"]);
        Assert.Equal(1.0, Assert.IsType<JsObject>(Assert.Single(projects))["orderId"]);
    }

    [Theory]
    [InlineData("factory", "good", "Unknown factory type.")]
    [InlineData("building", "building", "Unknown building.")]
    public void ConstructionRejectsUnknownType(string kind, string field, string refusal)
    {
        var state = Campaign();
        Helpers.C(state, "AAA")!["tag"] = "AAA";
        ((JsObject)state.G["prov"]!)["TEST"] = new JsObject { ["o"] = "AAA", ["ctl"] = "AAA" };
        var order = Order(state, "AAA", kind);
        order["province"] = "TEST";
        order[field] = "unknown";
        Assert.Equal(refusal, Commands.ExecCommand(state, "AAA", order)["why"]);
        Assert.False(state.G.ContainsKey("commandSerial"));
    }

    [Fact]
    public void QueueOrderAddsProjectWithoutChargingConstructionMaterialsYet()
    {
        var state = Campaign();
        var country = Helpers.C(state, "AAA")!;
        country["tag"] = "AAA";
        country["tr"] = 0.0;
        country.Remove("bq");
        ((JsObject)state.G["prov"]!)["TEST"] = new JsObject
        {
            ["id"] = "TEST", ["n"] = "Test province", ["o"] = "AAA", ["ctl"] = "AAA", ["fort"] = 0.0, ["build"] = new List<object?>(),
        };
        var order = Order(state, "AAA", "queue");
        order["province"] = "TEST";
        order["building"] = "fort";
        Assert.Equal(true, Commands.ExecCommand(state, "AAA", order)["ok"]);
        var queued = Assert.IsType<JsObject>(Assert.Single((List<object?>)country["bq"]!));
        Assert.Equal(1.0, queued["orderId"]);
        Assert.Equal(0.0, country["tr"]);
    }

    [Fact]
    public void ModernisationOrdersSpendPointsAndRespectTheGap()
    {
        var state = Campaign();
        state.G["msgs"] = new List<object?>();
        var country = Helpers.C(state, "AAA")!;
        country["tag"] = "AAA";
        country["n"] = "Test nation";
        country["rp"] = 1000.0;
        var order = Order(state, "AAA", "reform");
        order["reform"] = "d2";
        Assert.Equal(true, Commands.ExecCommand(state, "AAA", order)["ok"]);
        Assert.Equal(750.0, country["rp"]);
        Assert.Equal(10.0, country["modern"]);
        Assert.Equal(.1, Assert.IsType<JsObject>(country["gwx"])["tax"]);
        var next = Order(state, "AAA", "reform");
        next["reform"] = "d3";
        Assert.Equal("One reform every 6 months; next in 6.", Commands.ExecCommand(state, "AAA", next)["why"]);
        Assert.Equal(1.0, state.G["commandSerial"]);
    }

    [Fact]
    public void ProgrammeOrderRejectsUnknownChoiceBeforeRolling()
    {
        var state = Campaign();
        state.G["t"] = 36.0;
        state.G["msgs"] = new List<object?>();
        state.G["seed"] = 7.0;
        var country = Helpers.C(state, "AAA")!;
        country["tag"] = "AAA";
        country["n"] = "Test nation";
        country["tr"] = 20000.0;
        country["rp"] = 100.0;
        var progress = new JsObject
        {
            ["phase"] = 0.0, ["momentum"] = 50.0, ["support"] = new JsObject(), ["flags"] = new JsObject(),
            ["stall"] = 0.0, ["hist"] = new List<object?>(), ["done"] = "",
        };
        country["prog"] = new JsObject { ["tanzimat"] = progress };
        var order = Order(state, "AAA", "programme");
        order["id"] = "tanzimat";
        order["choice"] = "invalid";
        Assert.Equal("Unknown choice.", Commands.ExecCommand(state, "AAA", order)["why"]);
        Assert.Equal(7.0, state.G["seed"]);
        Assert.False(state.G.ContainsKey("commandSerial"));

        order["choice"] = "full";
        var result = Commands.ExecCommand(state, "AAA", order);
        Assert.Equal(true, result["ok"]);
        Assert.Equal(8000.0, country["tr"]);
        Assert.Equal(40.0, country["rp"]);
        Assert.Single((List<object?>)progress["hist"]!);
        Assert.Equal(1.0, state.G["commandSerial"]);
    }

    private static double[] QueueIds(State state) =>
        ((List<object?>)Helpers.C(state, "AAA")!["bq"]!).Cast<JsObject>().Select(row => (double)row["id"]!).ToArray();

    private static JsObject Order(State state, string actor, string kind)
    {
        var command = Commands.IssueCampaignCommand(state, actor);
        command["kind"] = kind;
        return command;
    }

    [Theory]
    [InlineData("queueMove", "queueRemove")]
    [InlineData("bqmv", "bqdel")]
    public void QueueOrdersMoveAndRemoveWithoutReplaying(string move, string remove)
    {
        var state = Campaign();
        var command = Order(state, "AAA", move);
        command["id"] = 1.0;
        command["direction"] = 1.0;
        Assert.Equal("Queue order updated.", Commands.ExecCommand(state, "AAA", command)["txt"]);
        Assert.Equal(new[] { 2.0, 1.0, 3.0 }, QueueIds(state));

        var beforeReplay = state.FullText();
        Assert.Equal("This order has expired or already been used.", Commands.ExecCommand(state, "AAA", command)["why"]);
        Assert.Equal(beforeReplay, state.FullText());

        var removal = Order(state, "AAA", remove);
        removal["id"] = 1.0;
        Assert.Equal("Project removed from the queue.", Commands.ExecCommand(state, "AAA", removal)["txt"]);
        Assert.Equal(new[] { 2.0, 3.0 }, QueueIds(state));
        Assert.Equal(2.0, state.G["commandSerial"]);
        Assert.False(state.G.ContainsKey("actorSerial"));
    }

    [Fact]
    public void RefusalsDoNotConsumeSerialOrChangeState()
    {
        var state = Campaign();
        var before = state.FullText();
        var command = Order(state, "AAA", "queueMove");
        command["id"] = 1.0;
        command["direction"] = -1.0;
        Assert.Equal("The project cannot move farther.", Commands.ExecCommand(state, "AAA", command)["why"]);
        command["direction"] = "1";
        Assert.Equal("The project cannot move farther.", Commands.ExecCommand(state, "AAA", command)["why"]);
        command["id"] = 99.0;
        Assert.Equal("That project is no longer waiting.", Commands.ExecCommand(state, "AAA", command)["why"]);
        command["kind"] = "unknown";
        Assert.Equal("Unknown campaign order.", Commands.ExecCommand(state, "AAA", command)["why"]);
        Assert.Equal(false, Commands.ExecCommand(state, "CCC", command)["ok"]);
        Assert.Equal(false, Commands.ExecCommand(state, null, null)["ok"]);
        Assert.Equal(before, state.FullText());
    }

    [Fact]
    public void AnotherActorUsesItsOwnSerialAndRepaysOnlyWhatItCanAfford()
    {
        var state = Campaign();
        var result = Commands.ExecCommand(state, "BBB", Order(state, "BBB", "repayall"));
        Assert.Equal("We repaid £10 of our debt; £15 remains.", result["txt"]);
        Assert.Equal(9.5, result["paid"]);
        Assert.Equal(15.0, result["left"]);
        Assert.Equal(0.0, Helpers.C(state, "BBB")!["tr"]);
        Assert.Equal(15.0, Helpers.C(state, "BBB")!["debt"]);
        Assert.Equal(2.0, Commands.IssueCampaignCommand(state, "BBB")["serial"]);
        Assert.Equal(1.0, Commands.IssueCampaignCommand(state)["serial"]);

        var before = state.FullText();
        Assert.Equal("The treasury is empty, so nothing can be paid toward the debt.",
            Commands.ExecCommand(state, "BBB", Order(state, "BBB", "repayall"))["why"]);
        Assert.Equal(before, state.FullText());
    }

    [Fact]
    public void AutomaticCommandsValidateWithoutRecordingSerials()
    {
        var state = Campaign();
        var country = Helpers.C(state, "BBB")!;
        country["tr"] = 50.0;
        var command = new JsObject { ["kind"] = "repayall" };
        Assert.Equal("We repaid £25 of our debt.", Commands.ExecCommand(state, "BBB", command, auto: true)["txt"]);
        Assert.Equal(25.5, country["tr"]);
        Assert.Equal("We owe nothing to our creditors.", Commands.ExecCommand(state, "BBB", command, auto: true)["why"]);
        Assert.False(state.G.ContainsKey("actorSerial"));
        Assert.False(state.G.ContainsKey("commandSerial"));
    }
}
