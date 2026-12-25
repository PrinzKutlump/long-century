using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public class DecisionsTests
{
    private static JsObject Order(State state, string kind, string key, string value)
    {
        var bridge = new CommandBridge(state);
        var order = bridge.Issue(state.Player);
        order["kind"] = kind;
        order[key] = value;
        return bridge.Apply(order);
    }

    private static JsObject Row(State state, string id) => History.DecisionRows(state, Helpers.C(state, state.Player!)!)
        .Cast<JsObject>().Single(row => (string)row["id"]! == id);

    [Fact]
    public void AnAbsoluteMonarchCanGrantAConstitutionOnce()
    {
        var state = State.NewGame(7, "OTT");
        var country = Helpers.C(state, "OTT")!;
        Assert.Equal("ok", (string)Row(state, "const")["state"]!);
        Assert.True(Js.Truthy(Order(state, "decision", "id", "const").Get("ok")));
        Assert.Equal("const", (string)country["gov"]!);
        Assert.Contains("Grant a constitution", History.TakenDecisionNames(state, country).Cast<string>());
        Assert.False(Js.Truthy(Order(state, "decision", "id", "const").Get("ok")));
    }

    [Fact]
    public void ShutAndUnportedDecisionsAreNotTaken()
    {
        var state = State.NewGame(7, "GBR");
        var before = state.CoreText();
        Assert.Equal("date", (string)Row(state, "corn")["state"]!);
        Assert.False(Js.Truthy(Order(state, "decision", "id", "corn").Get("ok")));
        Assert.False(Js.Truthy(Order(state, "decision", "id", "republic").Get("ok")));
        Assert.Equal(before, state.CoreText());
    }

    [Fact]
    public void EveryShutDecisionSaysWhyAndProgrammesAreNotOffered()
    {
        var state = State.NewGame(7, "OTT");
        foreach (var tag in state.Nations.Keys)
        {
            var rows = History.DecisionRows(state, Helpers.C(state, tag)!).Cast<JsObject>().ToList();
            Assert.DoesNotContain(rows, row => (string)row["id"]! is "tanzimat" or "republic");
            Assert.All(rows.Where(row => (string)row["state"]! != "ok"), row => Assert.NotEqual("", Js.Str(row["why"])));
        }
    }

    [Fact]
    public void AUnionIsOfferedOnlyToItsProposer()
    {
        var state = State.NewGame(7, "OTT");
        string[] Ids(string tag) => History.DecisionRows(state, Helpers.C(state, tag)!).Cast<JsObject>()
            .Select(row => (string)row["id"]!).ToArray();
        Assert.Contains("italy", Ids("SAR"));
        Assert.Contains("germany", Ids("PRU"));
        Assert.DoesNotContain("italy", Ids("OTT"));
        Assert.DoesNotContain("germany", Ids("OTT"));
    }

    [Fact]
    public void AMonarchPicksTheRulingPartyButVotersDecideElsewhere()
    {
        var state = State.NewGame(7, "OTT");
        var country = Helpers.C(state, "OTT")!;
        Assert.True(Js.Truthy(Order(state, "government", "party", "CON").Get("ok")));
        Assert.Equal("CON", (string)country["ideo"]!);
        country["gov"] = "dem";
        Assert.False(Js.Truthy(Order(state, "government", "party", "REA").Get("ok")));
        Assert.Equal("CON", (string)country["ideo"]!);
    }
}
