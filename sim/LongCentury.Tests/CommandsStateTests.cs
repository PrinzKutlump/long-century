#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongCentury.Sim;
using Xunit;

namespace LongCentury.Tests;

/// <summary>PLAY4b (#2079): declare war, mobilise, demobilise and pass a law through ExecCommand.</summary>
public sealed class CommandsStateTests
{
    private static State Campaign()
    {
        return State.FromCore("""
            {
              "t": 12, "seed": 7, "player": "HOM", "nextWarId": 100,
              "prov": {
                "MID": {"id":"MID","n":"Midlands","o":"FOE","ctl":"FOE","core":["HOM"],"c":"home","pop":100,"pops":[]},
                "CAP": {"id":"CAP","n":"Foe City","o":"FOE","ctl":"FOE","core":["FOE"],"c":"other","pop":100,"pops":[]}
              },
              "c": {
                "HOM": {"tag":"HOM","n":"Home","alive":true,"civ":true,"cul":"home","tr":100,"pres":10,
                  "infamy":0,"rel":{},"truce":{},"ally":[],"war":[],"guar":[],"fab":[],"tech":{}},
                "FOE": {"tag":"FOE","n":"Foe","alive":true,"civ":true,"cul":"other","cap":"CAP","tr":100,"pres":10,
                  "infamy":0,"rel":{},"truce":{},"ally":[],"war":[],"guar":[],"fab":[],"tech":{}}
              },
              "wars": [], "armies": [], "msgs": [], "log": [], "coal": {}, "gp": []
            }
            """);
    }

    private static JsObject Exec(State state, string kind, Action<JsObject>? configure = null)
    {
        var order = Commands.IssueCampaignCommand(state);
        order["kind"] = kind;
        configure?.Invoke(order);
        return Commands.ExecCommand(state, state.Player, order);
    }

    private static JsObject Declare(State state, string? target = "FOE", object? claim = null, bool omitClaim = false) =>
        Exec(state, "declareWar", order =>
        {
            if (target is not null) order["target"] = target;
            if (!omitClaim) order["claim"] = claim ?? 0.0;
        });

    [Fact]
    public void ValidClaimDeclaresWarWithPlayerAttackerAndSecondWarIsRefused()
    {
        var state = Campaign();
        var result = Declare(state);
        Assert.True(Js.Truthy(result.Get("ok")));
        Assert.Equal("War is declared.", Js.Str(result.Get("txt")));
        var war = Assert.IsType<JsObject>(Assert.Single((List<object?>)state.G["wars"]!));
        Assert.Contains("HOM", ((List<object?>)war["att"]!).Cast<string>());
        Assert.Contains("FOE", ((List<object?>)war["def"]!).Cast<string>());
        Assert.Single((List<object?>)Helpers.C(state, "HOM")!.Get("war")!);

        var before = state.CoreText();
        var again = Declare(state);
        Assert.False(Js.Truthy(again.Get("ok")));
        Assert.Equal("Finish the war we are already fighting first.", Js.Str(again.Get("why")));
        Assert.Equal(before, state.CoreText());
    }

    [Fact]
    public void BadTargetIndexAndBlockedDeclarationLeaveStateUnchanged()
    {
        var cases = new (string? Target, object? Claim, string Why)[]
        {
            ("ZZZ", 0.0, "That claim is not against them."),
            (null, 0.0, "That claim is not against them."),
            ("FOE", -1.0, "Unknown claim."),
            ("FOE", 1.0, "Unknown claim."),
            ("FOE", 0.5, "Unknown claim."),
            ("FOE", "0", "Unknown claim."),
        };
        foreach (var (target, claim, why) in cases)
        {
            var state = Campaign();
            var before = state.CoreText();
            var result = Declare(state, target, claim);
            Assert.False(Js.Truthy(result.Get("ok")));
            Assert.Equal(why, Js.Str(result.Get("why")));
            Assert.Equal(before, state.CoreText());
        }

        var absent = Campaign();
        var frozenClaim = absent.CoreText();
        var noClaim = Declare(absent, omitClaim: true);
        Assert.False(Js.Truthy(noClaim.Get("ok")));
        Assert.Equal("Unknown claim.", Js.Str(noClaim.Get("why")));
        Assert.Equal(frozenClaim, absent.CoreText());

        var blocked = Campaign();
        ((JsObject)Helpers.C(blocked, "HOM")!.Get("truce")!)["FOE"] = 20.0;
        var frozen = blocked.CoreText();
        var refused = Declare(blocked);
        Assert.False(Js.Truthy(refused.Get("ok")));
        Assert.Equal("We cannot declare war on them now.", Js.Str(refused.Get("why")));
        Assert.Equal(frozen, blocked.CoreText());
    }

    [Fact]
    public void GreatPowerDeclarationRaisesCongressCardInsteadOfWar()
    {
        var state = State.NewGame(7, "GBR");
        var country = Helpers.C(state, "GBR")!;
        var claims = Diplomacy.Claims(state, country);
        Assert.NotEmpty(claims);
        var target = Js.Str(claims[0].Get("t"));
        state.G["gp"] = new List<object?> { "GBR", target };
        state.G["seed"] = 7.0;
        var warsBefore = ((List<object?>)state.G["wars"]!).Count;
        var result = Declare(state, target, 0.0);
        Assert.True(Js.Truthy(result.Get("ok")));
        Assert.Equal("The Great Powers call a congress first.", Js.Str(result.Get("txt")));
        Assert.IsType<JsObject>(state.G.Get("card"));
        Assert.Equal(warsBefore, ((List<object?>)state.G["wars"]!).Count);
    }

    [Fact]
    public void ClaimsForScreenCopiesClaimsWithIndexAndInfamyWithoutWriting()
    {
        var state = Campaign();
        var country = Helpers.C(state, "HOM")!;
        var before = state.CoreText();
        var claims = Diplomacy.Claims(state, country);
        var screen = Diplomacy.ClaimsForScreen(state, country);

        Assert.Single(claims);
        var copy = Assert.Single(screen);
        Assert.NotSame(claims[0], copy);
        Assert.Equal(claims[0]["t"], copy["t"]);
        Assert.Equal(claims[0]["k"], copy["k"]);
        Assert.Equal(claims[0]["prov"], copy["prov"]);
        Assert.Equal(0.0, copy["index"]);
        Assert.Equal(Diplomacy.EstimatedInfamy(state, country, claims[0]), copy["infamy"]);
        Assert.False(claims[0].ContainsKey("index"));
        Assert.Equal(before, state.CoreText());
    }

    [Fact]
    public void MobiliseThenDemobiliseMovesStateFromZeroToOneToThree()
    {
        var state = State.FromCore("""
            {"t":0,"player":"TST","msgs":[],"armies":[],"price":{"arms":2,"clothes":1},
             "prov":{"IRE":{"id":"IRE","o":"TST","ctl":"TST","t":"p","rail":0,"fort":0,
               "pops":[{"t":"FAR","n":150},{"t":"LAB","n":50}]}},
             "c":{"TST":{"tag":"TST","n":"Testland","alive":true,"tech":{},"tr":100},
                  "OTH":{"tag":"OTH","n":"Otherland","alive":true,"rel":{"TST":20}}}}
            """);
        var country = Helpers.C(state, "TST")!;
        Assert.Equal(0.0, Js.Or0((country.Get("mob") as JsObject)?.Get("st")));

        var up = Exec(state, "mobilise");
        Assert.True(Js.Truthy(up.Get("ok")));
        Assert.Equal(1.0, ((JsObject)country.Get("mob")!)["st"]);

        var down = Exec(state, "demobilise");
        Assert.True(Js.Truthy(down.Get("ok")));
        Assert.Equal(3.0, ((JsObject)country.Get("mob")!)["st"]);
    }

    private static State LawState(string upper)
    {
        return State.FromCore($$$"""
            {"t":12,"player":"HOM","prov":{},"msgs":[],
             "c":{
               "HOM":{"tag":"HOM","n":"Home","alive":true,"gov":"const",
                 "uh":{{{upper}}},"reforms":{"press":0},"tr":100}
             }}
            """);
    }

    private static JsObject Law(State state, object? reform, bool? concession = null) =>
        Exec(state, "law", order =>
        {
            if (reform is not null) order["reform"] = reform;
            if (concession is not null) order["concession"] = concession.Value;
        });

    [Fact]
    public void LawPassesWhenAllowedAndRefusesDisallowedOrUnknownIds()
    {
        var allowed = LawState("""{"LIB":0.6,"CON":0.4}""");
        var passed = Law(allowed, "press");
        Assert.True(Js.Truthy(passed.Get("ok")));
        Assert.Equal(1.0, ((JsObject)Helpers.C(allowed, "HOM")!.Get("reforms")!)["press"]);

        var denied = LawState("""{"REA":1.0}""");
        var before = denied.CoreText();
        var refused = Law(denied, "press");
        Assert.False(Js.Truthy(refused.Get("ok")));
        Assert.Equal("The upper house is -100% in favor; it needs half, or popular pressure.",
            Js.Str(refused.Get("why")));
        Assert.Equal(before, denied.CoreText());

        var unknown = LawState("""{"LIB":1.0}""");
        var frozen = unknown.CoreText();
        var missing = Law(unknown, "nope");
        Assert.False(Js.Truthy(missing.Get("ok")));
        Assert.Equal("Unknown law.", Js.Str(missing.Get("why")));
        Assert.Equal(frozen, unknown.CoreText());
    }
}
