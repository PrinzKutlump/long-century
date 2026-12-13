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

    private static JsObject Fixture() =>
        (JsObject)Canon.Parse(File.ReadAllText(Path.Combine(Here(), "peace-offer-command-fixture.json")))!;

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
}
