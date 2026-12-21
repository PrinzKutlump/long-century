#nullable enable
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

public sealed class ProgrammesTests
{
    [Fact]
    public void OrderRefusesMissingOrUnstartedProgramme()
    {
        var (state, country, _, _) = Setup();
        var missing = Programmes.Order(state, country, new JsObject { ["id"] = "missing", ["choice"] = "full" });
        AssertRefusal(missing, "Not begun.");
        country["prog"] = null;
        AssertRefusal(Programmes.Order(state, country, Command("full")), "Not begun.");
        country["prog"] = new JsObject();
        AssertRefusal(Programmes.Order(state, country, Command("full")), "Not begun.");
    }

    [Fact]
    public void OrderRefusesFinishedAndFailedProgrammes()
    {
        var (state, country, _, programme) = Setup();
        programme["done"] = "complete";
        AssertRefusal(Programmes.Order(state, country, Command("full")), "Finished.");
        programme["done"] = "failed";
        AssertRefusal(Programmes.Order(state, country, Command("full")), "Failed.");
        programme["done"] = true;
        AssertRefusal(Programmes.Order(state, country, Command("full")), "Failed.");
    }

    [Fact]
    public void OrderRefusesWhenPhaseIsNotOpen()
    {
        var (state, country, _, programme) = Setup(month: 0);
        AssertRefusal(Programmes.Order(state, country, Command("full")), "Not before 1839.");
        state.G["t"] = 36.0;
        programme["phase"] = -1.0;
        AssertRefusal(Programmes.Order(state, country, Command("full")), "No phase.");
        programme["phase"] = 0.5;
        AssertRefusal(Programmes.Order(state, country, Command("full")), "No phase.");
        programme["phase"] = 0.0;
        programme["hist"] = new List<object?>
        {
            new JsObject { ["t"] = 30.0, ["ph"] = "p1", ["ch"] = "full", ["win"] = 0.0 },
        };
        AssertRefusal(Programmes.Order(state, country, Command("full")),
            "The court needs a year after the last failed attempt.");
        ((List<object?>)programme["hist"]!).Add(new JsObject
        {
            ["t"] = 24.0, ["ph"] = "p1", ["ch"] = "full", ["win"] = 0.0,
        });
        programme["hist"] = new List<object?>();
        ((List<object?>)country["war"]!).Add("w900");
        AssertRefusal(Programmes.Order(state, country, Command("full")), "Not in the middle of a war.");
        country["war"] = new List<object?>();
        country["we"] = 41.0;
        AssertRefusal(Programmes.Order(state, country, Command("full")),
            "The army and treasury are too worn out.");
        country["we"] = 40.0;
        AssertRefusal(Programmes.Order(state, country, Command("missing")), "Unknown choice.");
        country["tr"] = 100.0;
        AssertRefusal(Programmes.Order(state, country, Command("full")), "We cannot pay for that.");
    }

    [Fact]
    public void OrderWinPaysCostsUpdatesSupportMomentumAndPhase()
    {
        var (state, country, _, programme) = Setup();
        var result = Programmes.Order(state, country, Command("full"));
        Assert.True(Js.Truthy(result.Get("ok")));
        Assert.True(Js.Truthy(result.Get("win")));
        Assert.Equal("Gulhane Edict: Proclaim the edict in full succeeds.", Js.Str(result.Get("txt")));
        Assert.Equal(988000.0, Js.Num(country.Get("tr")));
        Assert.Equal(940.0, Js.Num(country.Get("rp")));
        var support = (JsObject)programme["support"]!;
        Assert.Equal(10.0, Js.Num(support.Get("bureaucrats")));
        Assert.Equal(0.0, Js.Num(support.Get("ayan")));
        Assert.Equal(0.0, Js.Num(support.Get("ulema")));
        Assert.Equal(8.0, Js.Num(support.Get("greek")));
        Assert.Equal(60.0, Js.Num(programme.Get("momentum")));
        Assert.Equal(0.0, Js.Num(programme.Get("stall")));
        Assert.Equal(1.0, Js.Num(programme.Get("phase")));
        var history = (List<object?>)programme["hist"]!;
        var entry = (JsObject)history[^1]!;
        Assert.Equal(36.0, Js.Num(entry.Get("t")));
        Assert.Equal("p1", Js.Str(entry.Get("ph")));
        Assert.Equal("full", Js.Str(entry.Get("ch")));
        Assert.Equal(1.0, Js.Num(entry.Get("win")));
        Assert.Equal(.1, Js.Num(((JsObject)country["gwx"]!).Get("admin")));
        Assert.Equal(3.0, Js.Num(country.Get("modern")));
        Assert.Equal(270369.0, Js.Num(state.G["seed"]));
    }

    [Fact]
    public void OrderFailPaysCostsLowersMomentumAndCanFailProgramme()
    {
        var (state, country, _, programme) = Setup(seed: 2882400001.0);
        programme["stall"] = 3.0;
        var result = Programmes.Order(state, country, Command("full"));
        Assert.True(Js.Truthy(result.Get("ok")));
        Assert.False(Js.Truthy(result.Get("win")));
        Assert.Equal("Gulhane Edict: Proclaim the edict in full fails.", Js.Str(result.Get("txt")));
        Assert.Equal(988000.0, Js.Num(country.Get("tr")));
        Assert.Equal(940.0, Js.Num(country.Get("rp")));
        var support = (JsObject)programme["support"]!;
        Assert.Equal(5.0, Js.Num(support.Get("bureaucrats")));
        Assert.Equal(0.0, Js.Num(support.Get("ayan")));
        Assert.Equal(4.0, Js.Num(support.Get("greek")));
        Assert.Equal(40.0, Js.Num(programme.Get("momentum")));
        Assert.Equal(4.0, Js.Num(programme.Get("stall")));
        Assert.Equal(0.0, Js.Num(programme.Get("phase")));
        Assert.Equal("failed", Js.Str(programme.Get("done")));
        var history = (List<object?>)programme["hist"]!;
        Assert.Equal(0.0, Js.Num(((JsObject)history[^1]!).Get("win")));
        Assert.False(Js.Truthy(((JsObject)country["gwx"]!).Get("admin")));
    }

    [Fact]
    public void OrderCompletesLastPhaseAndAnnounces()
    {
        var (state, country, definition, programme) = Setup(phase: 5, month: 480);
        country["tr"] = 100000.0;
        var result = Programmes.Order(state, country, Command("autocratic"));
        Assert.True(Js.Truthy(result.Get("win")));
        Assert.Equal("Constitution: Autocratic reform, no parliament succeeds.", Js.Str(result.Get("txt")));
        Assert.Equal(6.0, Js.Num(programme.Get("phase")));
        Assert.Equal("complete", Js.Str(programme.Get("done")));
        Assert.Equal(0.0, Js.Num(programme.Get("stall")));
        Assert.Equal(56.0, Js.Num(programme.Get("momentum")));
        Assert.Equal(85000.0, Js.Num(country.Get("tr")));
        Assert.Equal(960.0, Js.Num(country.Get("rp")));
        var msgs = (List<object?>)state.G["msgs"]!;
        var last = (JsObject)msgs.OfType<JsObject>().Last()!;
        Assert.Equal($"{country.Get("n")}: {definition.Get("n")} is complete.", Js.Str(last.Get("txt")));
    }

    [Fact]
    public void OrderPhaseFiveSkipsWarAndWearinessChecks()
    {
        var (state, country, _, programme) = Setup(phase: 4, month: 216);
        country["we"] = 100.0;
        ((List<object?>)country["war"]!).Add("w900");
        var result = Programmes.Order(state, country, Command("borrow"));
        Assert.True(Js.Truthy(result.Get("win")));
        Assert.Equal("Loans and the Bank: Borrow abroad to fund the reforms succeeds.",
            Js.Str(result.Get("txt")));
        Assert.Equal(5.0, Js.Num(programme.Get("phase")));
        Assert.Equal(1180000.0, Js.Num(country.Get("tr")));
        Assert.Equal(960.0, Js.Num(country.Get("rp")));
        Assert.Equal(180000.0, Js.Num(country.Get("debt")));
        var flags = (JsObject)programme["flags"]!;
        Assert.Equal(180000.0, Js.Num(flags.Get("loan")));
        Assert.Equal(216.0, Js.Num(flags.Get("loanT")));
    }

    [Fact]
    public void BestChoicePicksHighestValueAndSkipsUnaffordable()
    {
        var (state, country, definition, programme) = Setup();
        Assert.Equal("full", Programmes.BestChoice(state, country, definition, programme));
        country["tr"] = 7000.0;
        country["rp"] = 31.0;
        Assert.Equal("slow", Programmes.BestChoice(state, country, definition, programme));
        country["tr"] = 0.0;
        country["rp"] = 0.0;
        Assert.Null(Programmes.BestChoice(state, country, definition, programme));
    }

    [Fact]
    public void BestChoiceUsesPhaseGatePatronsAndLeanThreshold()
    {
        var (state, country, definition, programme) = Setup(month: 0);
        Assert.Null(Programmes.BestChoice(state, country, definition, programme));
        state.G["t"] = 240.0;
        programme["phase"] = 3.0;
        Assert.Equal("equal", Programmes.BestChoice(state, country, definition, programme));
        programme["phase"] = -1.0;
        Assert.Null(Programmes.BestChoice(state, country, definition, programme));
        programme["phase"] = 3.0;
        var custom = new JsObject
        {
            ["lean"] = new JsObject { [Js.Str(country.Get("tag"))] = -20.0 },
            ["patrons"] = new JsObject(),
            ["phases"] = definition["phases"],
        };
        Assert.Null(Programmes.BestChoice(state, country, custom, programme));
    }

    private static JsObject Command(string choice) => new() { ["id"] = "tanzimat", ["choice"] = choice };

    private static void AssertRefusal(JsObject result, string why)
    {
        Assert.False(Js.Truthy(result.Get("ok")));
        Assert.Equal(why, Js.Str(result.Get("why")));
    }

    private static (State State, JsObject Country, JsObject Definition, JsObject Programme) Setup(
        int phase = 0, double month = 36, double seed = 1)
    {
        var state = State.NewGame(7);
        var country = (JsObject)state.Nations[state.Player!]!;
        var definition = (JsObject)((JsObject)Tables.Get("PROGRAMMES"))["tanzimat"]!;
        var programme = new JsObject
        {
            ["phase"] = (double)phase,
            ["hist"] = new List<object?>(),
            ["flags"] = new JsObject(),
            ["support"] = new JsObject(),
            ["momentum"] = 50.0,
            ["stall"] = 0.0,
        };
        country["prog"] = new JsObject { ["tanzimat"] = programme };
        country["tr"] = 1000000.0;
        country["rp"] = 1000.0;
        country["we"] = 0.0;
        country["war"] = new List<object?>();
        country["stat"] = new JsObject { ["inc"] = 10000.0, ["pop"] = 100.0 };
        country["rel"] = new JsObject();
        country["reforms"] = new JsObject();
        country["gwx"] = new JsObject();
        country["civ"] = false;
        country["modern"] = 0.0;
        country["debt"] = 0.0;
        country["gov"] = "abs";
        country["acc"] = new List<object?>();
        state.G["t"] = month;
        state.G["seed"] = seed;
        return (state, country, definition, programme);
    }
}
