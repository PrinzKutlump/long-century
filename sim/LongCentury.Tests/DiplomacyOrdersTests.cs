#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>DP0 (B262): the diplomacy command and its first order, the peace offer.</summary>
public sealed class DiplomacyOrdersTests
{
    private static string Here([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    private static JsObject Fixture(string name) =>
        (JsObject)Canon.Parse(File.ReadAllText(Path.Combine(Here(), name)))!;

    private static JsObject Fixture() => Fixture("peace-offer-command-fixture.json");

    private static JsObject Command() => new()
    {
        ["kind"] = "diplomacy", ["action"] = "peace", ["war"] = "w1", ["offer"] = "white",
    };

    [Theory]
    [InlineData("success", true)]
    [InlineData("refuse", false)]
    public void PeaceOfferCommandMatchesTheFrozenReference(string key, bool accepted)
    {
        var scenario = (JsObject)Fixture()[key]!;
        var state = State.FromCore(Canon.Write(scenario["before"]));
        var result = Commands.ExecCommand(state, "AAA", Command(), auto: true);
        var answer = (JsObject)scenario["answer"]!;

        Assert.Equal(accepted, Js.Truthy(result.Get("ok")));
        Assert.Equal(Js.Str(answer.Get("txt")), Js.Str(result.Get("txt")));
        Assert.Equal(State.FromCore(Canon.Write(scenario["after"])).FullText(), state.FullText());
    }

    [Fact]
    public void UnknownDiplomacyActionIsRefused()
    {
        var state = State.FromCore(Canon.Write(((JsObject)Fixture()["success"]!)["before"]));
        var command = Command();
        command["action"] = "vote";
        var result = Commands.ExecCommand(state, "AAA", command, auto: true);
        Assert.False(Js.Truthy(result.Get("ok")));
        Assert.Equal("Unknown diplomacy order.", Js.Str(result.Get("txt")));
    }

    [Fact]
    public void PlayerPeaceOfferUsesTheCampaignSerial()
    {
        var state = State.FromCore(Canon.Write(((JsObject)Fixture()["success"]!)["before"]));
        var command = Commands.IssueCampaignCommand(state, "AAA");
        foreach (var (key, value) in Command()) command[key] = value;

        var result = Commands.ExecCommand(state, "AAA", command);

        Assert.True(Js.Truthy(result.Get("ok")), Js.Str(result.Get("why")));
        Assert.Equal(1.0, state.G["commandSerial"]);
    }

    [Theory]
    [InlineData("allyAsk")]
    [InlineData("ally")]
    [InlineData("unally")]
    [InlineData("guarAsk")]
    [InlineData("guaranteeCan")]
    [InlineData("guarantee")]
    public void AllianceAndGuaranteeOrdersMatchTheFrozenReference(string action)
    {
        var scenario = (JsObject)Fixture("diplomacy-orders-alliance-fixture.json")[action]!;
        var state = State.FromCore(Canon.Write(scenario["before"]));
        var command = new JsObject { ["kind"] = "diplomacy", ["action"] = action, ["target"] = "BBB" };
        var result = Commands.ExecCommand(state, "AAA", command, auto: true);
        var answer = (JsObject)scenario["answer"]!;

        Assert.Equal(Js.Truthy(answer.Get("ok")), Js.Truthy(result.Get("ok")));
        Assert.Equal(Js.Str(answer.Get("txt")), Js.Str(result.Get("txt")));
        Assert.Equal(Js.Str(answer.Get("why")), Js.Str(result.Get("why")));
        Assert.Equal(State.FromCore(Canon.Write(scenario["after"])).FullText(), state.FullText());
    }

    [Fact]
    public void UnknownDiplomacyTargetIsRefused()
    {
        var scenario = (JsObject)Fixture("diplomacy-orders-alliance-fixture.json")["ally"]!;
        var state = State.FromCore(Canon.Write(scenario["before"]));
        var command = new JsObject { ["kind"] = "diplomacy", ["action"] = "ally", ["target"] = "NOPE" };
        var result = Commands.ExecCommand(state, "AAA", command, auto: true);
        Assert.False(Js.Truthy(result.Get("ok")));
        Assert.Equal("No such state.", Js.Str(result.Get("txt")));
    }

    [Fact]
    public void RoutedInfluenceImproveAndFactsMatchTheFrozenReference()
    {
        var fixture = Fixture("diplomacy-treaties-fixture.json");
        var state = State.FromCore(Canon.Write(fixture["before"]));
        var a = Helpers.C(state, "AAA")!;
        foreach (var value in (List<object?>)fixture["checkpoints"]!)
        {
            var step = (JsObject)value!;
            var expected = State.FromCore(Canon.Write(step["state"]));
            state.G["t"] = expected.G["t"];
            var name = Js.Str(step.Get("name"));
            var action = name switch
            {
                "guarantee" => "guarantee", "facts" => "dipFacts",
                "improve" => "improveDo", "influence" => "influenceDo", _ => null,
            };
            var routed = action is null ? null : Run(state, action);
            switch (name)
            {
                case "guarantee preview":
                    Assert.Equal(Canon.Write(step["result"]), Canon.Write(Diplomacy.GuaranteeAsk(state, a, "BBB")));
                    continue;
                case "influence preview":
                    Assert.Equal(Canon.Write(step["result"]), Canon.Write(Diplomacy.InfluenceAsk(state, a, "BBB")));
                    continue;
                case "withdraw":
                    Diplomacy.RevokeGuarantee(state, a, "BBB");
                    break;
                case "fiscal compact":
                    Helpers.C(state, "BBB")!["overlord"] = "AAA";
                    Assert.Equal(Canon.Write(step["result"]), Canon.Write(
                        Diplomacy.ProposeSubjectAgreement(state, Helpers.C(state, "BBB")!, a, "fiscal")));
                    break;
                case "failed release":
                case "release":
                    Assert.Equal(Canon.Write(step["result"]), Canon.Write(
                        Diplomacy.ProposeSubjectAgreement(state, Helpers.C(state, "BBB")!, a, "release")));
                    break;
                case "transit":
                    Assert.Equal(Canon.Write(step["result"]), Canon.Write(
                        Diplomacy.ProposeCommercialTransit(state, a, Helpers.C(state, "BBB")!, "grain")));
                    break;
                case "early renewal":
                case "renew":
                    Assert.Equal(Canon.Write(step["result"]), Canon.Write(
                        Diplomacy.ProposeCommercialTransit(state, a, Helpers.C(state, "BBB")!, "grain", renew: true)));
                    break;
            }
            if (routed is not null)
                Assert.Equal(Canon.Write(step["result"]), Canon.Write(name == "facts" ? routed["facts"] : routed));
            Assert.Equal(expected.FullText(), state.FullText());
        }
    }

    [Fact]
    public void ClaimsCommandMatchesTheFrozenReference()
    {
        var fixture = Fixture("diplomacy-claims-fixture.json");
        var state = State.FromCore(Canon.Write(fixture["before"]));

        var result = Commands.ExecCommand(state, "GBR",
            new JsObject { ["kind"] = "diplomacy", ["action"] = "cbsOf" }, auto: true);

        Assert.True(Js.Truthy(result["ok"]));
        Assert.Equal(Canon.Write(fixture["initialClaims"]), Canon.Write(result["claims"]));
    }

    private static JsObject Run(State state, string action) =>
        Commands.ExecCommand(state, "AAA",
            new JsObject { ["kind"] = "diplomacy", ["action"] = action, ["target"] = "BBB" }, auto: true);
}
